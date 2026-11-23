namespace IrisScript.LanguageService;

/// <summary>A category of the Script Catalog: its columns, as <c>catalogs.json</c> declares them, and its rows.</summary>
public sealed class ReferenceCatalog
{
	public ReferenceCatalog(
		string id,
		string title,
		IReadOnlyList<ReferenceCatalogColumn> columns,
		string copyColumnId,
		bool hasDescriptions,
		IReadOnlyList<ReferenceCatalogRow> rows
	)
	{
		Id = id;
		Title = title;
		Columns = columns;
		CopyColumnId = copyColumnId;
		HasDescriptions = hasDescriptions;
		Rows = rows;
	}

	/// <summary>Gets the stable identity of the category, such as <c>mnemonicConstants</c>.</summary>
	public string Id { get; init; }

	/// <summary>Gets the title in English, as the WinForms studio wrote it.</summary>
	public string Title { get; init; }

	/// <summary>Gets the columns in display order.</summary>
	public IReadOnlyList<ReferenceCatalogColumn> Columns { get; init; }

	/// <summary>Gets the column whose value a copy of a selected row takes.</summary>
	public string CopyColumnId { get; init; }

	/// <summary>Gets a value indicating whether the rows carry help texts.</summary>
	public bool HasDescriptions { get; init; }

	/// <summary>Gets the rows in display order.</summary>
	public IReadOnlyList<ReferenceCatalogRow> Rows { get; init; }
}
