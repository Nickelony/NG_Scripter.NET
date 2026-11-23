using IrisScript.Kernel.Diagnostics;
using IrisScript.Kernel.Syntax;

namespace IrisScript.Model;

/// <summary>
/// A command line of a section, split at every comma into its command name, which ends in <c>=</c> and loses
/// the whitespace before it, and its arguments.
/// </summary>
/// <remarks>
/// <see cref="Text"/> is the normalized line the arguments come from, and <see cref="SourceText"/> is the first
/// physical line as the file holds it, up to its comment, which a diagnostic's span measures.
/// The line of <see cref="Location"/> is 1-based and its file is a full path.
/// </remarks>
internal sealed record ScriptCommandLine(string Text, string SourceText, string Command, IReadOnlyList<string> Arguments, SourceLocation Location)
{
	/// <summary>
	/// Gets the location of the command name in the source line, or of the whole line when it is not written as is.
	/// </summary>
	internal SourceLocation CommandLocation => SourceLocation.ForTerm(line: Location.Line, text: SourceText, term: Command, file: Location.File);

	/// <summary>
	/// Returns the location of an argument in the source line, or of the whole line when it is not written as is.
	/// </summary>
	/// <param name="index">The zero-based index of the argument.</param>
	/// <remarks>
	/// The source text splits at every comma as the parse does, so a repeated value marks its own argument.
	/// A line that a <c>&gt;</c> continues holds only the arguments of its first physical line.
	/// </remarks>
	internal SourceLocation ArgumentLocation(int index)
	{
		if ((uint)index < (uint)Arguments.Count && TryFindArgument(index, out int column, out int length))
			return new SourceLocation(Line: Location.Line, column, length, File: Location.File);

		return new SourceLocation(Line: Location.Line, File: Location.File);
	}

	private bool TryFindArgument(int index, out int column, out int length)
	{
		column = 0;
		length = 0;

		// The source text splits where the one lexer splits a command line, so a span here is the span the language service gives.
		ScriptLineLexer.CommandParts parts = ScriptLineLexer.ReadCommand(SourceText, 0, SourceText.Length);

		if (parts.EqualsIndex < 0)
			return false;

		List<ScriptLineLexer.ArgumentSpan> spans = ScriptLineLexer.SplitArguments(SourceText, parts.EqualsIndex + 1, SourceText.Length);

		if (index >= spans.Count)
			return false;

		ScriptLineLexer.ArgumentSpan span = spans[index];

		// The argument reads as written when the kernel's collapse of blanks turns the text as written into the normalized argument.
		if (ScriptLineText.CollapseBlanks(SourceText.AsSpan(span.Start, span.End - span.Start)) != Arguments[index])
			return false;

		column = span.Start;
		length = span.End - span.Start;

		return true;
	}
}
