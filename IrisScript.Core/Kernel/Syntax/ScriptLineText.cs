using System.Diagnostics.CodeAnalysis;
using IrisScript.Kernel.Text;

namespace IrisScript.Kernel.Syntax;

/// <summary>
/// Reads a script line as VB6 reads it before it looks at the line's words: its normalized text and its directive word.
/// </summary>
/// <remarks>
/// The define scan, the plugin registry and the language lookup read lines this way too, so the type sits
/// below the formats.
/// </remarks>
internal static class ScriptLineText
{
	private static readonly char[] s_blanks = [' ', '\t'];

	/// <summary>
	/// Cuts a line before its comment, as <see cref="Normalize"/> does, and keeps the rest as written.
	/// </summary>
	/// <remarks>
	/// A <c>;</c> starts a comment anywhere and <c>//</c> only in a line without <c>;</c>.
	/// </remarks>
	internal static string WithoutComment(string line) => line[..CommentStart(line)];

	/// <summary>
	/// Normalizes a line as <c>NormalizzaLinea</c> does (<c>MioModulo.bas:5745</c>), trimming it and collapsing runs
	/// of spaces.
	/// </summary>
	/// <remarks>
	/// It drops the comment as <see cref="WithoutComment"/> cuts it, and a CRLF or a tab counts as a space.
	/// </remarks>
	internal static string Normalize(string line) => Collapse(line.AsSpan(0, CommentStart(line)), trim: true);

	/// <summary>
	/// Collapses runs of spaces in a piece of a line to one space and turns each tab into a space, as <see cref="Normalize"/>
	/// does for the whole line, and leaves the edges of the piece alone.
	/// </summary>
	/// <remarks>
	/// The language service reads a piece of the text an editor holds, so it asks for the piece as the compiler reads it from its
	/// normalized line, such as the name of an <c>#INCLUDE</c>.
	/// </remarks>
	internal static string CollapseBlanks(ReadOnlySpan<char> text) => Collapse(text, trim: false);

	private static string Collapse(ReadOnlySpan<char> text, bool trim)
	{
		Span<char> buffer = text.Length <= 256 ? stackalloc char[text.Length] : new char[text.Length];
		int length = 0;

		for (int i = 0; i < text.Length; i++)
		{
			char character = text[i];

			if (character == '\t')
			{
				character = ' ';
			}
			else if (character == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
			{
				character = ' ';
				i++;
			}

			if (character != ' ' || length == 0 || buffer[length - 1] != ' ')
				buffer[length++] = character;
		}

		ReadOnlySpan<char> collapsed = buffer[..length];
		return (trim ? collapsed.Trim() : collapsed).ToString();
	}

	/// <summary>
	/// Finds the <c>&gt;</c> that continues a line onto the next one, or -1 when the line has none before a <c>;</c> comment.
	/// </summary>
	/// <remarks>
	/// Only a <c>;</c> comment stops a continuation (<c>Module1.bas:5158</c>), so a <c>&gt;</c> after a <c>//</c> still continues the
	/// line for the compiler, which fails it, and the language service reads that <c>&gt;</c> as part of the comment.
	/// </remarks>
	internal static int FindContinuationMarker(string piece)
	{
		int markerIndex = piece.IndexOf('>');
		int commentIndex = piece.IndexOf(';');

		return markerIndex >= 0 && (commentIndex < 0 || markerIndex < commentIndex) ? markerIndex : -1;
	}

	/// <summary>
	/// Finds where a line's comment starts, or the line's length when it has none.
	/// </summary>
	/// <remarks>
	/// A <c>;</c> starts a comment anywhere and <c>//</c> only in a line without <c>;</c>. The language service finds a
	/// comment with this rule too, so the two cannot disagree on where a line ends.
	/// </remarks>
	internal static int CommentStart(string line)
	{
		int commentIndex = line.IndexOf(';');

		if (commentIndex < 0)
			commentIndex = line.IndexOf("//", StringComparison.Ordinal);

		return commentIndex >= 0 ? commentIndex : line.Length;
	}

	/// <summary>
	/// Splits a <c>#DEFINE</c> line into its words, and reports the count error when the line lacks a name or a value.
	/// </summary>
	/// <remarks>
	/// The words always come back, <c>#DEFINE</c> first, so a caller can still name the first argument after a failure.
	/// </remarks>
	internal static bool TrySplitDefine(string line, out string[] words, [NotNullWhen(false)] out string? countError)
	{
		words = SplitWords(line);
		countError = words.Length == 3 ? null : ArgumentCountMessage.Wrong(ScriptDirectives.Define, expected: 2, actual: words.Length - 1);

		return countError is null;
	}

	/// <summary>
	/// Finds one word of a line, counted from 0 among the words that blanks separate, when it is the word given, matched without
	/// regard to case.
	/// </summary>
	/// <returns>
	/// The start and the length of the word, or <see langword="null"/> when the line has no word at that index or the word there is
	/// another.
	/// </returns>
	/// <remarks>
	/// A word that repeats part of an earlier word marks its own place, which a search for its text cannot do.
	/// </remarks>
	internal static (int Start, int Length)? FindWord(string text, int wordIndex, string word)
	{
		int position = 0;

		for (int index = 0; ; index++)
		{
			position = SkipBlanks(text, position, text.Length);

			if (position == text.Length)
				return null;

			int start = position;

			while (position < text.Length && !IsBlank(text[position]))
				position++;

			if (index != wordIndex)
				continue;

			return text.AsSpan(start, position - start).Equals(word, StringComparison.OrdinalIgnoreCase) ? (start, position - start) : null;
		}
	}

	/// <summary>Splits a line into the words that blanks separate, which gives no empty word.</summary>
	internal static string[] SplitWords(string line) => line.Split(s_blanks, StringSplitOptions.RemoveEmptyEntries);

	/// <summary>Tells whether a character is a blank: a space or a tab, which <see cref="Normalize"/> reads as one kind of space.</summary>
	/// <remarks>
	/// A blank is narrower than the white space of <see cref="ScriptLineLexer"/>, which trims the edges of a command and its arguments as
	/// <see cref="string.Trim()"/> does. The words of a <c>#DEFINE</c> line, a header and a line of a language file follow the blank.
	/// </remarks>
	internal static bool IsBlank(char character) => character is ' ' or '\t';

	/// <summary>Finds the first character at or after <paramref name="start"/> that is no blank, or <paramref name="end"/>.</summary>
	internal static int SkipBlanks(string text, int start, int end)
	{
		while (start < end && IsBlank(text[start]))
			start++;

		return start;
	}

	/// <summary>Finds the index after the last character before <paramref name="end"/> that is no blank, or <paramref name="start"/>.</summary>
	internal static int TrimBlanksEnd(string text, int start, int end)
	{
		while (end > start && IsBlank(text[end - 1]))
			end--;

		return end;
	}

	/// <summary>Trims the blanks at both edges of a line, which keeps any other white space.</summary>
	internal static string TrimBlanks(string line) => line.Trim(s_blanks);

	/// <summary>Trims the blanks at the start of a line, which keeps any other white space.</summary>
	internal static string TrimBlanksStart(string line) => line.TrimStart(s_blanks);
}
