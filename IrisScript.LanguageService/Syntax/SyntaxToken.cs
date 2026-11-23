namespace IrisScript.LanguageService;

/// <summary>A token of a document: its kind and the characters it covers on one line.</summary>
public readonly record struct SyntaxToken(SyntaxTokenKind Kind, int Line, int Character, int Length)
{
	/// <summary>Gets the range the token covers.</summary>
	public ScriptRange Range => ScriptRange.OnLine(Line, Character, Length);
}
