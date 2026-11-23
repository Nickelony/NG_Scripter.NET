using IrisScript.Tests.Support;

namespace IrisScript.Tests.Pipeline;

/// <summary>Covers the TR5 dialect, which is the TR4 rules with the commands of TR5.</summary>
[TestClass]
public sealed class Tr5CompileTests
{
	private static readonly string s_english = ClassicWorkspace.EnglishFor(IrisScriptDialect.Tr5, "First");

	private static string Script(string level) =>
		"[PSXExtensions]\r\nLevel= .PSX\r\nCut= .CUT\r\nFMV= .FMV\r\n\r\n[PCExtensions]\r\nLevel= .TR4\r\nCut= .TR4\r\nFMV= .BIK\r\n\r\n"
		+ "[Language]\r\nFile= 0, ENGLISH.TXT\r\n\r\n[Options]\r\nTitle= ENABLED\r\n\r\n[Title]\r\nLevel= DATA\\TITLE, 104\r\n\r\n[Level]\r\nName= First\r\n"
		+ level
		+ "Level= DATA\\ONE, 110\r\n";

	private static (CompileResult Result, byte[] ScriptDat) Compile(string level)
	{
		using var workspace = ClassicWorkspace.CreateFor(IrisScriptDialect.Tr5, Script(level), ("ENGLISH.TXT", s_english));

		CompileResult result = workspace.Compile();

		return (result, result.Success ? workspace.ReadOutput("Script.dat") : []);
	}

	// A level section ends with its header, which is 0x81, the name index, the flags, the section index and the CD slot.
	private static byte[] LevelBytes(byte[] scriptDat, int length)
	{
		int header = scriptDat.AsSpan().LastIndexOf(new byte[] { 0x81, 0x00 });

		return scriptDat[(header - length)..header];
	}

	[TestMethod]
	[TestCategory("IO")]
	public void Compile_Tr5_MovesEveryOpcodeAfterLoadCameraDownByOne()
	{
		// Key= 1 is 0x93 in TR4 and 0x92 in TR5, and ResetHUB= is 0x92 in TR4 and 0x91 in TR5.
		(CompileResult result, byte[] scriptDat) = Compile("ResetHUB= 2\r\nKey= 1,First,1,2,3,4,5,6\r\n");

		Assert.IsTrue(result.Success, DiagnosticAssert.Describe(result.Diagnostics));

		byte[] bytes = LevelBytes(scriptDat, length: 2 + 15);

		Assert.AreEqual(0x92, bytes[0]);
		Assert.AreSequenceEqual(new byte[] { 0x91, 0x02 }, bytes[^2..]);
	}

	[TestMethod]
	[TestCategory("IO")]
	public void Compile_Tr5GiveItemAndTakeItem_WriteTheirOpcodeAndAWord()
	{
		(CompileResult result, byte[] scriptDat) = Compile("GiveItem= 99\r\nTakeItem= 5\r\n");

		Assert.IsTrue(result.Success, DiagnosticAssert.Describe(result.Diagnostics));
		Assert.AreSequenceEqual(new byte[] { 0xD9, 0x63, 0x00, 0xDA, 0x05, 0x00 }, LevelBytes(scriptDat, length: 6));
	}

	[TestMethod]
	[TestCategory("IO")]
	public void Compile_Tr5OfficeAndItsAliasTrain_SetTheSameFlag()
	{
		(CompileResult office, byte[] officeDat) = Compile("Office= ENABLED\r\n");
		(CompileResult train, byte[] trainDat) = Compile("Train= ENABLED\r\n");

		Assert.IsTrue(office.Success && train.Success);
		Assert.AreSequenceEqual(officeDat, trainDat);
		Assert.AreEqual(0x80, BitConverter.ToUInt16(officeDat, officeDat.AsSpan().LastIndexOf(new byte[] { 0x81, 0x00 }) + 2) & 0x80);
	}

