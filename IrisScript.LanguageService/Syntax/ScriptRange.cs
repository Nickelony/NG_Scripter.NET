namespace IrisScript.LanguageService;

/// <summary>
/// A half-open span of a document, from <see cref="Start"/> up to but not including <see cref="End"/>.
/// </summary>
/// <remarks>
/// A range may cover several lines, as a command that a <c>&gt;</c> continues does.
/// </remarks>
public readonly record struct ScriptRange(ScriptPosition Start, ScriptPosition End)
{
	/// <summary>Creates the range of <paramref name="length"/> characters from a character of one line.</summary>
	public static ScriptRange OnLine(int line, int character, int length) => new(new(line, character), new(line, character + length));
}
