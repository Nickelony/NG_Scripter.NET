namespace IrisScript.LanguageService;

/// <summary>An object whose OCB setting the help explains.</summary>
public sealed record ReferenceOcb
{
	public ReferenceOcb(string name, string description)
	{
		Name = name;
		Description = description;
	}

	/// <summary>
	/// Gets the object as the help names it; a name that starts with <c>_NEW</c> is a TRNG addition.
	/// </summary>
	public string Name { get; init; }

	/// <summary>Gets the help text.</summary>
	public string Description { get; init; }
}
