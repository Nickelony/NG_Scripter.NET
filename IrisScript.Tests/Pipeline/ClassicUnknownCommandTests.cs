using IrisScript.Tests.Support;

namespace IrisScript.Tests.Pipeline;

/// <summary>
/// Holds the error for a command that a classic dialect lacks to the section of the line: only a command that another dialect has in
/// that section is not available, and every other name is unknown to the section.
/// </summary>
[TestClass]
[TestCategory("IO")]
public sealed class ClassicUnknownCommandTests
{
	private const string Tr4 = nameof(IrisScriptDialect.Tr4);
	private const string Tr5 = nameof(IrisScriptDialect.Tr5);

	private const string PsxExtensions = "[PSXExtensions]\r\nLevel= .PSX\r\nCut= .CUT\r\nFMV= .FMV\r\n";
	private const string PcExtensions = "[PCExtensions]\r\nLevel= .TR4\r\nCut= .TR4\r\nFMV= .BIK\r\n";

	// Each section of the script takes the text that the test puts in it, so the line of the error is the line that the text holds.
	internal static string Script(
		IrisScriptDialect dialect,
		string language = "",
		string options = "",
		string title = "",
		string level = "",
		string psxExtensions = "",
		string pcExtensions = ""
	) =>
		"[Language]\r\nFile= 0, ENGLISH.TXT\r\n"
		+ language
		+ "\r\n[Options]\r\n"
		+ options
		+ (title.Length == 0 ? string.Empty : "\r\n[Title]\r\n" + title)
		+ "\r\n[Level]\r\nName= First\r\n"
		+ (dialect == IrisScriptDialect.Tr4 ? "LoadCamera= 1,2,3,4,5,6,7\r\n" : string.Empty)
		+ level
		+ "Level= DATA\\ONE, 110\r\n\r\n"
		+ "[PSXExtensions]\r\n"
		+ psxExtensions
		+ PsxExtensions[PsxExtensions.IndexOf("\r\n", StringComparison.Ordinal)..]
		+ "\r\n[PCExtensions]\r\n"
		+ pcExtensions
		+ PcExtensions[PcExtensions.IndexOf("\r\n", StringComparison.Ordinal)..];

	private static CompilerDiagnostic CompileSingleError(IrisScriptDialect dialect, string script)
	{
		using var workspace = ClassicWorkspace.CreateFor(dialect, script, ("ENGLISH.TXT", ClassicWorkspace.EnglishFor(dialect, "First", "Second")));

		CompileResult result = workspace.Compile();

		CompilerDiagnostic[] errors = [.. result.Diagnostics.Where(diagnostic => diagnostic.IsError)];

		Assert.IsFalse(result.Success);
		Assert.HasCount(1, errors, DiagnosticAssert.Describe(result.Diagnostics));

		return errors[0];
	}

	private static int LineOf(string script, string text) => Array.FindIndex(script.Split("\r\n"), line => line.StartsWith(text, StringComparison.Ordinal)) + 1;

	private static void AssertUnknown(IrisScriptDialect dialect, string script, string line, string header, string command, string advice)
	{
		CompilerDiagnostic error = CompileSingleError(dialect, script);

		Assert.AreEqual(DiagnosticIds.UnknownCommand, error.Code);
		Assert.AreEqual(LineOf(script, line), error.LineNumber);
		Assert.AreEqual($"Unknown command for {header} section: {command}; {advice}", error.Message);
	}

	[TestMethod]
	[DataRow(Tr4)]
	[DataRow(Tr5)]
	public void Compile_PluginInTheLanguageSection_IsAnUnknownCommandOfTheSection(string name)
	{
		IrisScriptDialect dialect = Enum.Parse<IrisScriptDialect>(name);
		string script = Script(dialect, language: "Plugin= 1, Plugin_trng, IGNORE\r\n");

		AssertUnknown(dialect, script, "Plugin=", "[Language]", "Plugin=", "correct its name or remove the line");
	}

	[TestMethod]
	[DataRow(Tr4)]
	[DataRow(Tr5)]
	public void Compile_UnknownNameInTheLanguageSection_IsAnUnknownCommandOfTheSection(string name)
	{
		IrisScriptDialect dialect = Enum.Parse<IrisScriptDialect>(name);
		string script = Script(dialect, language: "Zebra= 1\r\n");

		AssertUnknown(dialect, script, "Zebra=", "[Language]", "Zebra=", "correct its name or remove the line");
	}