	[TestMethod]
	[TestCategory("IO")]
	public void Compile_Tr5LoadCamera_IsNotAvailable()
	{
		(CompileResult result, _) = Compile("LoadCamera= 1,2,3,4,5,6,7\r\n");

		CompilerDiagnostic error = result.Diagnostics.Single(diagnostic => diagnostic.IsError);

		Assert.IsFalse(result.Success);
		Assert.AreEqual(DiagnosticIds.ScriptFeatureNotInDialect, error.Code);
		Assert.AreEqual("The command LoadCamera= is not available in TR5; it is a TR4 or TRNG command", error.Message);
	}

	[TestMethod]
	[TestCategory("IO")]
	public void Compile_Tr5LoseItem_FailsWithTheSuggestionOfTheDelta()
	{
		(CompileResult result, _) = Compile("LoseItem= 5\r\n");

		CompilerDiagnostic error = result.Diagnostics.Single(diagnostic => diagnostic.IsError);

		Assert.IsFalse(result.Success);
		Assert.AreEqual(DiagnosticIds.UnknownCommand, error.Code);
		Assert.AreEqual("Unknown command for [Level] section: LoseItem=; did you mean TakeItem=?", error.Message);
	}

	[TestMethod]
	[TestCategory("IO")]
	[DataRow("Key= 9,First,1,2,3,4,5,6\r\n", "Argument 1 of Key= is out of range: 9 lies outside 1 to 8, the values an item number holds")]
	[DataRow("Puzzle= 12,First,1,2,3,4,5,6\r\n", "Argument 1 of Puzzle= is out of range: 12 lies outside 1 to 8, the values an item number holds")]
	public void Compile_Tr5KeyOrPuzzleAbove8_Fails(string line, string message)
	{
		(CompileResult result, _) = Compile(line);

		CompilerDiagnostic error = result.Diagnostics.Single(diagnostic => diagnostic.IsError);

		Assert.IsFalse(result.Success);
		Assert.AreEqual(DiagnosticIds.ArgumentOutOfRange, error.Code);
		Assert.AreEqual(message, error.Message);
	}

	[TestMethod]
	[TestCategory("IO")]
	public void Compile_Tr5KeyAndPuzzle8_Compile()
	{
		(CompileResult result, _) = Compile("Key= 8,First,1,2,3,4,5,6\r\nPuzzle= 8,First,1,2,3,4,5,6\r\n");

		Assert.IsTrue(result.Success, DiagnosticAssert.Describe(result.Diagnostics));
	}

	[TestMethod]
	[TestCategory("IO")]
	[DataRow("GiveItem= 100\r\n", "Argument 1 of GiveItem= is out of range: 100 lies outside 0 to 99, the values an inventory number holds")]
	[DataRow("TakeItem= 300\r\n", "Argument 1 of TakeItem= is out of range: 300 lies outside 0 to 99, the values an inventory number holds")]
	[DataRow("GiveItem= -1\r\n", "Argument 1 of GiveItem= is out of range: -1 lies outside 0 to 99, the values an inventory number holds")]
	public void Compile_Tr5GiveOrTakeBeyondTheInventoryTable_Fails(string line, string message)
	{
		(CompileResult result, _) = Compile(line);

		CompilerDiagnostic error = result.Diagnostics.Single(diagnostic => diagnostic.IsError);

		Assert.IsFalse(result.Success);
		Assert.AreEqual(DiagnosticIds.ArgumentOutOfRange, error.Code);
		Assert.AreEqual(message, error.Message);
	}

	[TestMethod]
	[TestCategory("IO")]
	[DataRow("GiveItem")]
	[DataRow("TakeItem")]
	public void Compile_Tr5SixteenGivenOrTakenItems_CompileAndASeventeenthFails(string command)
	{
		string sixteen = string.Concat(Enumerable.Range(0, 16).Select(index => FormattableString.Invariant($"{command}= {index}\r\n")));

		(CompileResult compiled, _) = Compile(sixteen);

		Assert.IsTrue(compiled.Success, DiagnosticAssert.Describe(compiled.Diagnostics));

		(CompileResult result, _) = Compile(sixteen + $"{command}= 16\r\n");

		CompilerDiagnostic error = result.Diagnostics.Single(diagnostic => diagnostic.IsError);

		Assert.IsFalse(result.Success);
		Assert.AreEqual(DiagnosticIds.CommandLinesTooMany, error.Code);
		Assert.AreEqual($"The {command}= command appears 17 times in the [Level] section, and the engine takes at most 16; remove the extra lines", error.Message);
	}

