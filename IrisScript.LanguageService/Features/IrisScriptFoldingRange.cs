namespace IrisScript.LanguageService;

/// <summary>A run of lines an editor can fold, shaped as the folding range of LSP and CodeKit.</summary>
public sealed record IrisScriptFoldingRange
{
	public IrisScriptFoldingRange(int startLine, int endLine, IrisScriptFoldingKind kind)
	{
		StartLine = startLine;
		EndLine = endLine;
		Kind = kind;
	}

	/// <summary>Gets the 0-based first line, which stays visible when the range folds.</summary>
	public int StartLine { get; init; }

	/// <summary>Gets the 0-based last line, which lies after <see cref="StartLine"/>.</summary>
	public int EndLine { get; init; }

	/// <summary>Gets what the range folds.</summary>
	public IrisScriptFoldingKind Kind { get; init; }
}
