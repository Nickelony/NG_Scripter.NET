namespace IrisScript.Kernel.Syntax;

/// <summary>
/// The name that an <c>#INCLUDE</c> line gives, as positions in the line: the text between the first two double quotes, or
/// the word after the directive.
/// </summary>
/// <remarks>
/// VB6 includes the first quoted name and ignores what stands before it (<c>Module1.bas:5016-5018</c>); the compiler fails
/// on text after the closing quote (PD-37), and the language service, which never fails, reads the same name and marks that
/// text.
/// </remarks>
internal readonly record struct IncludeName
{
	/// <summary>Gets how the line writes the name.</summary>
	internal required IncludeNameForm Form { get; init; }

	/// <summary>
	/// Gets the index of the opening double quote, or -1 for a line that writes the name without quotes.
	/// </summary>
	internal required int QuoteStart { get; init; }

	/// <summary>Gets the index of the first character of the name.</summary>
	internal required int Start { get; init; }

	/// <summary>
	/// Gets the index after the last character of the name: before the closing quote, at the end of the line when no quote
	/// closes, and after the first word of a name without quotes.
	/// </summary>
	internal required int End { get; init; }

	/// <summary>Gets the index after the closing quote, or after the first word of a name without quotes.</summary>
	internal required int TrailingStart { get; init; }

	/// <summary>Gets the file name as the compiler opens it: the text of the name, with runs of blanks collapsed to one space.</summary>
	/// <param name="line">The text that <see cref="Read"/> read the name from.</param>
	/// <remarks>
	/// The compiler reads the name from its normalized line, which collapses a run of spaces and turns a tab into a space, so
	/// <c>#INCLUDE "Levels  A.txt"</c> opens <c>Levels A.txt</c>. A reader that holds the text as written asks here, so it opens the
	/// same file. The blanks at the edges of a quoted name stay, as they do in the normalized line.
	/// </remarks>
	internal string TextIn(string line) => ScriptLineText.CollapseBlanks(line.AsSpan(Start, End - Start));

	/// <summary>Reads the name of an <c>#INCLUDE</c> line, whose directive word ends at <paramref name="wordEnd"/>.</summary>
	/// <param name="line">The text that holds the line, without its comment.</param>
	/// <param name="wordEnd">The index after the directive word.</param>
	/// <param name="end">The index after the last character of the line.</param>
	internal static IncludeName Read(string line, int wordEnd, int end)
	{
		int open = line.IndexOf('"', wordEnd, end - wordEnd);

		if (open >= 0)
		{
			int close = line.IndexOf('"', open + 1, end - open - 1);

			return close < 0
				? new IncludeName
				{
					Form = IncludeNameForm.Unclosed,
					QuoteStart = open,
					Start = open + 1,
					End = end,
					TrailingStart = end,
				}
				: new IncludeName
				{
					Form = IncludeNameForm.Quoted,
					QuoteStart = open,
					Start = open + 1,
					End = close,
					TrailingStart = close + 1,
				};
		}

		int start = wordEnd;

		while (start < end && line[start] is ' ' or '\t')
			start++;

		int wordStop = start;

		while (wordStop < end && line[wordStop] is not (' ' or '\t'))
			wordStop++;

		return new IncludeName
		{
			Form = IncludeNameForm.Bare,
			QuoteStart = -1,
			Start = start,
			End = wordStop,
			TrailingStart = wordStop,
		};
	}
}