	[TestMethod]
	[TestCategory("IO")]
	public void Compile_Tr5NineAnimatingMips_FailsAndEightCompile()
	{
		string eight = string.Concat(Enumerable.Range(1, 8).Select(slot => FormattableString.Invariant($"AnimatingMIP= {slot}, 1\r\n")));

		(CompileResult compiled, _) = Compile(eight);

		Assert.IsTrue(compiled.Success, DiagnosticAssert.Describe(compiled.Diagnostics));

		(CompileResult result, _) = Compile(eight + "AnimatingMIP= 9, 1\r\n");

		CompilerDiagnostic error = result.Diagnostics.Single(diagnostic => diagnostic.IsError);

		Assert.IsFalse(result.Success);
		Assert.AreEqual(DiagnosticIds.CommandLinesTooMany, error.Code);
		Assert.AreEqual("The AnimatingMIP= command appears 9 times in the [Level] section, and the engine takes at most 8; remove the extra lines", error.Message);
	}

	[TestMethod]
	[TestCategory("IO")]
	[DataRow("Cut= 44\r\n", true)]
	[DataRow("Cut= 45\r\n", false)]
	public void Compile_Tr5Cut_StopsAtTheLastCutScene(string line, bool compiles)
	{
		(CompileResult result, _) = Compile(line);

		Assert.AreEqual(compiles, result.Success, DiagnosticAssert.Describe(result.Diagnostics));

		if (!compiles)
			Assert.AreEqual("Argument 1 of Cut= is out of range: 45 lies outside 0 to 44, the values a cutscene number holds", result.Diagnostics.Single(diagnostic => diagnostic.IsError).Message);
	}

	[TestMethod]
	[TestCategory("IO")]
	public void Compile_Tr5LanguageFileWithAnotherStringCount_Fails()
	{
		using var workspace = ClassicWorkspace.CreateFor(IrisScriptDialect.Tr5, Script(string.Empty), ("ENGLISH.TXT", "[Strings]\r\nFirst\r\n"));

		CompileResult result = workspace.Compile();

		CompilerDiagnostic error = result.Diagnostics.Single(diagnostic => diagnostic.IsError);

		Assert.IsFalse(result.Success);
		Assert.AreEqual(DiagnosticIds.LanguageStringCountWrong, error.Code);
		Assert.AreEqual(
			"ENGLISH.TXT holds 1 strings in its [Strings], [PSXStrings] and [PCStrings] sections, and the TR5 engine reads exactly 309 from a language file, so each string it shows would be another one; add or remove strings until the file holds 309",
			error.Message
		);
	}

	[TestMethod]
	[TestCategory("IO")]
	public void Compile_Tr5WithFortySections_CompilesAndFortyOneFail()
	{
		// The empty title that the script gets counts as a section, so 39 levels fill the table.
		static string Levels(int count) => string.Concat(Enumerable.Range(0, count).Select(index => $"\r\n[Level]\r\nName= First\r\nLevel= DATA\\L{index}, 110\r\n"));

		using var fits = ClassicWorkspace.CreateFor(IrisScriptDialect.Tr5, "[Language]\r\nFile= 0, ENGLISH.TXT\r\n" + Levels(39), ("ENGLISH.TXT", s_english));

		CompileResult compiled = fits.Compile();

		Assert.IsTrue(compiled.Success, DiagnosticAssert.Describe(compiled.Diagnostics));

		using var tooMany = ClassicWorkspace.CreateFor(IrisScriptDialect.Tr5, "[Language]\r\nFile= 0, ENGLISH.TXT\r\n" + Levels(40), ("ENGLISH.TXT", s_english));

		CompileResult result = tooMany.Compile();

		CompilerDiagnostic error = result.Diagnostics.Single(diagnostic => diagnostic.IsError);

		Assert.IsFalse(result.Success);
		Assert.AreEqual(DiagnosticIds.SectionsTooMany, error.Code);
		Assert.AreEqual("Too many script sections (41); the engine holds at most 40, the empty title that a script without one gets included", error.Message);
	}
}
