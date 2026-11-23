using IrisScript.Hosting;
using IrisScript.LanguageService;
using IrisScript.Tests.Support;

namespace IrisScript.Tests.LanguageService;

/// <summary>
/// Reads the diagnostics of real analyses, which the compiler reports unchanged, with their codes and stop.
/// </summary>
[TestClass]
public sealed class IrisScriptAnalysisTests
{
	// The parse stops at the unknown command, so the analysis reports it alone and hides the second one and every hint.
	[TestMethod]
	[TestCategory("IO")]
	public async Task UnknownCommand_ReportsOneStoppingDiagnostic_AndTheStoppedState()
	{
		const string script = TestScripts.LanguageAndLevel + "Layr2= 1\nCustomize= CUST_RAIN, IGNORE\n[Level]\nName= Second\nBogus= 2\n";

		using TestWorkspace workspace = TestWorkspace.CreateCompilable(script).WithObjectsH(TestWorkspace.CleanObjectsHContent);
		using var host = new CompilationHost();

		DiagnosticsResult result = await host.GetDiagnosticsAsync(workspace.CreateOptions());
		var analysis = IrisScriptAnalysis.From(result.Diagnostics, result.ReachedComposition);

		CompilerDiagnostic only = analysis.Diagnostics.Single();

		Assert.IsFalse(result.ReachedComposition);
		Assert.IsTrue(analysis.IsStopped);
		Assert.AreSame(only, analysis.StoppedAt);
		Assert.AreEqual(DiagnosticIds.UnknownCommand, only.Code);
		Assert.AreEqual(7, only.LineNumber);
	}

	[TestMethod]
	[TestCategory("IO")]
	public void ErrorsOfTheNgCompile_DoNotStop_AndEachTakesItsCode()
	{
		const string script = TestScripts.LanguageAndLevel + "Customize= CUST_RAIN, IGNORE\nSnow= NO_SUCH_NAME\n";

		using var workspace = TestWorkspace.CreateCompilable(script);

		AnalysisResult result = workspace.Analyze();
		var analysis = IrisScriptAnalysis.From(result.Diagnostics, result.ReachedComposition);

		Assert.IsTrue(result.ReachedComposition);
		Assert.IsFalse(analysis.IsStopped);
		Assert.IsNull(analysis.StoppedAt);
		Assert.Contains(DiagnosticIds.IgnoreReplacedByDiscard, analysis.Diagnostics.Select(diagnostic => diagnostic.Code));
		Assert.Contains(DiagnosticIds.ArgumentInvalid, analysis.Diagnostics.Select(diagnostic => diagnostic.Code));
	}

	// A message that several steps write is no sign of a stop: this script is valid but for one name, and nothing follows its
	// error, which the older reading of the message order took for a stop.
	[TestMethod]
	[TestCategory("IO")]
	[DataRow("English")]
	[DataRow(null)]
	public void ValidScriptWithAnUnknownConstant_IsNotStopped(string? mainLanguage)
	{
		using var workspace = TestWorkspace.CreateCompilable(TestScripts.LanguageAndLevel + "Snow= NO_SUCH_NAME\n");

		AnalysisResult result = workspace.Analyze(workspace.CreateOptions(mainLanguage));
		var analysis = IrisScriptAnalysis.From(result.Diagnostics, result.ReachedComposition);

		Assert.IsTrue(result.ReachedComposition);
		Assert.AreEqual(DiagnosticIds.ArgumentInvalid, analysis.Diagnostics.Last(diagnostic => diagnostic.IsError).Code);
		Assert.IsFalse(analysis.IsStopped);
		Assert.IsNull(analysis.StoppedAt);
	}

	// A missing language file ends the analysis before the outputs compose, which hides the classic compile's problems.
	[TestMethod]
	[TestCategory("IO")]
	public void MissingLanguageFile_StopsTheAnalysis()
	{
		using var workspace = TestWorkspace.Create(TestScripts.LanguageAndLevel);

		AnalysisResult result = workspace.Analyze();
		var analysis = IrisScriptAnalysis.From(result.Diagnostics, result.ReachedComposition);

		Assert.IsFalse(result.ReachedComposition);
		Assert.IsTrue(analysis.IsStopped);
		Assert.AreEqual(DiagnosticIds.LanguageFileMissing, analysis.StoppedAt?.Code);
	}

