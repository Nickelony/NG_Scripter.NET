namespace IrisScript.LanguageService;

/// <summary>Tells what a line of a document holds, which decides how its name and arguments read.</summary>
public enum SyntaxLineKind
{
	/// <summary>A section header; the name is the header, brackets included.</summary>
	SectionHeader,

	/// <summary>
	/// A command; the name ends in its <c>=</c>, and the arguments are the values between its commas.
	/// </summary>
	Command,

	/// <summary>An <c>#INCLUDE</c> directive; its one argument is the file name, without its quotes.</summary>
	Include,

	/// <summary>A <c>#DEFINE</c> directive; its arguments are the name and the value, when written.</summary>
	Define,

	/// <summary>
	/// A <c>#FIRST_ID</c> directive, which the compiler skips; its one argument is the rest of the line.
	/// </summary>
	FirstId,

	/// <summary>
	/// A string of a language file; its arguments are the text, or the index and the text of an <c>[ExtraNG]</c>
	/// string.
	/// </summary>
	Text,

	/// <summary>A line that fits no other kind, such as one without <c>=</c> or with an unknown directive.</summary>
	Invalid,
}
