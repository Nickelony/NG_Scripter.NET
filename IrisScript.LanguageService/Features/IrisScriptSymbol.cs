namespace IrisScript.LanguageService;

/// <summary>An outline entry of a document, shaped as the document symbol of LSP and CodeKit.</summary>
public sealed class IrisScriptSymbol
{
	public IrisScriptSymbol(
		string name,
		string? detail,
		IrisScriptSymbolKind kind,
		ScriptRange range,
		ScriptRange selectionRange,
		IReadOnlyList<IrisScriptSymbol> children
	)
	{
		Name = name;
		Detail = detail;
		Kind = kind;
		Range = range;
		SelectionRange = selectionRange;
		Children = children;
	}

	/// <summary>Gets the text the outline shows, which is never blank.</summary>
	public string Name { get; init; }

	/// <summary>
	/// Gets a second text, such as the header of a level or the value of a define, or
	/// <see langword="null"/>.
	/// </summary>
	public string? Detail { get; init; }

	/// <summary>Gets what the entry stands for.</summary>
	public IrisScriptSymbolKind Kind { get; init; }

	/// <summary>Gets the whole entry: a section from its header to its last line, or one line.</summary>
	public ScriptRange Range { get; init; }

	/// <summary>
	/// Gets the part an editor selects when the entry is chosen, which lies in <see cref="Range"/>.
	/// </summary>
	public ScriptRange SelectionRange { get; init; }

	/// <summary>Gets the includes and defines of a section, in document order, or none.</summary>
	public IReadOnlyList<IrisScriptSymbol> Children { get; init; }
}
