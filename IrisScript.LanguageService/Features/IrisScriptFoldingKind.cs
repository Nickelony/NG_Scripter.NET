namespace IrisScript.LanguageService;

/// <summary>Tells what a folding range folds, and so which kind an LSP folding range takes.</summary>
/// <remarks>
/// IrisScript has no region markers, so no value maps to the LSP kind <c>region</c>.
/// </remarks>
public enum IrisScriptFoldingKind
{
	/// <summary>A <c>[Header]</c> section up to the next header; the LSP kind is the custom string <c>"section"</c>.</summary>
	/// <remarks>
	/// LSP 3.17 allows a custom kind string, and a client that does not know it reads the range as an ordinary block.
	/// </remarks>
	Section,

	/// <summary>One command that <c>&gt;</c> continues over several lines; it maps to no LSP kind.</summary>
	Continuation,

	/// <summary>A run of comment lines; the LSP kind is <c>comment</c>.</summary>
	Comment,

	/// <summary>A run of <c>#INCLUDE</c> lines; the LSP kind is <c>imports</c>.</summary>
	Imports,
}
