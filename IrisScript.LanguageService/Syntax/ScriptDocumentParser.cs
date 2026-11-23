using IrisScript.Kernel.Syntax;
using IrisScript.Script;

namespace IrisScript.LanguageService.Syntax;

/// <summary>
/// Reads the syntax of a script or an include file, a logical line at a time, without stopping at an error.
/// </summary>
/// <remarks>
/// A line belongs to the last header above it; a line of an include file before its first header belongs to no
/// section, because it takes the section of the line that includes it.
/// </remarks>
internal sealed class ScriptDocumentParser
{
	/// <summary>
	/// The commands whose text after the <c>=</c> is one argument, commas included, as the compiler reads them.
	/// </summary>
	private static readonly string[] s_rawTextCommands = [ClassicCommandCatalog.NameCommand, ClassicCommandCatalog.LegendCommand];

	private readonly IReadOnlyList<string> _lines;
	private readonly ChunkedList<SyntaxToken> _tokens = new();
	private readonly ChunkedList<SyntaxLine> _syntaxLines = new();
	private readonly List<SectionStart> _sections = [];
	private readonly List<SyntaxToken> _lineTokens = [];
	private readonly List<(int Line, int Start, int End)> _segments = [];

	private ScriptDocumentParser(IReadOnlyList<string> lines) => _lines = lines;

	internal static DocumentSyntax Parse(IReadOnlyList<string> lines) => new ScriptDocumentParser(lines).Run();

	private DocumentSyntax Run()
	{
		int index = 0;

		while (index < _lines.Count)
			index = ReadLogicalLine(index);

		var sections = new List<SyntaxSection>(_sections.Count);

		for (int i = 0; i < _sections.Count; i++)
		{
			SectionStart start = _sections[i];
			ScriptPosition end = start.LastEnd;

			sections.Add(new SyntaxSection(start.Kind, start.Name, start.HeaderRange, new ScriptRange(start.HeaderRange.Start, end)));
		}

		return new DocumentSyntax(_tokens, _syntaxLines, sections);
	}

	/// <summary>Reads the logical line that starts at a line, and returns the index of the line after it.</summary>
	private int ReadLogicalLine(int first)
	{
		_lineTokens.Clear();
		_segments.Clear();

		int index = first;

		while (true)
		{
			string text = _lines[index];
			int commentStart = ScriptLineText.CommentStart(text);
			int comment = commentStart < text.Length ? commentStart : -1;
			int marker = ScriptLineText.FindContinuationMarker(text);

			// The compiler continues a line at a '>' before its comment; a '>' after a '//' is part of the comment here.
			if (marker >= 0 && comment >= 0 && marker > comment)
				marker = -1;

			int contentEnd =
				marker >= 0 ? marker
				: comment >= 0 ? comment
				: text.Length;

			_segments.Add((index, 0, contentEnd));

			if (marker >= 0)
			{
				_lineTokens.Add(new SyntaxToken(SyntaxTokenKind.Continuation, index, marker, 1));

				int tailEnd = comment >= 0 ? comment : text.Length;
				int tailStart = ScriptLineLexer.SkipWhiteSpace(text, marker + 1, tailEnd);
				int tailStop = ScriptLineLexer.TrimEnd(text, tailStart, tailEnd);

				if (tailStop > tailStart)
					_lineTokens.Add(new SyntaxToken(SyntaxTokenKind.Unknown, index, tailStart, tailStop - tailStart));
			}

			if (comment >= 0)
				_lineTokens.Add(new SyntaxToken(SyntaxTokenKind.Comment, index, comment, text.Length - comment));

			index++;

			if (marker < 0 || index >= _lines.Count)
				break;
		}

		var line = new LogicalLine(_lines, _segments);
		Classify(line);

		_lineTokens.Sort(
			static (left, right) => left.Line != right.Line ? left.Line.CompareTo(right.Line) : left.Character.CompareTo(right.Character)
		);
		_tokens.AddRange(_lineTokens);

		return index;
	}

	private void Classify(LogicalLine line)
	{
		string text = line.Text;
		int start = ScriptLineLexer.SkipWhiteSpace(text, 0, text.Length);
		int end = ScriptLineLexer.TrimEnd(text, start, text.Length);

		if (start >= end)
			return;

		if (text[start] == '[')
			ReadHeader(line, start, end);
		else if (text[start] == '#')
			ReadDirective(line, start, end);
		else
			ReadCommand(line, start, end);
	}

