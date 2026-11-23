namespace IrisScript.LanguageService;

/// <summary>A section of a script or of a language file, with its help text.</summary>
public sealed record ReferenceSection
{
	public ReferenceSection(string name, bool isLanguageSection, string? description)
	{
		Name = name;
		IsLanguageSection = isLanguageSection;
		Description = description;
	}

	/// <summary>Gets the name inside the brackets of the header, such as <c>Level</c>.</summary>
	public string Name { get; init; }

	/// <summary>
	/// Gets a value indicating whether the section belongs to a language file rather than to a script.
	/// </summary>
	public bool IsLanguageSection { get; init; }

	/// <summary>Gets the help text, or <see langword="null"/> when the help has none.</summary>
	public string? Description { get; init; }
}
