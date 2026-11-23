namespace IrisScript.LanguageService;

/// <summary>Tells how a Script Catalog shows a column, which decides where its values go.</summary>
public enum ReferenceCatalogColumnKind
{
	/// <summary>The value a row is known by, which a grid never hides.</summary>
	Identity,

	/// <summary>A number, such as a decimal or a hexadecimal value.</summary>
	Number,

	/// <summary>A short text, which fits a grid cell.</summary>
	ShortText,

	/// <summary>A long text, which a grid leaves out and a description pane shows.</summary>
	LongText,
}
