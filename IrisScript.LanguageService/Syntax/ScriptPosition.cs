namespace IrisScript.LanguageService;

/// <summary>A place in a document: a 0-based line and a 0-based UTF-16 character within it.</summary>
/// <remarks>
/// A line ends at a CRLF, an LF or a CR, as the compiler splits a file, and the character counts the UTF-16 units of
/// the line as the document holds it, as LSP and CodeKit count them.
/// </remarks>
public readonly record struct ScriptPosition(int Line, int Character) : IComparable<ScriptPosition>
{
	/// <inheritdoc/>
	public int CompareTo(ScriptPosition other) => Line != other.Line ? Line.CompareTo(other.Line) : Character.CompareTo(other.Character);

	/// <summary>Tells whether a position comes before another.</summary>
	public static bool operator <(ScriptPosition left, ScriptPosition right) => left.CompareTo(right) < 0;

	/// <summary>Tells whether a position comes after another.</summary>
	public static bool operator >(ScriptPosition left, ScriptPosition right) => left.CompareTo(right) > 0;

	/// <summary>Tells whether a position comes before another or is the same.</summary>
	public static bool operator <=(ScriptPosition left, ScriptPosition right) => left.CompareTo(right) <= 0;

	/// <summary>Tells whether a position comes after another or is the same.</summary>
	public static bool operator >=(ScriptPosition left, ScriptPosition right) => left.CompareTo(right) >= 0;
}
