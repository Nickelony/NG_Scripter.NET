namespace IrisScript.LanguageService;

/// <summary>
/// Reads the diagnostics of an analysis: each carries its stable <see cref="CompilerDiagnostic.Code"/>, and the analysis
/// says whether it stopped at an error before it checked the rest of the project.
/// </summary>
/// <remarks>
/// The compiler stops at the first error of the options, of the read and the parse of the script, and of the language
/// files, and then checks nothing after it, so a host shows the stop rather than read the missing problems as none. The compiler's result says whether the analysis reached the composition, which <see cref="IsStopped"/> reads.
/// It takes the diagnostics and that flag, never a result type of the compiler, and changes nothing the compiler reports. Two instances are never equal, because
/// the class holds a list.
/// </remarks>
public sealed class IrisScriptAnalysis
{
	private IrisScriptAnalysis(IReadOnlyList<CompilerDiagnostic> diagnostics, CompilerDiagnostic? stoppedAt)
	{
		Diagnostics = diagnostics;
		StoppedAt = stoppedAt;
	}

	/// <summary>Gets the diagnostics in the order the compiler reported them, each with its code.</summary>
	public IReadOnlyList<CompilerDiagnostic> Diagnostics { get; }

	/// <summary>Gets the error the analysis stopped at, or <see langword="null"/> when it ran to its end.</summary>
	public CompilerDiagnostic? StoppedAt { get; }

	/// <summary>
	/// Gets a value indicating whether the analysis stopped at an error and left the rest of the project unchecked.
	/// </summary>
	public bool IsStopped => StoppedAt is not null;

	/// <summary>Reads the diagnostics of an analysis, in the order the compiler reported them.</summary>
	/// <param name="diagnostics">The diagnostics of the compiler's result.</param>
	/// <param name="reachedComposition">
	/// What <c>ReachedComposition</c> of the compiler's result says: whether the analysis ran every step up to the
	/// composition of the outputs.
	/// </param>
	/// <remarks>
	/// An analysis that did not reach the composition stopped at its last error, because a step that stops reports no
	/// problem after it.
	/// </remarks>
	public static IrisScriptAnalysis From(IReadOnlyList<CompilerDiagnostic> diagnostics, bool reachedComposition)
	{
		ArgumentNullException.ThrowIfNull(diagnostics);

		CompilerDiagnostic[] copy = [.. diagnostics];
		CompilerDiagnostic? stoppedAt = reachedComposition ? null : Array.FindLast(copy, diagnostic => diagnostic.IsError);

		return new IrisScriptAnalysis(copy, stoppedAt);
	}
}
