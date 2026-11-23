using IrisScript.Kernel.Syntax;

namespace IrisScript.LanguageService.Syntax;

/// <summary>Reads the syntax of a language file, a line at a time, without stopping at an error.</summary>
/// <remarks>
/// A line that starts with <c>;</c> is a comment, any other line under a header is a string, and an <c>[ExtraNG]</c>
/// line reads <c>INDEX:TEXT</c> up to the end mark, after which the compiler reads nothing. A line of spaces or tabs
/// under a classic header is an empty string, which counts toward the index of every later string; a truly empty line is
/// no string. The compiler trims spaces alone in <c>[ExtraNG]</c>, so a tab there is content.
/// </remarks>
internal static class LanguageDocumentParser
{
	internal static DocumentSyntax Parse(IReadOnlyList<string> lines)
	{
		var tokens = new ChunkedList<SyntaxToken>();
		var syntaxLines = new ChunkedList<SyntaxLine>();
		var sections = new List<(ScriptSectionKind Kind, string Name, ScriptRange Header, ScriptPosition End)>();

		bool ended = false;

		for (int index = 0; index < lines.Count; index++)
		{
			string text = lines[index];
			int start = ScriptLineText.SkipBlanks(text, 0, text.Length);
			int end = ScriptLineText.TrimBlanksEnd(text, start, text.Length);
			bool inExtraNg = sections.Count > 0 && sections[^1].Kind == ScriptSectionKind.ExtraNg;

			if (text.Length == 0)
				continue;

			if (start >= end)
			{
				AddBlankLine(text, index, inExtraNg: inExtraNg, ended, sections, syntaxLines);
				continue;
			}

			var range = ScriptRange.OnLine(index, start, end - start);

			if (ended)
			{
				tokens.Add(new SyntaxToken(SyntaxTokenKind.Comment, index, start, end - start));
				continue;
			}

			if (inExtraNg)
			{
				ended = ReadExtraNgLine(text, index, start, end, tokens, syntaxLines, sections);
				continue;
			}

			if (LanguageFileLines.IsSkippedClassicLine(text))
			{
				tokens.Add(new SyntaxToken(SyntaxTokenKind.Comment, index, start, end - start));
				continue;
			}

			if (HeaderKind(text[start..end]) is { } kind)
			{
				tokens.Add(new SyntaxToken(SyntaxTokenKind.SectionHeader, index, start, end - start));
				sections.Add((kind, text[(start + 1)..(end - 1)], range, range.End));
				syntaxLines.Add(new SyntaxLine(SyntaxLineKind.SectionHeader, range, text[start..end], range, [], sections.Count - 1));

				continue;
			}

			syntaxLines.Add(new SyntaxLine(SyntaxLineKind.Text, range, string.Empty, default, ReadString(text, index, start, end, tokens), sections.Count - 1));

			if (sections.Count > 0)
				sections[^1] = sections[^1] with { End = range.End };
		}

		return new DocumentSyntax(
			tokens,
			syntaxLines,
			[
				.. sections.Select(section => new SyntaxSection(
					section.Kind,
					section.Name,
					section.Header,
					new ScriptRange(section.Header.Start, section.End)
				)),
			]
		);
	}

	/// <summary>
	/// Reads a line of spaces or tabs: an empty string under a classic header, a <c>Text</c> line without arguments for a tab
	/// in <c>[ExtraNG]</c>, and nothing elsewhere.
	/// </summary>
	private static void AddBlankLine(
		string text,
		int index,
		bool inExtraNg,
		bool ended,
		List<(ScriptSectionKind Kind, string Name, ScriptRange Header, ScriptPosition End)> sections,
		ChunkedList<SyntaxLine> syntaxLines
	)
	{
		// Above the first header the compiler drops the line without a word, and after the end mark it reads nothing.
		if (ended || sections.Count == 0)
			return;

		var range = ScriptRange.OnLine(index, 0, text.Length);

		if (inExtraNg)
		{
			if (LanguageFileLines.ReadExtraNg(text).Kind != LanguageFileLines.ExtraNgLineKind.Skipped)
				syntaxLines.Add(new SyntaxLine(SyntaxLineKind.Text, range, string.Empty, default, [], sections.Count - 1));

			return;
		}

		syntaxLines.Add(
			new SyntaxLine(
				SyntaxLineKind.Text,
				range,
				string.Empty,
				default,
				[new SyntaxArgument(string.Empty, ScriptRange.OnLine(index, text.Length, 0))],
				sections.Count - 1
			)
		);

		sections[^1] = sections[^1] with { End = range.End };
	}

