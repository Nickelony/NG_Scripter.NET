using IrisScript.LanguageService.Catalog;

namespace IrisScript.LanguageService.Reference;

/// <summary>The facts of the embedded datasets that every dialect shares, which no project changes.</summary>
internal sealed record ReferenceData(
	IReadOnlyList<ReferenceOcb> Ocbs,
	IReadOnlyList<ReferenceSound> Sounds,
	IReadOnlyList<ReferenceSlot> Moveables,
	IReadOnlyList<ReferenceSlot> Statics,
	IReadOnlyList<CatalogInfo> Catalogs
);
