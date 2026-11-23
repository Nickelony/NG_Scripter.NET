namespace IrisScript.LanguageService;

/// <summary>A named constant of <c>scripter_constants.txt</c> or of a plugin script.</summary>
public sealed record ReferenceConstant
{
	public ReferenceConstant(string name, int value, string? description)
	{
		Name = name;
		Value = value;
		Description = description;
	}

	/// <summary>Gets the name as its first definition writes it.</summary>
	public string Name { get; init; }

	/// <summary>Gets the value that the compiler reads for the name.</summary>
	public int Value { get; init; }

	/// <summary>
	/// Gets the remark of the line, with each <c>&gt;</c> read as a line break, or <see langword="null"/>
	/// when the line has none.
	/// </summary>
	public string? Description { get; init; }
}
