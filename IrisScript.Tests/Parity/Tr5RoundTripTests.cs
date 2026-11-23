using IrisScript.Tests.Support;

namespace IrisScript.Tests.Parity;

/// <summary>
/// Holds the TR5 dialect to the opcode table of the engine: a compiled TR5 script decodes with that table and compiles back to
/// the same bytes.
/// </summary>
[TestClass]
public sealed class Tr5RoundTripTests
{
	[TestMethod]
	[TestCategory("Tr4Parity")]
	public void Tr5_ScriptWithEveryCommand_DecodesAndCompilesBackToTheSameBytes()
	{
		// The TR4 script of every command, without LoadCamera=, which TR5 has no opcode for, and with the commands that TR5 adds.
		string[] lines = File.ReadAllLines(Path.Combine(TestFixtures.Tr4WorkspaceDirectory("AllCommands"), "Script.txt"));

		// TR5 holds keys and puzzle items 1 to 8, so the last of each is 8.
		string[] kept =
		[
			.. lines
				.Where(line => !line.TrimStart().StartsWith("LoadCamera=", StringComparison.OrdinalIgnoreCase))
				.Select(line => line.Replace("Key= 12,", "Key= 8,", StringComparison.Ordinal).Replace("Puzzle= 12,", "Puzzle= 8,", StringComparison.Ordinal)),
		];
		int firstName = Array.FindIndex(kept, line => line.TrimStart().StartsWith("Name=", StringComparison.OrdinalIgnoreCase));

		string[] combined = [.. kept[..(firstName + 1)], "GiveItem= 99", "TakeItem= 77", .. kept[(firstName + 1)..]];
		string script = string.Join("\r\n", combined);
		// The script names nine strings, and the language file of TR5 holds the number of strings that its engine reads.
		string english = ClassicWorkspace.EnglishFor(
			IrisScriptDialect.Tr5,
			"Uzi",
			"Pistols",
			"Flares",
			"Compass",
			"Shovel",
			"Sun Disk",
			"Golden Star",
			"Crowbar",
			"Binoculars"
		);

		using var first = ClassicWorkspace.CreateFor(IrisScriptDialect.Tr5, script, ("English.txt", english));

		CompileResult compiled = first.Compile();

		Assert.IsTrue(compiled.Success, DiagnosticAssert.Describe(compiled.Diagnostics));
		AssertRoundTrip(first.ReadOutput("Script.dat"), first.ReadOutput("English.dat"), "ENGLISH.TXT");
	}

	[TestMethod]
	[TestCategory("Tr4Parity")]
	public void Tr5_CompiledOpcodes_AreThoseOfTheEngine()
	{
		// Key= 8 is 0xA2 in TR4 and 0x99 in TR5, so one command of each group pins the shift and the added opcodes.
		string script = "[Language]\r\nFile= 0, ENGLISH.TXT\r\n\r\n[Level]\r\nName= First\r\nResetHUB= 2\r\nKey= 8,First,1,2,3,4,5,6\r\nPickupCombo= 4, 2,First,1,2,3,4,5,6\r\nGiveItem= 7\r\nTakeItem= 8\r\nLevel= DATA\\ONE, 110\r\n";

		using var workspace = ClassicWorkspace.CreateFor(IrisScriptDialect.Tr5, script, ("ENGLISH.TXT", ClassicWorkspace.EnglishFor(IrisScriptDialect.Tr5, "First")));

		CompileResult compiled = workspace.Compile();

		Assert.IsTrue(compiled.Success, DiagnosticAssert.Describe(compiled.Diagnostics));

		byte[] scriptDat = workspace.ReadOutput("Script.dat");
		int header = scriptDat.AsSpan().LastIndexOf(new byte[] { 0x81, 0x00 });

		// The key is sorted first, then the combo, then ResetHUB=, then the commands that TR5 adds.
		byte[] level = scriptDat[(header - (15 + 15 + 2 + 3 + 3))..header];

		Assert.AreEqual(0x92 + 7, level[0], "Key= 8");
		Assert.AreEqual(0xD8, level[15], "PickupCombo= 4, 2 is the last opcode of TR5's inventory");
		Assert.AreEqual(0x91, level[30], "ResetHUB=");
		Assert.AreEqual(0xD9, level[32], "GiveItem=");
		Assert.AreEqual(0xDA, level[35], "TakeItem=");
	}

	private static void AssertRoundTrip(byte[] scriptDat, byte[] languageDat, string languageName)
	{
		(string script, string language) = ScriptDatDecoder.Decode(scriptDat, languageDat, ScriptDatDecoder.Tr5, out IReadOnlyList<string> languageFiles, languageName);

		using var workspace = ClassicWorkspace.CreateFor(IrisScriptDialect.Tr5, script, [.. languageFiles.Select(file => (file, language))]);

		CompileResult result = workspace.Compile();

		Assert.IsTrue(result.Success, DiagnosticAssert.Describe(result.Diagnostics) + Environment.NewLine + script);
		AssertSameBytes(scriptDat, workspace.ReadOutput("Script.dat"), "Script.dat");
		AssertSameBytes(languageDat, workspace.ReadOutput(Path.ChangeExtension(languageFiles[0], ".dat")), "the language file");
	}

	private static void AssertSameBytes(byte[] expected, byte[] actual, string name)
	{
		int first = Enumerable.Range(0, Math.Min(expected.Length, actual.Length)).FirstOrDefault(index => expected[index] != actual[index], -1);

		if (first < 0 && expected.Length == actual.Length)
			return;

		first = first < 0 ? Math.Min(expected.Length, actual.Length) : first;

		string Around(byte[] bytes) => Convert.ToHexString(bytes.AsSpan(Math.Max(0, first - 8), Math.Min(24, bytes.Length - Math.Max(0, first - 8))));

		Assert.Fail($"{name} differs at offset {first}: expected {Around(expected)}, compile {Around(actual)}.");
	}
}
