namespace IrisScript.Kernel.Syntax;

/// <summary>
/// The rules that tell what a line of a language file is: a comment, the end mark of <c>[ExtraNG]</c>, a header, an
/// <c>[ExtraNG]</c> entry, and where a tag ends.
/// </summary>
/// <remarks>
/// The language parser reads a line this way to build the language data and to report what the game would read wrong, and
/// the language service reads it this way to build its syntax tree, so the two never disagree on where a string, an index or a
/// tag starts. A header is read by <see cref="ScriptSectionHeaders.FindLanguage"/>.
/// </remarks>
internal static class LanguageFileLines
{
	/// <summary>The line that ends <c>[ExtraNG]</c>, after which VB6 reads nothing, matched without regard to case.</summary>
	internal const string EndMark = "THE LAST STRING ENTRY";

	/// <summary>
	/// Tells whether a line of a classic string table is no string: it is empty or its first character is <c>;</c>.
	/// </summary>
	/// <remarks>
	/// VB6's validity gate tests the first character of the line (<c>Module1.bas:2012</c>), so an indented <c>;</c> is the
	/// start of a string.
	/// </remarks>
	internal static bool IsSkippedClassicLine(string line) => line.Length == 0 || line[0] == ';';

	/// <summary>Tells whether a line is the mark that ends <c>[ExtraNG]</c>, with the spaces around it trimmed by the caller.</summary>
	internal static bool IsEndMark(ReadOnlySpan<char> trimmedLine) => trimmedLine.Equals(EndMark, StringComparison.OrdinalIgnoreCase);

	/// <summary>
	/// Reads a line of <c>[ExtraNG]</c> as VB6 does: it trims spaces alone, so a tab is part of the line, and it reads a
	/// string as its index, before the first <c>:</c>, and its text.
	/// </summary>
	/// <remarks>
	/// VB6 reads these lines raw, trims spaces before the <c>;</c> test and reads nothing past the end mark
	/// (<c>Module1.bas:2082-2092</c>), and it fails on a header here as a line without <c>:</c> (<c>Module1.bas:2095-2103</c>).
	/// </remarks>
	internal static ExtraNgLine ReadExtraNg(string line)
	{
		int start = 0;
		int end = line.Length;

		while (start < end && line[start] == ' ')
			start++;

		while (end > start && line[end - 1] == ' ')
			end--;

		if (start == end || line[start] == ';')
			return new ExtraNgLine(ExtraNgLineKind.Skipped, start, end);

		ReadOnlySpan<char> trimmed = line.AsSpan(start, end - start);

		if (IsEndMark(trimmed))
			return new ExtraNgLine(ExtraNgLineKind.EndMark, start, end);

		ScriptSectionType header = ScriptSectionHeaders.FindLanguage(trimmed.ToString());

		if (header != ScriptSectionType.None)
			return new ExtraNgLine(ExtraNgLineKind.Header, start, end) { Header = header };

		int colon = line.IndexOf(':', start, end - start);

		if (colon < 0)
			return new ExtraNgLine(ExtraNgLineKind.Malformed, start, end);

		int indexEnd = colon;

		while (indexEnd > start && line[indexEnd - 1] == ' ')
			indexEnd--;

		int textStart = colon + 1;

		while (textStart < end && line[textStart] == ' ')
			textStart++;

		return new ExtraNgLine(ExtraNgLineKind.Entry, start, end)
		{
			IndexEnd = indexEnd,
			Colon = colon,
			TextStart = textStart,
		};
	}

	/// <summary>
	/// Finds where a leading tag of a classic string ends: the index after its colon, or -1 for a string without a tag.
	/// </summary>
	/// <remarks>
	/// VB6 removes any leading word that ends in a colon (<c>Module1.bas:2244-2263</c>), a colon at position 0 being the empty
	/// tag, so the word holds no space.
	/// </remarks>
	internal static int FindTagEnd(string text)
	{
		int colon = text.IndexOf(':');
		return colon >= 0 && text.AsSpan(0, colon).IndexOf(' ') < 0 ? colon + 1 : -1;
	}

	/// <summary>What a line of <c>[ExtraNG]</c> is.</summary>
	internal enum ExtraNgLineKind
	{
		/// <summary>The line is empty or a comment, which VB6 skips.</summary>
		Skipped,

		/// <summary>The line is <see cref="EndMark"/>, after which VB6 reads no line.</summary>
		EndMark,

		/// <summary>The line is a section header, which VB6 fails on inside <c>[ExtraNG]</c>.</summary>
		Header,

		/// <summary>The line holds an index, a colon and a text.</summary>
		Entry,

		/// <summary>The line holds no colon, so it is no entry, and VB6 fails on it.</summary>
		Malformed,
	}

	/// <summary>A line of <c>[ExtraNG]</c>, as positions in the line, with the spaces around it trimmed.</summary>
	/// <param name="Kind">What the line is.</param>
	/// <param name="Start">The index of its first character that is no space.</param>
	/// <param name="End">The index after its last character that is no space.</param>
	internal readonly record struct ExtraNgLine(ExtraNgLineKind Kind, int Start, int End)
	{
		/// <summary>Gets the section that a <see cref="ExtraNgLineKind.Header"/> line opens.</summary>
		internal ScriptSectionType Header { get; init; }

		/// <summary>Gets the index of the first colon of an <see cref="ExtraNgLineKind.Entry"/>.</summary>
		internal int Colon { get; init; }

		/// <summary>Gets the index after the last character of the index of an <see cref="ExtraNgLineKind.Entry"/>, before its spaces.</summary>
		internal int IndexEnd { get; init; }

		/// <summary>Gets the index of the first character of the text of an <see cref="ExtraNgLineKind.Entry"/>, after its spaces.</summary>
		internal int TextStart { get; init; }
	}
}
