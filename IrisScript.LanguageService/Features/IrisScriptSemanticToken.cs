namespace IrisScript.LanguageService;

/// <summary>A token an editor colors by its meaning, on one line, shaped as a decoded semantic token of LSP.</summary>
public readonly record struct IrisScriptSemanticToken(
	int Line,
	int Character,
	int Length,
	IrisScriptTokenType Type,
	IrisScriptTokenModifiers Modifiers
)
{
	/// <summary>Gets the range the token covers.</summary>
	public ScriptRange Range => ScriptRange.OnLine(Line, Character, Length);
}
