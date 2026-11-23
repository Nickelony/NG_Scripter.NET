using IrisScript.Kernel.Diagnostics;
using IrisScript.Kernel.Runtime;

namespace IrisScript.Tests.Kernel.Diagnostics;

[TestClass]
[TestCategory("Fast")]
public sealed class FindingJournalTests
{
	// A step that writes lines, an error, a hint and a warning in an order that matters.
	private static void Step(CompilerLog log, DiagnosticSink diagnostics)
	{
		log.Log("first");
		log.LogVerbose("detail", indent: 1);
		diagnostics.Warning(DiagnosticIds.ObjectsHNotFound, "Objects.h was not found", SourceLocation.InFile("C:/Objects.h"));
		diagnostics.Hint(DiagnosticIds.ObjectsHNotFound, "a hint", new SourceLocation(3, File: "C:/x.txt"));
		log.Log("second");
		diagnostics.Error(DiagnosticIds.ObjectsHEnumMissing, "an error", new SourceLocation(4, 2, 5, "C:/y.txt"));
		log.LogVerbose("last detail");
	}

	[TestMethod]
	public void ReplayTo_WritesTheLogAndTheDiagnosticsAsTheStepWroteThem()
	{
		var direct = new CompilationRun(conciseLogging: false);
		Step(direct.Logger, direct.Diagnostics);

		var journal = new FindingJournal();
		Step(journal.Log, journal.Diagnostics);

		var replayed = new CompilationRun(conciseLogging: false);
		journal.ReplayTo(replayed.Logger, replayed.Diagnostics);

		Assert.AreEqual(direct.Logger.GetText(), replayed.Logger.GetText());
		Assert.AreSequenceEqual(Describe(direct.Diagnostics.Recorded), Describe(replayed.Diagnostics.Recorded));
		Assert.AreEqual(3, replayed.Diagnostics.Recorded.Count);
		Assert.IsTrue(replayed.Diagnostics.HasErrors());
	}

	[TestMethod]
	public void ReplayTo_StreamsTheEntriesInTheOrderOfTheStep()
	{
		var direct = new List<(LogSeverity Severity, string Message)>();
		var replayed = new List<(LogSeverity Severity, string Message)>();

		var directRun = new CompilationRun(conciseLogging: false, entry => direct.Add((entry.Severity, entry.FormattedMessage)));
		Step(directRun.Logger, directRun.Diagnostics);

		var journal = new FindingJournal();
		Step(journal.Log, journal.Diagnostics);

		var replayRun = new CompilationRun(conciseLogging: false, entry => replayed.Add((entry.Severity, entry.FormattedMessage)));
		journal.ReplayTo(replayRun.Logger, replayRun.Diagnostics);

		Assert.AreSequenceEqual(direct, replayed);
		Assert.HasCount(6, replayed);
	}

	[TestMethod]
	public void ReplayTo_AConciseLogDropsTheVerboseLines_AsTheStepWouldHaveWrittenThem()
	{
		var direct = new CompilationRun(conciseLogging: true);
		Step(direct.Logger, direct.Diagnostics);

		var journal = new FindingJournal();
		Step(journal.Log, journal.Diagnostics);

		var replayed = new CompilationRun(conciseLogging: true);
		journal.ReplayTo(replayed.Logger, replayed.Diagnostics);

		Assert.AreEqual(direct.Logger.GetText(), replayed.Logger.GetText());
		Assert.HasCount(4, replayed.Logger.GetText().Split(Environment.NewLine), "Two lines, a warning and an error: the two verbose lines are gone.");
	}

	[TestMethod]
	public void ReplayDiagnosticsTo_WritesTheDiagnosticsAndNoOtherLine()
	{
		var journal = new FindingJournal();
		Step(journal.Log, journal.Diagnostics);

		var run = new CompilationRun(conciseLogging: false);
		journal.ReplayDiagnosticsTo(run.Diagnostics);

		Assert.HasCount(3, run.Diagnostics.Recorded);
		Assert.HasCount(2, run.Logger.GetText().Split(Environment.NewLine), "The warning and the error write their own lines, and the hint writes none.");
	}

	[TestMethod]
	public void ReplayTo_IsRepeatable_AndEachReplayIsAlone()
	{
		var journal = new FindingJournal();
		Step(journal.Log, journal.Diagnostics);

		var first = new CompilationRun(conciseLogging: false);
		var second = new CompilationRun(conciseLogging: false);

		journal.ReplayTo(first.Logger, first.Diagnostics);
		journal.ReplayTo(second.Logger, second.Diagnostics);
		journal.ReplayTo(second.Logger, second.Diagnostics);

		Assert.HasCount(3, first.Diagnostics.Recorded);
		Assert.HasCount(6, second.Diagnostics.Recorded);
		Assert.HasCount(3, journal.Recorded);
	}

	private static IEnumerable<string> Describe(IEnumerable<CompilerDiagnostic> diagnostics) =>
		diagnostics.Select(diagnostic =>
			$"{diagnostic.Severity} {diagnostic.Code} {diagnostic.SourceFile}:{diagnostic.LineNumber}:{diagnostic.Column}:{diagnostic.Length} {diagnostic.Message}"
		);
}
