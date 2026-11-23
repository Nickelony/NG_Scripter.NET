namespace IrisScript.LanguageService;

/// <summary>
/// Adds to the meaning of a semantic token, as the bits of <see
/// cref="IrisScriptSemanticTokenLegend.TokenModifiers"/>.
/// </summary>
[Flags]
public enum IrisScriptTokenModifiers
{
	/// <summary>No modifier.</summary>
	None = 0,

	/// <summary>The name a <c>#DEFINE</c> defines, where it defines it.</summary>
	Declaration = 1 << 0,

	/// <summary>
	/// A command or directive that the dialect of the service does not take, such as an NG command for TR4.
	/// </summary>
	NotInDialect = 1 << 1,
}
