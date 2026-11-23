namespace IrisScript.LanguageService.Catalog;

/// <summary>A category of <c>catalogs.json</c>, and whether it needs the NG layer, which a dialect without it does not show.</summary>
internal sealed record CatalogInfo(
	string Id,
	string Title,
	bool NeedsNgLayer,
	string CopyColumnId,
	bool HasDescriptions,
	IReadOnlyList<ReferenceCatalogColumn> Columns
);
