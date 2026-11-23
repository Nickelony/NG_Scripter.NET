using IrisScript.Kernel.Infrastructure;
using IrisScript.Kernel.Runtime;
using IrisScript.Kernel.Syntax;
using IrisScript.LanguageService.Features;

namespace IrisScript.LanguageService;

/// <summary>
/// Finds the files of a project's script: <c>Script.txt</c>, the files its includes open, and the language files its
/// <c>[Language]</c> section lists.
/// </summary>
/// <remarks>
/// It reads each file through the overlay, so an unsaved buffer counts as written, and it never stops at an error. A
/// host asks <see cref="KindOf"/> how to parse a buffer, and the include graph lets it tell which files a change
/// reaches.
/// </remarks>
public sealed class IrisScriptProjectFiles
{
	private readonly HashSet<string> _scriptFiles = new(StringComparer.OrdinalIgnoreCase);
	private readonly HashSet<string> _languageFiles = new(StringComparer.OrdinalIgnoreCase);

	private IrisScriptProjectFiles(string scriptFile, IReadOnlyList<IrisScriptInclude> includes, IReadOnlyList<string> languageFiles)
	{
		ScriptFile = scriptFile;
		Includes = includes;
		LanguageFiles = languageFiles;

		if (scriptFile.Length > 0)
			_scriptFiles.Add(scriptFile);

		_scriptFiles.UnionWith(includes.Where(include => include.TargetExists).Select(include => include.TargetPath));
		_languageFiles.UnionWith(languageFiles);
	}

	/// <summary>Gets the full path of <c>Script.txt</c>, or an empty path when the script folder of the options is blank.</summary>
	public string ScriptFile { get; }

	/// <summary>Gets the edges of the include graph in reading order, each file read once.</summary>
	public IReadOnlyList<IrisScriptInclude> Includes { get; }

	/// <summary>Gets the full paths of the language files, in the order the <c>File=</c> lines list them.</summary>
	public IReadOnlyList<string> LanguageFiles { get; }

	/// <summary>Reads the script files of a project's options, preferring the files an overlay holds.</summary>
	/// <remarks>
	/// A blank script folder, and a file or a name that no path can hold, give no file and no error, as the compiler
	/// finds none.
	/// </remarks>
	public static IrisScriptProjectFiles Read(IrisScriptCompilerOptions options, VirtualFileSystem? overlay = null)
	{
		ArgumentNullException.ThrowIfNull(options);

		if (string.IsNullOrWhiteSpace(options.ScriptDirectory))
			return new IrisScriptProjectFiles(string.Empty, [], []);

		var paths = new PathResolver();
		string scriptDirectory = paths.ResolveFullPath(options.ScriptDirectory);

		string scriptFile = PathUtilities.FullPathOrSelf(paths.ResolveFullPath(Path.Combine(options.ScriptDirectory, CompilerFileNames.ScriptTxt)));

		var includes = new List<IrisScriptInclude>();
		var languageFiles = new List<string>();
		var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

		ReadFile(scriptFile, scriptDirectory, overlay, new ReadState(Depth: 0, IncludingSection: null), visited, includes, languageFiles, paths);

		return new IrisScriptProjectFiles(scriptFile, includes, [.. languageFiles.Distinct(StringComparer.OrdinalIgnoreCase)]);
	}

	/// <summary>
	/// Tells how to parse a file of the project, or gives <see langword="null"/> for a file the script never reaches
	/// and for a blank or invalid path.
	/// </summary>
	public IrisScriptDocumentKind? KindOf(string path)
	{
		ArgumentNullException.ThrowIfNull(path);

		if (PathUtilities.FullPathOrNull(path) is not { } fullPath)
			return null;

		if (_scriptFiles.Contains(fullPath))
			return IrisScriptDocumentKind.Script;

		return _languageFiles.Contains(fullPath) ? IrisScriptDocumentKind.Language : null;
	}

