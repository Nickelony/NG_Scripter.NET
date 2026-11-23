namespace IrisScript.LanguageService;

/// <summary>The syntax of a command in one section, as the help writes it.</summary>
public sealed class ReferenceSyntax
{
	public ReferenceSyntax(string? section, string text, IReadOnlyList<ReferenceParameter> parameters)
	{
		Section = section;
		Text = text;
		Parameters = parameters;
	}

	/// <summary>
	/// Gets the section the syntax applies to, such as <c>Level</c>, or <see langword="null"/> for a directive,
	/// which any section takes.
	/// </summary>
	public string? Section { get; init; }

	/// <summary>Gets the syntax line, starting with the command name, which may end in a <c>;</c> remark.</summary>
	public string Text { get; init; }

	/// <summary>Gets the arguments of the line in order, each a part of <see cref="Text"/>.</summary>
	public IReadOnlyList<ReferenceParameter> Parameters { get; init; }
}
