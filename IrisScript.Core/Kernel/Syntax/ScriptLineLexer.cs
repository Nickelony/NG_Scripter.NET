namespace IrisScript.Kernel.Syntax;

/// <summary>
/// Splits a command line into its name, its <c>=</c> and its arguments, as positions in the text that was read, and as the
/// strings that the compiler works with.
/// </summary>
/// <remarks>
/// This is the one reading of a command line. The compiler asks for strings, from a line that it has normalized, and the
/// language service asks for positions in the text an editor holds, so a name, a space before the <c>=</c>, a comma and the
/// edges of an argument read one way in both. The whitespace that trims an edge is <see cref="char.IsWhiteSpace(char)"/>, as
/// the compiler's <see cref="string.Trim()"/> reads it.
/// </remarks>
internal static class ScriptLineLexer
{
	/// <summary>
	/// Reads the command a line holds: the end of its name, which a space before the <c>=</c> does not extend, and its
	/// <c>=</c>.
	/// </summary>
	/// <param name="text">The text that holds the line.</param>
	/// <param name="start">The index of the first character of the line.</param>
	/// <param name="end">The index after the last character of the line.</param>
	/// <returns>The parts of the line, whose <see cref="CommandParts.EqualsIndex"/> is -1 for a line without <c>=</c>.</returns>
	/// <remarks>
	/// The name is the text from <paramref name="start"/> up to the whitespace before the first <c>=</c>, and it is empty for a
	/// line that starts with the <c>=</c>.
	/// </remarks>
	internal static CommandParts ReadCommand(string text, int start, int end)
	{
		int equalsIndex = text.IndexOf('=', start, end - start);

		// "InputTimeOut =" reads as "InputTimeOut=", so a caller matches one spelling without regard to case.
		return equalsIndex < 0 ? new CommandParts(start, start, -1) : new CommandParts(start, TrimEnd(text, start, equalsIndex), equalsIndex);
	}

	/// <summary>
	/// Splits the text after a <c>=</c> at every comma, each piece trimmed, and gives no argument for a text that holds
	/// nothing but whitespace.
	/// </summary>
	/// <param name="text">The text that holds the line.</param>
	/// <param name="start">The index after the <c>=</c>.</param>
	/// <param name="end">The index after the last character of the line.</param>
	/// <returns>The arguments in order, each with the comma that ends it.</returns>
	/// <remarks>
	/// VB6 splits at every comma and gives a double quote no meaning (<c>Module1.bas:4729-4761</c>), so a name can hold
	/// a quote or an inch mark, and a trailing comma leaves an empty last argument (<c>Module1.bas:4754-4755</c>), which the
	/// argument count catches.
	/// </remarks>
	internal static List<ArgumentSpan> SplitArguments(string text, int start, int end)
	{
		var arguments = new List<ArgumentSpan>();

		if (SkipWhiteSpace(text, start, end) >= end)
			return arguments;

		int segment = start;

		while (true)
		{
			int comma = text.IndexOf(',', segment, end - segment);
			int segmentEnd = comma >= 0 ? comma : end;
			int first = SkipWhiteSpace(text, segment, segmentEnd);

			arguments.Add(new ArgumentSpan(first, TrimEnd(text, first, segmentEnd), comma));

			if (comma < 0)
				return arguments;

			segment = comma + 1;
		}
	}

	/// <summary>
	/// Gives the text after a line's first <c>=</c> as one range, with the whitespace at its edges trimmed as an argument's
	/// is (PD-63).
	/// </summary>
	/// <remarks>
	/// VB6 reads <c>Name=</c> and <c>Legend=</c> this way, so a comma is part of their text.
	/// </remarks>
	internal static (int Start, int End) ReadRawText(string text, int start, int end)
	{
		int first = SkipWhiteSpace(text, start, end);
		return (first, TrimEnd(text, first, end));
	}

	/// <summary>
	/// Splits a normalized line into its command name, with its <c>=</c>, and trimmed arguments, or an empty command
	/// when it lacks <c>=</c>.
	/// </summary>
	internal static (string Command, List<string> Arguments) ParseCommandLine(string line)
	{
		CommandParts parts = ReadCommand(line, 0, line.Length);

		if (parts.EqualsIndex < 0)
			return (string.Empty, []);

		List<string> arguments = [.. SplitArguments(line, parts.EqualsIndex + 1, line.Length).Select(argument => line[argument.Start..argument.End])];

		return (line[..parts.NameEnd] + "=", arguments);
	}

	/// <summary>
	/// Returns the text after a line's first <c>=</c>, with the whitespace at its edges trimmed as an argument's
	/// is (PD-63).
	/// </summary>
	/// <remarks>
	/// A line without <c>=</c> gives an empty string.
	/// </remarks>
	internal static string GetRawRemainder(string line)
	{
		int equalsIndex = line.IndexOf('=');

		if (equalsIndex < 0)
			return string.Empty;

		(int start, int end) = ReadRawText(line, equalsIndex + 1, line.Length);
		return line[start..end];
	}

	/// <summary>Finds the first character at or after <paramref name="start"/> that is no whitespace, or <paramref name="end"/>.</summary>
	internal static int SkipWhiteSpace(string text, int start, int end)
	{
		while (start < end && char.IsWhiteSpace(text[start]))
			start++;

		return start;
	}

	/// <summary>Finds the index after the last character before <paramref name="end"/> that is no whitespace, or <paramref name="start"/>.</summary>
	internal static int TrimEnd(string text, int start, int end)
	{
		while (end > start && char.IsWhiteSpace(text[end - 1]))
			end--;

		return end;
	}

	/// <summary>The command of a line, as positions in the text that holds it.</summary>
	/// <param name="NameStart">The index of the first character of the name.</param>
	/// <param name="NameEnd">The index after the last character of the name, before the whitespace that precedes the <c>=</c>.</param>
	/// <param name="EqualsIndex">The index of the first <c>=</c>, or -1 when the line has none.</param>
	internal readonly record struct CommandParts(int NameStart, int NameEnd, int EqualsIndex);

	/// <summary>An argument of a command line, as positions in the text that holds it.</summary>
	/// <param name="Start">The index of its first character, which is no whitespace unless the argument is empty.</param>
	/// <param name="End">The index after its last character.</param>
	/// <param name="Comma">The index of the comma that ends it, or -1 for the last argument.</param>
	internal readonly record struct ArgumentSpan(int Start, int End, int Comma);
}
