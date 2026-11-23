using IrisScript.Kernel.Runtime;

namespace IrisScript.Pipeline;

/// <summary>Per-run context shared by the analysis stage.</summary>
/// <remarks>
/// <c>Options</c> are fully resolved, and <c>Overlay</c> holds the optional in-memory text of dirty editor buffers.
/// </remarks>
internal sealed record AnalysisContext(
	CompilationRun Run,
	IrisScriptCompilerOptions Options,
	AnalysisPaths Paths,
	VirtualFileSystem? Overlay,
	CancellationToken Token
);
