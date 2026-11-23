namespace IrisScript.LanguageService;

/// <summary>A row of a Script Catalog category.</summary>
public sealed class ReferenceCatalogRow
{
	public ReferenceCatalogRow(IReadOnlyList<string> values, string? description)
	{
		Values = values;
		Description = description;
	}

	/// <summary>
	/// Gets the values in the order of the category's columns, an empty text for a value the row lacks.
	/// </summary>
	public IReadOnlyList<string> Values { get; init; }

	/// <summary>Gets the help text of the row, or <see langword="null"/> when it has none.</summary>
	public string? Description { get; init; }
}
