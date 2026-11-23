namespace IrisScript.LanguageService;

/// <summary>A section of a document, from its header to its last line that holds more than a comment.</summary>
public sealed record SyntaxSection
{
	public SyntaxSection(ScriptSectionKind kind, string name, ScriptRange headerRange, ScriptRange range)
	{
		Kind = kind;
		Name = name;
		HeaderRange = headerRange;
		Range = range;
	}

	/// <summary>Gets the section the header names.</summary>
	public ScriptSectionKind Kind { get; init; }

	/// <summary>Gets the text between the brackets of the header, as written.</summary>
	public string Name { get; init; }

	/// <summary>Gets the range of the header, brackets included.</summary>
	public ScriptRange HeaderRange { get; init; }

	/// <summary>Gets the range from the header to the end of the last line of the section.</summary>
	public ScriptRange Range { get; init; }
}
