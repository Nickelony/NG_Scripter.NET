namespace IrisScript.LanguageService;

/// <summary>A column of a Script Catalog category.</summary>
public sealed record ReferenceCatalogColumn
{
	public ReferenceCatalogColumn(string id, string header, ReferenceCatalogColumnKind kind, int priority)
	{
		Id = id;
		Header = header;
		Kind = kind;
		Priority = priority;
	}

	/// <summary>
	/// Gets the stable identity of the column, such as <c>decimal</c>, which a host can localize the header by.
	/// </summary>
	public string Id { get; init; }

	/// <summary>Gets the header in English, as the WinForms studio wrote it.</summary>
	public string Header { get; init; }

	/// <summary>Gets how a catalog shows the column.</summary>
	public ReferenceCatalogColumnKind Kind { get; init; }

	/// <summary>
	/// Gets the order in which a narrow grid hides columns, a higher number first; the identity column
	/// holds <c>0</c>.
	/// </summary>
	public int Priority { get; init; }
}
