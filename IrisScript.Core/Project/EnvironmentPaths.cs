using IrisScript.Kernel.Infrastructure;
using IrisScript.Kernel.Runtime;

namespace IrisScript.Project;

/// <summary>Gives the paths of the inputs an environment reads, which the read and the stamp both take from here.</summary>
/// <remarks>
/// A path resolves to the casing it has on disk, as a compile resolves it, so a case-sensitive file system finds the same
/// file for the stamp as for the read. A blank path of the options gives an empty path, which names no file, so a blank
/// folder never reads the current folder. A path that does not normalize is kept as written, for the read to report.
/// A dialect without the NG layer reads no <c>Objects.h</c>, and one without plugins reads no plugin folder.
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

	internal static string ObjectsH(IrisScriptCompilerOptions options, PathResolver? paths = null) =>
		string.IsNullOrWhiteSpace(options.EngineDirectory) || !DialectProfile.For(options.Dialect).Supports(DialectFeature.NgCommands)
			? string.Empty
			: Resolve(Path.Combine(options.EngineDirectory, CompilerFileNames.ObjectsH), paths);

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
