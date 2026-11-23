namespace IrisScript.Pipeline;

/// <summary>Validated paths extracted from <see cref="IrisScriptCompilerOptions"/> for a compilation analysis run.</summary>
/// <remarks>
/// <c>ScriptFile</c> is the resolved <c>Script.txt</c> path. The NG stage resolves the constants file and the plugin
/// folder, which a TR4 run never reads.
/// </remarks>
internal sealed record AnalysisPaths(string EngineDirectory, string ScriptDirectory, string ScriptFile);
