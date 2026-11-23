namespace IrisScript.LanguageService;

/// <summary>
/// Gives the names of the semantic token types and modifiers as LSP announces them, in the order of their enums.
/// </summary>
/// <remarks>
/// A type's index is its <see cref="IrisScriptTokenType"/> value, and a modifier's bit is its place in the list.
/// </remarks>
public static class IrisScriptSemanticTokenLegend
{
	/// <summary>
	/// Gets the names of the token types, the index of each being its <see cref="IrisScriptTokenType"/> value.
	/// </summary>
	public static IReadOnlyList<string> TokenTypes { get; } =
	[
		"section",
		"unknownSection",
		"directive",
		"classicCommand",
		"ngCommand",
		"unknownCommand",
		"constant",
		"pluginConstant",
		"slot",
		"staticObject",
		"define",
		"unknownName",
		"number",
		"string",
	];

	/// <summary>Gets the names of the token modifiers, the index of each being the bit of its flag.</summary>
	public static IReadOnlyList<string> TokenModifiers { get; } = ["declaration", "notInDialect"];
}
