using System.Collections.Concurrent;

namespace IrisScript.Tests.Support;

/// <summary>
/// Collects the diagnostics that every sink of the test run records and holds each to the frozen code of its message, so a
/// call site that carries another frozen code fails the run.
/// </summary>
/// <remarks>
/// <see cref="TestAssembly"/> installs it as the observer of <see cref="DiagnosticSink"/>, so it sees the workspace compiles, the
/// units that build a sink and the language service alike, and the loader tests record the include errors that report through
/// no sink. That is 180 of the 196 frozen codes. No test produces IRIS1001, 1002, 2025, 2028, 5010, 5023, 5026, 6010, 6011,
/// 6016, 6017, 6018, 7001, 7002, 7003 and 7011, so a swap at those sites is not caught.
/// </remarks>
internal static class DiagnosticCodeNet
{
	private static readonly ConcurrentDictionary<string, byte> s_mismatches = new(StringComparer.Ordinal);

	/// <summary>Notes each diagnostic of a result whose code differs from the frozen code of its message.</summary>
	internal static void Record(IEnumerable<CompilerDiagnostic> diagnostics)
	{
		foreach (string mismatch in FrozenMessageTable.Mismatches(diagnostics))
			s_mismatches.TryAdd(mismatch, 0);
	}

	/// <summary>Lists the mismatches noted so far, in order.</summary>
	internal static string[] Mismatches() => [.. s_mismatches.Keys.Order(StringComparer.Ordinal)];
}
