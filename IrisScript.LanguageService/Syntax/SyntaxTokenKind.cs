namespace IrisScript.LanguageService;

/// <summary>Tells what a token of the syntax model is, by its shape alone.</summary>
/// <remarks>
/// The shape does not say what a name means; the semantic tokens of the language service tell that.
/// </remarks>
public enum SyntaxTokenKind
{
	/// <summary>A comment, from its <c>;</c> or <c>//</c> to the end of the line.</summary>
	Comment,

	/// <summary>A bracketed section header, brackets included.</summary>
	SectionHeader,

	/// <summary>
	/// A directive word, such as <c>#INCLUDE</c>, or the end mark <c>THE LAST STRING ENTRY</c> of a language file.
	/// </summary>
	Directive,

	/// <summary>The name of a command, without its <c>=</c>.</summary>
	CommandName,

	/// <summary>The <c>=</c> after a command name.</summary>
	Equals,

	/// <summary>The comma between two arguments.</summary>
	Comma,

	/// <summary>The <c>&gt;</c> that continues a line on the next one.</summary>
	Continuation,

	/// <summary>A numeric literal, such as <c>12</c>, <c>$1F</c> or <c>&amp;H1F</c>.</summary>
	Number,

	/// <summary>A name in an expression, such as a constant, a slot or a <c>#DEFINE</c>.</summary>
	Name,

	/// <summary>The <c>+</c> or <c>-</c> of an expression.</summary>
	Operator,

	/// <summary>Text that is no expression, such as a level name, a path or a string of a language file.</summary>
	Text,

	/// <summary>
	/// Text that fits no line of the grammar, such as a line without <c>=</c> or text after a header.
	/// </summary>
	Unknown,
}