	private void ReadHeader(LogicalLine line, int start, int end)
	{
		string text = line.Text;
		int close = text.IndexOf(']', start, end - start);
		int headerEnd = close >= 0 ? close + 1 : end;

		line.AddTokens(_lineTokens, SyntaxTokenKind.SectionHeader, start, headerEnd);

		int rest = ScriptLineLexer.SkipWhiteSpace(text, headerEnd, end);

		if (rest < end)
			line.AddTokens(_lineTokens, SyntaxTokenKind.Unknown, rest, end);

		string header = text[start..headerEnd];
		string name = text[(start + 1)..(close >= 0 ? close : end)];
		ScriptRange headerRange = line.Map(start, headerEnd);

		_sections.Add(new SectionStart(ScriptSectionKinds.From(ScriptSectionHeaders.Find(header)), name, headerRange) { LastEnd = headerRange.End });
		AddLine(SyntaxLineKind.SectionHeader, line.Map(start, end), header, headerRange, []);
	}

	private void ReadDirective(LogicalLine line, int start, int end)
	{
		string text = line.Text;
		int wordEnd = start + ScriptDirectives.WordOf(text.AsSpan(start, end - start)).Length;
		string word = text[start..wordEnd];

		SyntaxLineKind kind = ScriptDirectives.Read(word) switch
		{
			ScriptDirective.Include => SyntaxLineKind.Include,
			ScriptDirective.Define => SyntaxLineKind.Define,
			ScriptDirective.FirstId => SyntaxLineKind.FirstId,
			_ => SyntaxLineKind.Invalid,
		};

		if (kind == SyntaxLineKind.Invalid)
		{
			line.AddTokens(_lineTokens, SyntaxTokenKind.Unknown, start, end);
			AddLine(SyntaxLineKind.Invalid, line.Map(start, end), string.Empty, default, []);

			return;
		}

		line.AddTokens(_lineTokens, SyntaxTokenKind.Directive, start, wordEnd);

		int rest = ScriptLineLexer.SkipWhiteSpace(text, wordEnd, end);

		IReadOnlyList<SyntaxArgument> arguments = kind switch
		{
			SyntaxLineKind.Include => ReadIncludeName(line, wordEnd, end),
			SyntaxLineKind.Define => ReadDefine(line, rest, end),
			_ => ReadRest(line, rest, end),
		};

		AddLine(kind, line.Map(start, end), word, line.Map(start, wordEnd), arguments);
	}

	/// <summary>
	/// Reads the file name of an <c>#INCLUDE</c> as the compiler reads it: between the first two quotes, or the word after the
	/// directive, which the language service takes as the rest of the line.
	/// </summary>
	/// <remarks>
	/// The compiler includes the first quoted name and ignores what stands before it, so that text is marked and the name stays.
	/// </remarks>
	private SyntaxArgument[] ReadIncludeName(LogicalLine line, int wordEnd, int end)
	{
		string text = line.Text;
		int start = ScriptLineLexer.SkipWhiteSpace(text, wordEnd, end);

		if (start >= end)
			return [];

		var name = IncludeName.Read(text, wordEnd, end);

		if (name.Form == IncludeNameForm.Bare)
		{
			line.AddTokens(_lineTokens, SyntaxTokenKind.Text, start, end);
			return [new SyntaxArgument(text[start..end], line.Map(start, end))];
		}

		int quotedEnd = name.Form == IncludeNameForm.Quoted ? name.TrailingStart : end;

		if (start < name.QuoteStart)
			line.AddTokens(_lineTokens, SyntaxTokenKind.Unknown, start, name.QuoteStart);

		line.AddTokens(_lineTokens, SyntaxTokenKind.Text, name.QuoteStart, quotedEnd);

		int rest = ScriptLineLexer.SkipWhiteSpace(text, quotedEnd, end);

		if (rest < end)
			line.AddTokens(_lineTokens, SyntaxTokenKind.Unknown, rest, end);

		// The argument is the file the compiler opens, so its text is the name as the compiler reads it, and its range is the name as written.
		return [new SyntaxArgument(name.TextIn(text), line.Map(name.Start, name.End))];
	}