	/// <summary>Where a file is read from: how deep its include chain is, and the section of the line that includes it.</summary>
	/// <param name="Depth">The number of includes above the file.</param>
	/// <param name="IncludingSection">
	/// The section of the <c>#INCLUDE</c> line, which the lines of the file above its first header take, or
	/// <see langword="null"/> for <c>Script.txt</c> itself, whose lines above its first header belong to no section.
	/// </param>
	private readonly record struct ReadState(int Depth, ScriptSectionKind? IncludingSection);

	/// <summary>
	/// Reads a file and the files it includes, in the order the compiler reads them, and gives the section that the file ends in.
	/// </summary>
	/// <remarks>
	/// The compiler reads an include as part of one stream, so the section that the include ends in carries on in the including file
	/// until its next header.
	/// </remarks>
	private static ScriptSectionKind? ReadFile(
		string path,
		string scriptDirectory,
		VirtualFileSystem? overlay,
		ReadState state,
		HashSet<string> visited,
		List<IrisScriptInclude> includes,
		List<string> languageFiles,
		PathResolver paths
	)
	{
		if (IncludeLimits.IsTooDeep(state.Depth) || !visited.Add(path) || ReadText(path, overlay) is not { } text)
			return state.IncludingSection;

		var document = IrisScriptDocument.Parse(text);
		string folder = Path.GetDirectoryName(path) ?? string.Empty;

		(int Section, ScriptSectionKind? Kind)? carried = null;
		ScriptSectionKind? last = state.IncludingSection;

		foreach (SyntaxLine line in document.Lines)
		{
			// The compiler fails a File= line above the first section, and a line of an include above its header takes the section of
			// the including line, so only a File= line that stands in [Language] by either rule is a language file.
			ScriptSectionKind? kind = carried is { } carry && carry.Section == line.SectionIndex ? carry.Kind : SectionKindOf(document, line, state);
			last = kind;

			if (
				kind == ScriptSectionKind.Language
				&& line.Kind == SyntaxLineKind.Command
				&& line.Name.Equals("File=", StringComparison.OrdinalIgnoreCase)
				&& line.Arguments.Count >= 2
			)
			{
				if (PathUtilities.FullPathOrNull(paths.ResolveScriptPath(scriptDirectory, line.Arguments[1].Text)) is { } languageFile)
					languageFiles.Add(languageFile);
			}

			if (line.Kind != SyntaxLineKind.Include || LinkProvider.Resolve(line, folder, scriptDirectory, paths, overlay) is not { } link)
				continue;

			includes.Add(new IrisScriptInclude(path, link.Range, link.TargetPath, link.TargetExists));

			if (link.TargetExists)
			{
				var inner = new ReadState(state.Depth + 1, kind);
				carried = (line.SectionIndex, ReadFile(link.TargetPath, scriptDirectory, overlay, inner, visited, includes, languageFiles, paths));
			}
		}

		return last;
	}
	private static ScriptSectionKind? SectionKindOf(IrisScriptDocument document, SyntaxLine line, ReadState state) =>
		document.SectionOf(line)?.Kind ?? state.IncludingSection;

	/// <summary>
	/// Reads a file as the compiler reads it, by its byte-order mark or as Windows-1252 and cut at its first Ctrl-Z, or gives
	/// <see langword="null"/>.
	/// </summary>
	/// <remarks>
	/// The compiler drops the text after a Ctrl-Z and fails on it, and the walk, which reports nothing, follows the lines the compiler
	/// reads, so an include after the mark opens no file.
	/// </remarks>
	private static string? ReadText(string path, VirtualFileSystem? overlay)
	{
		if (!VirtualFileSystem.FileExists(path, overlay))
			return null;

		try
		{
			EndOfFileMark.TryCut(VirtualFileSystem.ReadAllText(path, overlay, out _), out string content, out _);
			return content;
		}
		catch (Exception ex) when (ex.IsFileAccessFault())
		{
			// An unreadable file has no lines to follow; the compiler's diagnostics report it.
			return null;
		}
	}
}
