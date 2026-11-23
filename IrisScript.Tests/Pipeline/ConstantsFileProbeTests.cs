using IrisScript.Kernel.Runtime;
using IrisScript.Pipeline;
using IrisScript.Tests.Support;

namespace IrisScript.Tests.Pipeline;

/// <summary>
/// Holds what a dialect without the NG layer does with the constants file: it reads it only when a line names no command of its section,
/// and a file it cannot read leaves every NG name an unknown command.
/// </summary>
/// <remarks>
/// The options of a library host may name a constants file for TR4 and TR5, and that path wins over the file that ships beside the
/// application. A path in a folder that nothing else touches makes a read visible: the resolver of the run lists that folder to find a
/// missing name, and it counts its listings.
/// </remarks>
[TestClass]
[TestCategory("IO")]
public sealed class ConstantsFileProbeTests
{
	private const string Tr4 = nameof(IrisScriptDialect.Tr4);
	private const string Tr5 = nameof(IrisScriptDialect.Tr5);

	private const string NgCommandLine = "Customize= 1\r\n";

	private static readonly string[] s_languageFile = ["First", "Second"];

	private static ClassicWorkspace Workspace(IrisScriptDialect dialect, string level) =>
		ClassicWorkspace.CreateFor(
			dialect,
			ClassicUnknownCommandTests.Script(dialect, level: level),
			("ENGLISH.TXT", ClassicWorkspace.EnglishFor(dialect, s_languageFile))
		);

	private static IrisScriptCompilerOptions OptionsNaming(ClassicWorkspace workspace, string constantsFilePath) =>
		workspace.Options with { ConstantsFilePath = constantsFilePath };

	// The folder is made for the test and holds no file, so only a read of a file in it can list it.
	private static string NewEmptyFolder()
	{
		string folder = Path.Combine(TestWorkspace.TempRoot, Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(folder);

		return folder;
	}

	private static (AnalysisResult Result, int Listings) Analyze(IrisScriptCompilerOptions options)
	{
		var run = new CompilationRun(conciseLogging: true) { Dialect = DialectProfile.For(options.Dialect) };
		AnalysisResult result = ScriptAnalyzer.Analyze(run, options, overlay: null, environment: null, CancellationToken.None);

		return (result, run.PathResolver.ListingCount);
	}

	// The control comes first: a script that names an NG command asks the probe, so the missing path is resolved and its folder is listed.
	// A clean script lists nothing more than that, so it never asked.
	[TestMethod]
	[DataRow(Tr4)]
	[DataRow(Tr5)]
	public void Analyze_ScriptWithNoUnknownCommand_NeverReadsTheConstantsFile(string name)
	{
		IrisScriptDialect dialect = Enum.Parse<IrisScriptDialect>(name);
		string folder = NewEmptyFolder();

		try
		{
			string missing = Path.Combine(folder, "scripter_constants.txt");

			using ClassicWorkspace clean = Workspace(dialect, level: string.Empty);
			using ClassicWorkspace unknown = Workspace(dialect, level: NgCommandLine);

			(AnalysisResult cleanResult, int cleanListings) = Analyze(OptionsNaming(clean, missing));
			(AnalysisResult unknownResult, int unknownListings) = Analyze(OptionsNaming(unknown, missing));

			Assert.IsTrue(cleanResult.Success, DiagnosticAssert.Describe(cleanResult.Diagnostics));
			Assert.IsFalse(unknownResult.Success);
			Assert.AreEqual(cleanListings + 1, unknownListings, "The probe lists the folder of the missing constants file once, and only for the unknown command.");
		}
		finally
		{
			Directory.Delete(folder, recursive: true);
		}
	}

	// The same script reads as an NG command of another dialect when the constants file is there, and as an unknown command when it is not.
	[TestMethod]
	[DataRow(Tr4)]
	[DataRow(Tr5)]
	public void Compile_WhenTheConstantsFileIsMissing_LeavesNgNamesAsUnknownCommands(string name)
	{
		IrisScriptDialect dialect = Enum.Parse<IrisScriptDialect>(name);
		string folder = NewEmptyFolder();

		try
		{
			using ClassicWorkspace workspace = Workspace(dialect, level: NgCommandLine);

			CompilerDiagnostic known = SingleError(workspace.Options);

			Assert.AreEqual(DiagnosticIds.ScriptFeatureNotInDialect, known.Code, "The shipped constants file names the command.");

			CompilerDiagnostic unknown = SingleError(OptionsNaming(workspace, Path.Combine(folder, "scripter_constants.txt")));

			Assert.AreEqual(DiagnosticIds.UnknownCommand, unknown.Code);
			Assert.StartsWith("Unknown command for [Level] section: Customize=", unknown.Message);
		}
		finally
		{
			Directory.Delete(folder, recursive: true);
		}
	}

	private static CompilerDiagnostic SingleError(IrisScriptCompilerOptions options)
	{
		CompileResult result = new IrisScriptCompiler { ConciseLogging = true }.Compile(options);
		CompilerDiagnostic[] errors = [.. result.Diagnostics.Where(diagnostic => diagnostic.IsError)];

		Assert.IsFalse(result.Success);
		Assert.HasCount(1, errors, DiagnosticAssert.Describe(result.Diagnostics));

		return errors[0];
	}
}