	private static SyntaxArgument[] ReadString(string text, int line, int start, int end, ChunkedList<SyntaxToken> tokens)
	{
		tokens.Add(new SyntaxToken(SyntaxTokenKind.Text, line, start, end - start));
		return [new SyntaxArgument(text[start..end], ScriptRange.OnLine(line, start, end - start))];
	}

	/// <summary>
	/// Reads a line under <c>[ExtraNG]</c> as the compiler does, which trims spaces alone, and tells whether the line is the end
	/// mark.
	/// </summary>
	private static bool ReadExtraNgLine(
		string text,
		int line,
		int blankStart,
		int blankEnd,
		ChunkedList<SyntaxToken> tokens,
		ChunkedList<SyntaxLine> syntaxLines,
		List<(ScriptSectionKind Kind, string Name, ScriptRange Header, ScriptPosition End)> sections
	)
	{
		LanguageFileLines.ExtraNgLine read = LanguageFileLines.ReadExtraNg(text);
		int length = read.End - read.Start;
		var range = ScriptRange.OnLine(line, read.Start, length);

		switch (read.Kind)
		{
			case LanguageFileLines.ExtraNgLineKind.Skipped:
				tokens.Add(new SyntaxToken(SyntaxTokenKind.Comment, line, blankStart, blankEnd - blankStart));
				return false;

			case LanguageFileLines.ExtraNgLineKind.EndMark:
				tokens.Add(new SyntaxToken(SyntaxTokenKind.Directive, line, read.Start, length));
				syntaxLines.Add(new SyntaxLine(SyntaxLineKind.Text, range, text[read.Start..read.End], range, [], sections.Count - 1));

				return true;

			case LanguageFileLines.ExtraNgLineKind.Header:
				tokens.Add(new SyntaxToken(SyntaxTokenKind.SectionHeader, line, read.Start, length));
				sections.Add((ScriptSectionKinds.From(read.Header), text[(read.Start + 1)..(read.End - 1)], range, range.End));
				syntaxLines.Add(new SyntaxLine(SyntaxLineKind.SectionHeader, range, text[read.Start..read.End], range, [], sections.Count - 1));

				return false;
		}

		SyntaxArgument[] arguments = [];

		if (read.Kind == LanguageFileLines.ExtraNgLineKind.Entry)
		{
			if (read.IndexEnd > read.Start)
				tokens.Add(new SyntaxToken(SyntaxTokenKind.Number, line, read.Start, read.IndexEnd - read.Start));

			if (read.TextStart < read.End)
				tokens.Add(new SyntaxToken(SyntaxTokenKind.Text, line, read.TextStart, read.End - read.TextStart));

			arguments =
			[
				new SyntaxArgument(text[read.Start..read.IndexEnd], ScriptRange.OnLine(line, read.Start, read.IndexEnd - read.Start)),
				new SyntaxArgument(text[read.TextStart..read.End], ScriptRange.OnLine(line, read.TextStart, read.End - read.TextStart)),
			];
		}
		else
		{
			// The line is no entry, so the editor marks it whole, tabs apart, as it marks any line it cannot read.
			range = ScriptRange.OnLine(line, blankStart, blankEnd - blankStart);
			tokens.Add(new SyntaxToken(SyntaxTokenKind.Unknown, line, blankStart, blankEnd - blankStart));
		}

		syntaxLines.Add(new SyntaxLine(SyntaxLineKind.Text, range, string.Empty, default, arguments, sections.Count - 1));
		sections[^1] = sections[^1] with { End = range.End };

		return false;
	}

	private static ScriptSectionKind? HeaderKind(string text) =>
		ScriptSectionHeaders.FindLanguage(text) is var type and not ScriptSectionType.None ? ScriptSectionKinds.From(type) : null;
}