	[TestMethod]
	[TestCategory("IO")]
	public void CompileResult_ReportsWhetherItsAnalysisReachedTheComposition()
	{
		using var workspace = TestWorkspace.CreateCompilable(TestScripts.LanguageAndLevel);
		IrisScriptCompiler compiler = TestWorkspace.CreateCompiler();

		CompileResult compiled = compiler.Compile(workspace.CreateOptions());

		Assert.IsTrue(compiled.Success);
		Assert.IsTrue(compiled.ReachedComposition);
		Assert.IsFalse(IrisScriptAnalysis.From(compiled.Diagnostics, compiled.ReachedComposition).IsStopped);

		using var broken = TestWorkspace.Create(TestScripts.LanguageAndLevel);

		CompileResult failed = compiler.Compile(broken.CreateOptions());

		Assert.IsFalse(failed.ReachedComposition);
		Assert.IsTrue(IrisScriptAnalysis.From(failed.Diagnostics, failed.ReachedComposition).IsStopped);
	}

	[TestMethod]
	[TestCategory("Fast")]
	public void CanceledDiagnosticsResult_NeverStops()
	{
		var canceled = new DiagnosticsResult
		{
			Generation = 1,
			Success = false,
			IsCanceled = true,
			Diagnostics = [],
			Log = string.Empty,
		};

		Assert.IsFalse(IrisScriptAnalysis.From(canceled.Diagnostics, canceled.ReachedComposition).IsStopped);
	}

	// The compiler's flag decides, not the order or the code of the messages.
	[TestMethod]
	[TestCategory("Fast")]
	public void StoppedAt_IsTheLastErrorOfAnAnalysisThatDidNotReachTheComposition()
	{
		CompilerDiagnostic first = Diagnostic(DiagnosticIds.ArgumentCountWrong, DiagnosticSeverity.Error);
		CompilerDiagnostic last = Diagnostic(DiagnosticIds.LanguageFileMissing, DiagnosticSeverity.Error);
		CompilerDiagnostic hint = Diagnostic(DiagnosticIds.IgnoreReplacedByDiscard, DiagnosticSeverity.Hint);

		var stopped = IrisScriptAnalysis.From([first, hint, last, hint], reachedComposition: false);
		var complete = IrisScriptAnalysis.From([first, hint, last, hint], reachedComposition: true);

		Assert.IsTrue(stopped.IsStopped);
		Assert.AreSame(stopped.Diagnostics[2], stopped.StoppedAt);
		Assert.IsFalse(complete.IsStopped);
		Assert.HasCount(4, complete.Diagnostics);
	}

	[TestMethod]
	[TestCategory("Fast")]
	public void AnalysisWithoutAnError_NeverStops()
	{
		CompilerDiagnostic warning = Diagnostic(DiagnosticIds.OptionPathNotFound, DiagnosticSeverity.Warning);

		Assert.IsFalse(IrisScriptAnalysis.From([warning], reachedComposition: false).IsStopped);
		Assert.IsFalse(IrisScriptAnalysis.From([], reachedComposition: false).IsStopped);
	}

	// The workspaces of the fixtures hold the messages the compiler reports for real input, so each code they produce must be a named
	// constant, and the frozen code of its message when the frozen table names the message.
	[TestMethod]
	[TestCategory("IO")]
	public void FixtureWorkspaces_CarryNamedCodes_AndTheFrozenCodeOfTheirMessages()
	{
		string[] folders =
		[
			.. Directory.EnumerateDirectories(TestFixtures.CorpusDirectory).Select(directory => Path.Combine(directory, "Workspace")),
			TestFixtures.QuirksWorkspaceDirectory,
			TestFixtures.WorkspaceDirectory,
		];

		HashSet<string> known = [.. DiagnosticIdList.All.Select(id => id.Code)];

		var unknown = new List<string>();
		var mismatches = new List<string>();
		int count = 0;

		foreach (string folder in folders.Where(Directory.Exists))
		{
			using TestWorkspace workspace = TestWorkspace.CreateEmpty().CopyTreeFrom(folder);

			IReadOnlyList<CompilerDiagnostic> diagnostics = workspace.Analyze().Diagnostics;

			mismatches.AddRange(FrozenMessageTable.Mismatches(diagnostics));

			foreach (CompilerDiagnostic diagnostic in diagnostics)
			{
				count++;

				if (!known.Contains(diagnostic.Code))
					unknown.Add($"{Path.GetFileName(Path.GetDirectoryName(folder))}: {diagnostic.Code} {diagnostic.Message}");
			}
		}

		Assert.IsGreaterThan(folders.Length / 2, count, "The workspaces gave too few diagnostics to prove anything.");
		Assert.IsEmpty(unknown, string.Join("\n", unknown));
		Assert.IsEmpty(mismatches, string.Join("\n", mismatches));
	}

	private static CompilerDiagnostic Diagnostic(string code, DiagnosticSeverity severity) =>
		new()
		{
			Code = code,
			Message = "A message",
			Severity = severity,
		};
}