	/// <summary>Reads the name and the value of a <c>#DEFINE</c>, the value being the rest of the line.</summary>
	private SyntaxArgument[] ReadDefine(LogicalLine line, int start, int end)
	{
		if (start >= end)
			return [];

		string text = line.Text;
		int nameEnd = start;

		while (nameEnd < end && !ScriptLineText.IsBlank(text[nameEnd]))
			nameEnd++;

		line.AddTokens(_lineTokens, text[start] == '@' ? SyntaxTokenKind.Text : SyntaxTokenKind.Name, start, nameEnd);

		var name = new SyntaxArgument(text[start..nameEnd], line.Map(start, nameEnd));
		int value = ScriptLineText.SkipBlanks(text, nameEnd, end);

		if (value >= end)
			return [name];

		ScriptLexer.AddArgumentTokens(line, _lineTokens, value, end);
		return [name, new SyntaxArgument(text[value..end], line.Map(value, end))];
	}

	private SyntaxArgument[] ReadRest(LogicalLine line, int start, int end)
	{
		if (start >= end)
			return [];

		line.AddTokens(_lineTokens, SyntaxTokenKind.Text, start, end);
		return [new SyntaxArgument(line.Text[start..end], line.Map(start, end))];
	}

	private void ReadCommand(LogicalLine line, int start, int end)
	{
		string text = line.Text;
		ScriptLineLexer.CommandParts parts = ScriptLineLexer.ReadCommand(text, start, end);

		if (parts.EqualsIndex < 0 || parts.NameEnd == start)
		{
			line.AddTokens(_lineTokens, SyntaxTokenKind.Unknown, start, end);
			AddLine(SyntaxLineKind.Invalid, line.Map(start, end), string.Empty, default, []);

			return;
		}

		line.AddTokens(_lineTokens, SyntaxTokenKind.CommandName, start, parts.NameEnd);
		line.AddTokens(_lineTokens, SyntaxTokenKind.Equals, parts.EqualsIndex, parts.EqualsIndex + 1);

		// "InputTimeOut =" reads as "InputTimeOut=", as the compiler's lexer reads it.
		string name = string.Concat(text.AsSpan(start, parts.NameEnd - start), "=");
		var arguments = new List<SyntaxArgument>();

		if (Array.Exists(s_rawTextCommands, command => command.Equals(name, StringComparison.OrdinalIgnoreCase)))
			ReadRawText(line, parts.EqualsIndex + 1, end, arguments);
		else
			ReadArguments(line, parts.EqualsIndex + 1, end, arguments);

		AddLine(SyntaxLineKind.Command, line.Map(start, end), name, line.Map(start, parts.NameEnd), arguments);
	}

	private void ReadRawText(LogicalLine line, int start, int end, List<SyntaxArgument> arguments)
	{
		string text = line.Text;
		(int first, int last) = ScriptLineLexer.ReadRawText(text, start, end);

		if (first < last)
			line.AddTokens(_lineTokens, SyntaxTokenKind.Text, first, last);

		arguments.Add(new SyntaxArgument(text[first..last], line.Map(first, last)));
	}

	/// <summary>
	/// Splits the text after the <c>=</c> at every comma, as the compiler does, quotes having no meaning.
	/// </summary>
	private void ReadArguments(LogicalLine line, int start, int end, List<SyntaxArgument> arguments)
	{
		string text = line.Text;

		foreach (ScriptLineLexer.ArgumentSpan argument in ScriptLineLexer.SplitArguments(text, start, end))
		{
			ScriptLexer.AddArgumentTokens(line, _lineTokens, argument.Start, argument.End);
			arguments.Add(new SyntaxArgument(text[argument.Start..argument.End], line.Map(argument.Start, argument.End)));

			if (argument.Comma >= 0)
				line.AddTokens(_lineTokens, SyntaxTokenKind.Comma, argument.Comma, argument.Comma + 1);
		}
	}

	private void AddLine(SyntaxLineKind kind, ScriptRange range, string name, ScriptRange nameRange, IReadOnlyList<SyntaxArgument> arguments)
	{
		int section = _sections.Count - 1;

		if (section >= 0)
			_sections[section].LastEnd = range.End;

		_syntaxLines.Add(new SyntaxLine(kind, range, name, nameRange, arguments, section));
	}

	private sealed class SectionStart(ScriptSectionKind kind, string name, ScriptRange headerRange)
	{
		internal ScriptSectionKind Kind { get; } = kind;

		internal string Name { get; } = name;

		internal ScriptRange HeaderRange { get; } = headerRange;

		internal ScriptPosition LastEnd { get; set; }
	}
}
