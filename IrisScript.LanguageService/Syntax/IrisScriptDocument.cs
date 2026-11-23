using IrisScript.Kernel.Syntax;
using IrisScript.LanguageService.Syntax;

namespace IrisScript.LanguageService;

/// <summary>
/// Holds the syntax of one script, include or language file, read without stopping at an error, as a token stream and
/// as lines and sections.
/// </summary>
/// <remarks>
/// The parse follows the compiler's line rules, its comments, <c>&gt;</c> continuations, commas and headers, but
/// reports nothing: the compiler stays the only source of diagnostics. An instance never changes, so any thread may
/// read it.
/// </remarks>
public sealed class IrisScriptDocument
{
	private readonly IReadOnlyList<string> _lines;

	private IrisScriptDocument(
		IrisScriptDocumentKind kind,
		IReadOnlyList<string> lines,
		IReadOnlyList<SyntaxToken> tokens,
		IReadOnlyList<SyntaxLine> syntaxLines,
		IReadOnlyList<SyntaxSection> sections
	)
	{
		Kind = kind;
		_lines = lines;
		Tokens = tokens;
		Lines = syntaxLines;
		Sections = sections;
		Includes = [.. syntaxLines.Where(line => line.Kind == SyntaxLineKind.Include)];
		Defines = [.. syntaxLines.Where(line => line.Kind == SyntaxLineKind.Define)];
		PluginLines =
		[
			.. syntaxLines.Where(line => line.Kind == SyntaxLineKind.Command && line.Name.Equals("Plugin=", StringComparison.OrdinalIgnoreCase)),
		];
	}

	/// <summary>Gets the grammar the document was read with.</summary>
	public IrisScriptDocumentKind Kind { get; }

	/// <summary>
	/// Gets the number of lines, where a final line terminator starts no line, as the compiler counts them.
	/// </summary>
	public int LineCount => _lines.Count;

	/// <summary>Gets every token in document order, comments included, none overlapping another.</summary>
	public IReadOnlyList<SyntaxToken> Tokens { get; }

	/// <summary>Gets the logical lines that hold more than a comment, in document order.</summary>
	public IReadOnlyList<SyntaxLine> Lines { get; }

	/// <summary>Gets the sections in document order.</summary>
	public IReadOnlyList<SyntaxSection> Sections { get; }

	/// <summary>Gets the <c>#INCLUDE</c> lines in document order.</summary>
	public IReadOnlyList<SyntaxLine> Includes { get; }

	/// <summary>Gets the <c>#DEFINE</c> lines in document order, the <c>#DEFINE @plugin</c> lines included.</summary>
	public IReadOnlyList<SyntaxLine> Defines { get; }

	/// <summary>Gets the <c>Plugin=</c> lines in document order, which a compile reads before any other line.</summary>
	public IReadOnlyList<SyntaxLine> PluginLines { get; }

	/// <summary>Reads a document of a kind.</summary>
	/// <remarks>
	/// The text is the document as an editor holds it; a Ctrl-Z, which ends a file for the compiler, is text here.
	/// </remarks>
	public static IrisScriptDocument Parse(string text, IrisScriptDocumentKind kind = IrisScriptDocumentKind.Script)
	{
		ArgumentNullException.ThrowIfNull(text);

		var lines = new ChunkedList<string>();

		foreach (Range range in SourceLines.Ranges(text))
			lines.Add(text[range]);

		DocumentSyntax syntax = kind == IrisScriptDocumentKind.Language ? LanguageDocumentParser.Parse(lines) : ScriptDocumentParser.Parse(lines);

		return new IrisScriptDocument(kind, lines, syntax.Tokens, syntax.Lines, syntax.Sections);
	}

	/// <summary>Gets the text of a 0-based line without its terminator.</summary>
	/// <exception cref="ArgumentOutOfRangeException"><paramref name="line"/> is not a line of the document.</exception>
	/// <remarks>
	/// The line after the last one is empty, where an editor or a language server client counts a line after a final
	/// terminator that <see cref="LineCount"/> leaves out, so a position on it reads as an empty line.
	/// </remarks>
	public string GetLineText(int line)
	{
		ArgumentOutOfRangeException.ThrowIfNegative(line);
		ArgumentOutOfRangeException.ThrowIfGreaterThan(line, _lines.Count);

		return line == _lines.Count ? string.Empty : _lines[line];
	}

	/// <summary>
	/// Gets the section a line belongs to, or <see langword="null"/> for a line before the first header.
	/// </summary>
	public SyntaxSection? SectionOf(SyntaxLine line)
	{
		ArgumentNullException.ThrowIfNull(line);
		return line.SectionIndex >= 0 && line.SectionIndex < Sections.Count ? Sections[line.SectionIndex] : null;
	}
}
