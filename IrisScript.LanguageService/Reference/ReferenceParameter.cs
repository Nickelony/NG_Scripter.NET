namespace IrisScript.LanguageService;

/// <summary>One argument of a syntax line, as the line spells it.</summary>
public sealed record ReferenceParameter
{
	public ReferenceParameter(string label, string? flagPrefix, bool isArray)
	{
		Label = label;
		FlagPrefix = flagPrefix;
		IsArray = isArray;
	}

	/// <summary>Gets the text of the argument, which the syntax line holds as written.</summary>
	public string Label { get; init; }

	/// <summary>
	/// Gets the prefix of the constants the argument takes, such as <c>ADD_</c>, or
	/// <see langword="null"/> when it names none.
	/// </summary>
	public string? FlagPrefix { get; init; }

	/// <summary>
	/// Gets a value indicating whether the argument is an array, which takes every remaining value of the line.
	/// </summary>
	public bool IsArray { get; init; }
}
