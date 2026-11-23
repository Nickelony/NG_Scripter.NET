using IrisScript.Kernel.Infrastructure;
using IrisScript.Kernel.Runtime;

namespace IrisScript.Project;

/// <summary>Gives the paths of the inputs an environment reads, which the read and the stamp both take from here.</summary>
/// <remarks>
/// A path resolves to the casing it has on disk, as a compile resolves it, so a case-sensitive file system finds the same
/// file for the stamp as for the read. A blank path of the options gives an empty path, which names no file, so a blank
/// folder never reads the current folder. A path that does not normalize is kept as written, for the read to report.
/// A dialect without the NG layer reads no <c>Objects.h</c>, and one without plugins reads no plugin folder. A blank engine folder
/// gives no <c>Objects.h</c>, and the default header is not read then either.
/// </remarks>
internal static class EnvironmentPaths
{
	/// <summary>
	/// Gets the constants file that the environment reads: the one of the options, or the one that ships beside the
	/// application when a dialect without the NG layer gives none, so the editor still knows the NG commands by name.
	/// </summary>
	internal static string EffectiveConstantsFilePath(IrisScriptCompilerOptions options) =>
		string.IsNullOrWhiteSpace(options.ConstantsFilePath) && !DialectProfile.For(options.Dialect).Supports(DialectFeature.NgCommands)
			? IrisScriptCompilerOptions.DefaultConstantsFilePath
			: options.ConstantsFilePath;

	internal static string ConstantsFile(IrisScriptCompilerOptions options, PathResolver? paths = null) => Resolve(EffectiveConstantsFilePath(options), paths);

	/// <summary>
	/// Gets the <c>Objects.h</c> that the environment reads: the engine folder's when it exists, else the default header when the
	/// options name one that exists, else the engine folder's path, which the read then reports as missing.
	/// </summary>
	internal static string ObjectsH(IrisScriptCompilerOptions options, PathResolver? paths = null, VirtualFileSystem? overlay = null) =>
		ChooseObjectsH(EngineObjectsH(options, paths), DefaultObjectsH(options, paths), overlay);

	/// <summary>Gets the path where the engine folder would hold <c>Objects.h</c>, or an empty path when the dialect or the options give none.</summary>
	internal static string EngineObjectsH(IrisScriptCompilerOptions options, PathResolver? paths = null) =>
		string.IsNullOrWhiteSpace(options.EngineDirectory) || !DialectProfile.For(options.Dialect).Supports(DialectFeature.NgCommands)
			? string.Empty
			: Resolve(Path.Combine(options.EngineDirectory, CompilerFileNames.ObjectsH), paths);

	/// <summary>Gets the default <c>Objects.h</c> of the options, or an empty path when the dialect or the options give none.</summary>
	internal static string DefaultObjectsH(IrisScriptCompilerOptions options, PathResolver? paths = null) =>
		DialectProfile.For(options.Dialect).Supports(DialectFeature.NgCommands) ? Resolve(options.DefaultObjectsHeaderPath ?? string.Empty, paths) : string.Empty;

	/// <summary>Picks the file to read: the engine folder's when it exists, else the default when it exists, else the engine folder's.</summary>
	internal static string ChooseObjectsH(string engineObjectsH, string defaultObjectsH, VirtualFileSystem? overlay)
	{
		if (engineObjectsH.Length == 0 || VirtualFileSystem.FileExists(engineObjectsH, overlay))
			return engineObjectsH;

		return defaultObjectsH.Length > 0 && VirtualFileSystem.FileExists(defaultObjectsH, overlay) ? defaultObjectsH : engineObjectsH;
	}

	internal static string PluginFolder(IrisScriptCompilerOptions options, PathResolver? paths = null) =>
		DialectProfile.For(options.Dialect).Supports(DialectFeature.Plugins) ? Resolve(options.PluginDirectory, paths) : string.Empty;

	/// <summary>Resolves a path of the options to its on-disk casing, or to an empty path when it is blank.</summary>
	/// <remarks>
	/// A resolver that keeps its answers spares the probes of a compile, and the default resolver keeps nothing, so a cache of
	/// environments sees a file that changed.
	/// </remarks>
	internal static string Resolve(string path, PathResolver? paths = null) =>
		string.IsNullOrWhiteSpace(path) ? string.Empty : (paths ?? PathResolver.Uncached).ResolveFullPath(path);

	/// <summary>Tells whether two paths of the options name the same place, without regard to case.</summary>
	internal static bool Same(string left, string right) => string.Equals(Normalize(left), Normalize(right), StringComparison.OrdinalIgnoreCase);

	private static string Normalize(string path) => string.IsNullOrWhiteSpace(path) ? string.Empty : PathUtilities.FullPathOrSelf(path);
}
