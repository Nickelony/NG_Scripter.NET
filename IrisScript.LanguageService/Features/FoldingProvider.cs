using IrisScript.Kernel.Runtime;

namespace IrisScript.LanguageService.Features;

/// <summary>
/// Finds the folding ranges of a document: sections, runs of comments and includes, and continued commands.
/// </summary>
/// <remarks>
/// A range covers two lines or more, and the ranges come in the order of their first line. The TR4 dialect has no
/// <c>#INCLUDE</c>, so it folds no run of them.
/// </remarks>
internal static class FoldingProvider
{
	internal static IReadOnlyList<IrisScriptFoldingRange> GetRanges(IrisScriptDocument document, DialectProfile profile)
	{
		var ranges = new List<IrisScriptFoldingRange>();

		foreach (SyntaxSection section in document.Sections)
			Add(ranges, section.Range.Start.Line, section.Range.End.Line, IrisScriptFoldingKind.Section);

		foreach (SyntaxLine line in document.Lines)
			Add(ranges, line.Range.Start.Line, line.Range.End.Line, IrisScriptFoldingKind.Continuation);

		AddCommentRuns(document, ranges);

		if (profile.Supports(DialectFeature.Directives))
			AddIncludeRuns(document, ranges);

		return [.. ranges.OrderBy(range => range.StartLine).ThenByDescending(range => range.EndLine).ThenBy(range => range.Kind)];
	}

	/// <summary>Folds each run of lines that hold a comment alone.</summary>
	private static void AddCommentRuns(IrisScriptDocument document, List<IrisScriptFoldingRange> ranges)
	{
		var commentLines = new HashSet<int>(document.Tokens.Where(token => token.Kind == SyntaxTokenKind.Comment).Select(token => token.Line));

		foreach (SyntaxToken token in document.Tokens)
		{
			if (token.Kind != SyntaxTokenKind.Comment)
				commentLines.Remove(token.Line);
		}

		AddRuns(ranges, [.. commentLines.Order()], IrisScriptFoldingKind.Comment);
	}

	private static void AddIncludeRuns(IrisScriptDocument document, List<IrisScriptFoldingRange> ranges) =>
		AddRuns(
			ranges,
			[.. document.Includes.Where(line => line.Range.Start.Line == line.Range.End.Line).Select(line => line.Range.Start.Line)],
			IrisScriptFoldingKind.Imports
		);

	/// <summary>
	/// Folds each run of consecutive lines of a sorted list, apart from the comment and blank lines between them.
	/// </summary>
	private static void AddRuns(List<IrisScriptFoldingRange> ranges, int[] lines, IrisScriptFoldingKind kind)
	{
		int start = 0;

		for (int i = 1; i <= lines.Length; i++)
		{
			if (i < lines.Length && lines[i] == lines[i - 1] + 1)
				continue;

			if (i > start)
				Add(ranges, lines[start], lines[i - 1], kind);

			start = i;
		}
	}

	private static void Add(List<IrisScriptFoldingRange> ranges, int startLine, int endLine, IrisScriptFoldingKind kind)
	{
		if (endLine > startLine)
			ranges.Add(new IrisScriptFoldingRange(startLine, endLine, kind));
	}
}
