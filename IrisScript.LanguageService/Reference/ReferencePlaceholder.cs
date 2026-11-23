namespace IrisScript.LanguageService;

/// <summary>A variable placeholder, which a text replaces with the value of a variable.</summary>
public sealed record ReferencePlaceholder
{
	public ReferencePlaceholder(string code, string description)
	{
		Code = code;
		Description = description;
	}

	/// <summary>Gets the four hexadecimal digits of the placeholder, such as <c>0020</c>.</summary>
	public string Code { get; init; }

	/// <summary>Gets the variable the placeholder shows.</summary>
	public string Description { get; init; }
}
