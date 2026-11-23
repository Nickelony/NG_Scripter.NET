using IrisScript.Kernel.Infrastructure;

namespace IrisScript.Kernel.Syntax;

/// <summary>
/// Finds the file that an <c>#INCLUDE</c> name opens: beside the including file, or in the script folder by the name after
/// the last <c>\</c> or <c>:</c> of the name, with the casing of the files on disk and the files of an overlay counting.
/// </summary>
/// <remarks>
/// The compiler looks beside the including file first and in the script folder next, where VB6 looks in the script folder alone
/// (<c>Module1.bas:5031</c>, <c>SoloNome</c> in <c>MioModulo.bas:805-818</c>), so a folder written with <c>/</c> stays part of
/// the name (PD-16). The compiler fails when both exist and differ, and the language service takes the first that exists.
/// </remarks>
internal static class IncludeLocator
{
	/// <summary>
	/// Gets the name after the last <c>\</c> or <c>:</c> of an include name, which is the file that VB6 looks for in the script
	/// folder.
	/// </summary>
	internal static string BareName(string includeName) => includeName[(includeName.LastIndexOfAny(['\\', ':']) + 1)..];

	/// <summary>Resolves the two places that an include name may open, and tells which hold a file.</summary>
	/// <param name="includeName">The name as the line writes it.</param>
	/// <param name="includingFolder">The folder of the file that holds the line.</param>
	/// <param name="scriptDirectory">The script folder, or a blank path that offers no second place to look.</param>
	/// <param name="paths">The resolver that gives each path the casing it has on disk.</param>
	/// <param name="overlay">The unsaved files of an editor, which count as existing, or <see langword="null"/>.</param>
	internal static IncludeCandidates Locate(
		string includeName,
		string includingFolder,
		string scriptDirectory,
		PathResolver paths,
		VirtualFileSystem? overlay
	)
	{
		// The two candidates take the casing of the files on disk (PD-29).
		string beside = paths.ResolveScriptPath(includingFolder, includeName);

		// VB6 keeps the name after its last '\' or ':' and looks in the script folder, prefixing the folder to it as written.
		string? inScriptFolder = string.IsNullOrWhiteSpace(scriptDirectory)
			? null
			: paths.ResolveFullPath(Path.Join(scriptDirectory, BareName(includeName)));

		return new IncludeCandidates(
			Beside: beside,
			BesideExists: VirtualFileSystem.FileExists(beside, overlay),
			InScriptFolder: inScriptFolder,
			InScriptFolderExists: inScriptFolder is not null && VirtualFileSystem.FileExists(inScriptFolder, overlay)
		);
	}

	/// <summary>The two places an include name may open.</summary>
	/// <param name="Beside">The path beside the including file, which a name that holds a folder resolves against.</param>
	/// <param name="BesideExists">Whether a file, on disk or in the overlay, stands at <paramref name="Beside"/>.</param>
	/// <param name="InScriptFolder">The path in the script folder, or <see langword="null"/> when no script folder is named.</param>
	/// <param name="InScriptFolderExists">Whether a file stands at <paramref name="InScriptFolder"/>.</param>
	internal readonly record struct IncludeCandidates(string Beside, bool BesideExists, string? InScriptFolder, bool InScriptFolderExists);
}
