using IrisScript.Kernel.Infrastructure;

namespace IrisScript.Project;

/// <summary>Holds the resolved paths of the inputs an environment reads, which the stamp keeps from one check to the next.</summary>
/// <param name="ConstantsFile">The resolved path of the constants file, or an empty path when the options give none.</param>
/// <param name="ObjectsH">
/// The resolved path of the <c>Objects.h</c> that is read, which is the engine folder's, or the default header when the engine
/// folder has none, or an empty path without an engine folder.
/// </param>
/// <param name="PluginFolder">The resolved path of the plugin folder, or an empty path when the options give none.</param>
/// <param name="EngineObjectsH">The resolved path where the engine folder holds or would hold <c>Objects.h</c>, or an empty path.</param>
/// <param name="DefaultObjectsH">The resolved path of the default header, or an empty path when the options give none.</param>
/// <remarks>
/// Resolving a path probes each of its segments on disk, so a check that a cache runs on every request reuses the paths of the
/// load and resolves again only when an input reads as missing.
/// </remarks>
internal readonly record struct EnvironmentInputs(
	string ConstantsFile,
	string ObjectsH,
	string PluginFolder,
	string EngineObjectsH = "",
	string DefaultObjectsH = ""
)
{
	/// <summary>Resolves the inputs of the options to the casing they have on disk.</summary>
	/// <param name="options">The options of the project.</param>
	/// <param name="paths">The resolver of a compile run, or <see langword="null"/> for one that keeps nothing.</param>
	/// <param name="overlay">The unsaved files of an editor, which count as existing when the read file is chosen.</param>
	internal static EnvironmentInputs Resolve(IrisScriptCompilerOptions options, PathResolver? paths = null, VirtualFileSystem? overlay = null)
	{
		string engineObjectsH = EnvironmentPaths.EngineObjectsH(options, paths);
		string defaultObjectsH = EnvironmentPaths.DefaultObjectsH(options, paths);

		return new EnvironmentInputs(
			EnvironmentPaths.ConstantsFile(options, paths),
			EnvironmentPaths.ChooseObjectsH(engineObjectsH, defaultObjectsH, overlay),
			EnvironmentPaths.PluginFolder(options, paths),
			engineObjectsH,
			defaultObjectsH
		);
	}
}
