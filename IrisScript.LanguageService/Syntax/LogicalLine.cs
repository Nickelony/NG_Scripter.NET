namespace IrisScript.LanguageService.Syntax;

/// <summary>
/// The content of a line and of the lines a <c>&gt;</c> joins to it, without comments, as one text that maps back to
/// document positions.
/// </summary>
internal sealed class LogicalLine
{
	private readonly (int Line, int Start, int Offset)[] _segments;

	/// <summary>
	/// Initializes the text from its segments, each a line and the characters of it that hold content.
	/// </summary>
	internal LogicalLine(IReadOnlyList<string> lines, IReadOnlyList<(int Line, int Start, int End)> segments)
	{
		_segments = new (int, int, int)[segments.Count];

		if (segments.Count == 1)
		{
			(int line, int start, int end) = segments[0];

			Text = lines[line][start..end];
			_segments[0] = (line, start, 0);

			return;
		}

		var builder = new System.Text.StringBuilder();

		for (int i = 0; i < segments.Count; i++)
		{
			(int line, int start, int end) = segments[i];

			_segments[i] = (line, start, builder.Length);
			builder.Append(lines[line], start, end - start);
		}

		Text = builder.ToString();
	}

	internal string Text { get; }

	/// <summary>Maps an offset of <see cref="Text"/>, or its end, to its place in the document.</summary>
	internal ScriptPosition Map(int offset)
	{
		int index = _segments.Length - 1;

		while (index > 0 && _segments[index].Offset > offset)
			index--;

		(int line, int start, int segmentOffset) = _segments[index];
		return new ScriptPosition(line, start + offset - segmentOffset);
	}

	/// <summary>Maps a span of <see cref="Text"/> to a range of the document.</summary>
	internal ScriptRange Map(int start, int end) => new(Map(start), end > start ? MapEnd(end) : Map(start));

	/// <summary>Adds the tokens of a span, one for each line the span crosses, so no token leaves its line.</summary>
	internal void AddTokens(List<SyntaxToken> tokens, SyntaxTokenKind kind, int start, int end)
	{
		while (start < end)
		{
			ScriptPosition first = Map(start);
			int segmentEnd = SegmentEnd(start);
			int stop = Math.Min(end, segmentEnd);

			if (stop > start)
				tokens.Add(new SyntaxToken(kind, first.Line, first.Character, stop - start));

			start = stop;
		}
	}

	private ScriptPosition MapEnd(int end)
	{
		ScriptPosition last = Map(end - 1);
		return last with { Character = last.Character + 1 };
	}

	private int SegmentEnd(int offset)
	{
		for (int i = 0; i < _segments.Length - 1; i++)
		{
			if (_segments[i + 1].Offset > offset)
				return _segments[i + 1].Offset;
		}

		return Text.Length;
	}
}
