using IrisScript.Kernel.Infrastructure;
using IrisScript.Kernel.Syntax;

namespace IrisScript.LanguageService.Features;

/// <summary>Resolves the file each <c>#INCLUDE</c> line opens, with the compiler's include rules.</summary>
/// <remarks>
/// The compiler looks beside the including file and in the script folder by the name after its last <c>\</c> or
/// <c>:</c> (PD-16), and takes the casing of the file on disk (PD-29); a target that exists in either place wins in
/// that order. A name that no path can hold, such as one with a U+0000 character, opens no file, as the compiler finds
/// none, so it gives no link.
/// </remarks>
internal static class LinkProvider
{
	internal static IReadOnlyList<IrisScriptDocumentLink> GetLinks(
		IrisScriptDocument document,
		string documentPath,
		string scriptDirectory,
		VirtualFileSystem? overlay
	)
	{
		if (document.Includes.Count == 0 || PathUtilities.FullPathOrNull(documentPath) is not { } fullDocumentPath)
			return [];

		var links = new List<IrisScriptDocumentLink>();

		// One resolver for the request lists each folder once, as an analysis does.
		var paths = new PathResolver();
		string folder = Path.GetDirectoryName(fullDocumentPath) ?? string.Empty;

		foreach (SyntaxLine include in document.Includes)
		{
			if (Resolve(include, folder, scriptDirectory, paths, overlay) is { } link)
				links.Add(link);
		}

		return links;
	}

	/// <summary>Resolves one <c>#INCLUDE</c> line, or gives <see langword="null"/> for a line without a usable name.</summary>
	/// <param name="include">The line.</param>
	/// <param name="folder">The folder of the including file.</param>
	/// <param name="scriptDirectory">The script folder, or a blank path that offers no second place to look.</param>
	/// <param name="paths">The resolver that lists the folders it reads once.</param>
	/// <param name="overlay">The unsaved files of the editor, or <see langword="null"/>.</param>
	internal static IrisScriptDocumentLink? Resolve(
		SyntaxLine include,
		string folder,
		string scriptDirectory,
		PathResolver paths,
		VirtualFileSystem? overlay
	)
	{
		if (include.Arguments.Count == 0 || string.IsNullOrWhiteSpace(include.Arguments[0].Text))
			return null;

		SyntaxArgument name = include.Arguments[0];

		IncludeLocator.IncludeCandidates candidates = IncludeLocator.Locate(name.Text, folder, scriptDirectory, paths, overlay);

		if (PathUtilities.FullPathOrNull(candidates.Beside) is not { } beside)
			return null;

		if (candidates.BesideExists)
			return new IrisScriptDocumentLink(name.Range, beside, targetExists: true);

		if (PathUtilities.FullPathOrNull(candidates.InScriptFolder) is { } inScriptFolder && candidates.InScriptFolderExists)
			return new IrisScriptDocumentLink(name.Range, inScriptFolder, targetExists: true);

		return new IrisScriptDocumentLink(name.Range, beside, targetExists: false);
	}
}