	[TestMethod]
	[DataRow(Tr4)]
	[DataRow(Tr5)]
	public void Compile_UnknownNameInAnExtensionSection_IsAnUnknownCommandOfTheSection(string name)
	{
		IrisScriptDialect dialect = Enum.Parse<IrisScriptDialect>(name);

		string pc = Script(dialect, pcExtensions: "Zebra= .X\r\n");
		string psx = Script(dialect, psxExtensions: "Zebra= .X\r\n");

		AssertUnknown(dialect, pc, "Zebra=", "[PCExtensions]", "Zebra=", "correct its name or remove the line");
		AssertUnknown(dialect, psx, "Zebra=", "[PSXExtensions]", "Zebra=", "correct its name or remove the line");
	}

	[TestMethod]
	[DataRow(Tr4)]
	[DataRow(Tr5)]
	public void Compile_UnknownNameInEachSectionOfTheLevels_IsAnUnknownCommandOfTheSection(string name)
	{
		IrisScriptDialect dialect = Enum.Parse<IrisScriptDialect>(name);

		AssertUnknown(dialect, Script(dialect, options: "Zebra= 1\r\n"), "Zebra=", "[Options]", "Zebra=", "correct its name or remove the line");
		AssertUnknown(dialect, Script(dialect, title: "Zebra= 1\r\n"), "Zebra=", "[Title]", "Zebra=", "correct its name or remove the line");
		AssertUnknown(dialect, Script(dialect, level: "Zebra= 1\r\n"), "Zebra=", "[Level]", "Zebra=", "correct its name or remove the line");
	}

	// Customize= is an NG command of [Level] and [Title]. In [Options] no dialect has it, so it is a name that the section does not know.
	[TestMethod]
	[DataRow(Tr4)]
	[DataRow(Tr5)]
	public void Compile_NgLevelCommandInTheOptions_IsAnUnknownCommandOfTheSection(string name)
	{
		IrisScriptDialect dialect = Enum.Parse<IrisScriptDialect>(name);
		string script = Script(dialect, options: "Customize= 1\r\n");

		AssertUnknown(dialect, script, "Customize=", "[Options]", "Customize=", "correct its name or remove the line");
	}

	[TestMethod]
	[DataRow(Tr4)]
	[DataRow(Tr5)]
	public void Compile_NgCommandInALevelOrTitle_SaysThatTheNgLayerHasIt(string name)
	{
		IrisScriptDialect dialect = Enum.Parse<IrisScriptDialect>(name);

		foreach (string script in new[] { Script(dialect, level: "Customize= 1\r\n"), Script(dialect, title: "Customize= 1\r\n") })
		{
			CompilerDiagnostic error = CompileSingleError(dialect, script);

			Assert.AreEqual(DiagnosticIds.ScriptFeatureNotInDialect, error.Code);
			Assert.AreEqual(LineOf(script, "Customize="), error.LineNumber);
			Assert.AreEqual($"The command Customize= is not available in {dialect.ToString().ToUpperInvariant()}; it is a TRNG command", error.Message);
		}
	}

	[TestMethod]
	public void Compile_Tr5CommandInATitleOfTr4_SaysThatTr5HasIt()
	{
		string script = Script(IrisScriptDialect.Tr4, title: "GiveItem= 5\r\n");
		CompilerDiagnostic error = CompileSingleError(IrisScriptDialect.Tr4, script);

		Assert.AreEqual(DiagnosticIds.ScriptFeatureNotInDialect, error.Code);
		Assert.AreEqual(LineOf(script, "GiveItem="), error.LineNumber);
		Assert.AreEqual("The command GiveItem= is not available in TR4; it is a TR5 command", error.Message);
	}

	// An NG command of [Options] alone is not available in a classic dialect. In [Level] no dialect has it.
	[TestMethod]
	[DataRow(Tr4)]
	[DataRow(Tr5)]
	public void Compile_NgOptionsCommand_IsNotAvailableInTheOptionsAndUnknownInALevel(string name)
	{
		IrisScriptDialect dialect = Enum.Parse<IrisScriptDialect>(name);
		string options = Script(dialect, options: "Settings= 1\r\n");
		CompilerDiagnostic error = CompileSingleError(dialect, options);

		Assert.AreEqual(DiagnosticIds.ScriptFeatureNotInDialect, error.Code);
		Assert.AreEqual($"The command Settings= is not available in {dialect.ToString().ToUpperInvariant()}; it is a TRNG command", error.Message);

		AssertUnknown(dialect, Script(dialect, level: "Settings= 1\r\n"), "Settings=", "[Level]", "Settings=", "correct its name or remove the line");
	}
}
