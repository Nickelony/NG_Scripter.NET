namespace IrisScript.LanguageService;

/// <summary>One argument of a line: its text, trimmed as the compiler trims it, and its range.</summary>
/// <remarks>
/// An empty argument, as two commas in a row write, has an empty range where its text would stand.
/// </remarks>
public sealed record SyntaxArgument
{
	public SyntaxArgument(string text, ScriptRange range)
	{
		Text = text;
		Range = range;
	}

	/// <summary>Gets the text of the argument.</summary>
	public string Text { get; init; }

	/// <summary>Gets the range the text covers.</summary>
	public ScriptRange Range { get; init; }
}
