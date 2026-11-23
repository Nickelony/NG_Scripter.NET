namespace IrisScript.LanguageService;

/// <summary>
/// A logical line of a document that holds more than a comment, with the lines that a <c>&gt;</c> joins to it.
/// </summary>
public sealed class SyntaxLine
{
	public SyntaxLine(
		SyntaxLineKind kind,
		ScriptRange range,
		string name,
		ScriptRange nameRange,
		IReadOnlyList<SyntaxArgument> arguments,
		int sectionIndex
	)
	{
		Kind = kind;
		Range = range;
		Name = name;
		NameRange = nameRange;
		Arguments = arguments;
		SectionIndex = sectionIndex;
	}

	/// <summary>Gets what the line holds.</summary>
	public SyntaxLineKind Kind { get; init; }

	/// <summary>Gets the text of the line without its comments, across every line a <c>&gt;</c> joins.</summary>
	public ScriptRange Range { get; init; }

	/// <summary>
	/// Gets the command name with its <c>=</c>, the directive word or the header as written; empty for a
	/// string and an invalid line.
	/// </summary>
	public string Name { get; init; }

	/// <summary>Gets the range of <see cref="Name"/> without the <c>=</c>, or an empty range.</summary>
	public ScriptRange NameRange { get; init; }

	/// <summary>Gets the arguments in order.</summary>
	public IReadOnlyList<SyntaxArgument> Arguments { get; init; }

	/// <summary>
	/// Gets the index of the section the line belongs to in <see cref="IrisScriptDocument.Sections"/>,
	/// or <c>-1</c> before the first header.
	/// </summary>
	public int SectionIndex { get; init; }
}
