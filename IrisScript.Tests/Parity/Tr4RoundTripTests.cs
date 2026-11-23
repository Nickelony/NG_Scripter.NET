using IrisScript.Tests.Support;

namespace IrisScript.Tests.Parity;

/// <summary>
/// Decodes the files that <c>script.exe</c> wrote for each golden, compiles the decoded text with the TR4 dialect, and compares
/// the bytes with the golden.
/// </summary>
[TestClass]
public sealed class Tr4RoundTripTests
{
	/// <summary>The goldens that hold one language, which the decoder reads.</summary>
	public static IEnumerable<object[]> Workspaces() =>
		Directory
			.EnumerateDirectories(TestFixtures.Tr4Directory)
			.Where(folder => Directory.GetFiles(Path.Combine(folder, "script.exe Outputs"), "*.DAT", new EnumerationOptions { MatchCasing = MatchCasing.CaseInsensitive }).Length == 2)
			.Select(folder => new object[] { Path.GetFileName(folder) });

	[TestMethod]
	[TestCategory("Tr4Parity")]
	[DynamicData(nameof(Workspaces))]
	public void DecodedScriptExeOutputs_CompileBackToTheSameBytes(string workspaceName)
	{
		string outputs = TestFixtures.Tr4OutputDirectory(workspaceName);
		var anyCase = new EnumerationOptions { MatchCasing = MatchCasing.CaseInsensitive };

		byte[] scriptDat = File.ReadAllBytes(Directory.GetFiles(outputs, "SCRIPT.DAT", anyCase).Single());
		string languagePath = Directory.GetFiles(outputs, "*.DAT", anyCase).Single(path => !Path.GetFileName(path).Equals("SCRIPT.DAT", StringComparison.OrdinalIgnoreCase));
		byte[] languageDat = File.ReadAllBytes(languagePath);

		string languageName = Path.ChangeExtension(Path.GetFileName(languagePath), ".TXT");
		(string script, string language) = ScriptDatDecoder.Decode(scriptDat, languageDat, ScriptDatDecoder.Tr4, languageName);

		using var workspace = ClassicWorkspace.Create(script, (languageName, language));

		CompileResult result = workspace.Compile();

		Assert.IsTrue(result.Success, DiagnosticAssert.Describe(result.Diagnostics) + Environment.NewLine + script);
		AssertSameBytes(scriptDat, workspace.ReadOutput("Script.dat"), "Script.dat", script);
		AssertSameBytes(languageDat, workspace.ReadOutput(Path.GetFileName(languagePath)), "the language file", language);
	}

	private static void AssertSameBytes(byte[] expected, byte[] actual, string name, string decodedText)
	{
		int first = Enumerable.Range(0, Math.Min(expected.Length, actual.Length)).FirstOrDefault(index => expected[index] != actual[index], -1);

		if (first < 0 && expected.Length == actual.Length)
			return;

		first = first < 0 ? Math.Min(expected.Length, actual.Length) : first;

		string Around(byte[] bytes) => Convert.ToHexString(bytes.AsSpan(Math.Max(0, first - 8), Math.Min(24, bytes.Length - Math.Max(0, first - 8))));

		Assert.Fail($"{name} differs at offset {first}: golden {Around(expected)}, compile {Around(actual)}.{Environment.NewLine}{decodedText}");
	}
}
