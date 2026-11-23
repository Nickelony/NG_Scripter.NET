namespace IrisScript.Kernel.Diagnostics;

/// <summary>
/// Records the log lines and the diagnostics that a step reports, in the order it reports them, so a later run replays them
/// as if the step had run there.
/// </summary>
/// <remarks>
/// A step that reads inputs once, such as the loading of a project's constants file, writes to the journal's log and sink, and
/// each run that uses the result replays the journal into its own log and sink. The journal records every verbose line, and a
/// concise log drops them as it replays. An instance never changes once the step ends, so any thread may replay it.
/// </remarks>
internal sealed class FindingJournal
{
	private readonly List<object> _items = [];

	/// <summary>Initializes an empty journal.</summary>
	internal FindingJournal()
	{
		Log = new CompilerLog(conciseLogging: false, RecordLine);
		Diagnostics = new DiagnosticSink(Log, _items.Add);
	}

	/// <summary>Gets the log that the step writes to.</summary>
	internal CompilerLog Log { get; }

	/// <summary>Gets the sink that the step reports its diagnostics to.</summary>
	internal DiagnosticSink Diagnostics { get; }

	/// <summary>Gets the diagnostics recorded so far, in order.</summary>
	internal IReadOnlyList<CompilerDiagnostic> Recorded => Diagnostics.Recorded;

	/// <summary>Writes each recorded line to a log and each recorded diagnostic to a sink, in the order they were recorded.</summary>
	internal void ReplayTo(CompilerLog log, DiagnosticSink diagnostics)
	{
		foreach (object item in _items)
		{
			if (item is CompilerDiagnostic diagnostic)
				diagnostics.Report(diagnostic);
			else
				log.Replay((LogEntry)item);
		}
	}

	/// <summary>Writes each recorded diagnostic to a sink, and none of the log lines.</summary>
	internal void ReplayDiagnosticsTo(DiagnosticSink diagnostics)
	{
		foreach (CompilerDiagnostic diagnostic in Recorded)
			diagnostics.Report(diagnostic);
	}

	/// <summary>Keeps a log line, except a diagnostic's own, which reaches the log through the sink when the journal replays it.</summary>
	private void RecordLine(LogEntry entry)
	{
		if (entry.Severity is not (LogSeverity.Warning or LogSeverity.Error))
			_items.Add(entry);
	}
}
