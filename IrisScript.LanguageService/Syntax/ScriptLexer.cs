using IrisScript.Kernel.Numerics;
using IrisScript.Kernel.Syntax;

namespace IrisScript.LanguageService.Syntax;

/// <summary>Reads the shapes the parsers share: comments, words and the terms of an argument.</summary>
internal static class ScriptLexer
{
	/// <summary>
	/// Adds the tokens of an argument: the numbers, names and operators of an expression, or one text token for
	/// anything else.
	/// </summary>
	/// <remarks>
	/// An expression joins numbers and names with <c>+</c> and <c>-</c>, as the compiler's evaluator reads it, and a
	/// sign may lead it.
	/// </remarks>
	internal static void AddArgumentTokens(LogicalLine line, List<SyntaxToken> tokens, int start, int end)
	{
		if (start >= end)
			return;

		if (!IsExpression(line.Text, start, end))
		{
			line.AddTokens(tokens, SyntaxTokenKind.Text, start, end);
			return;
		}

		string text = line.Text;
		int position = start;

		while (position < end)
		{
			position = ScriptLineText.SkipBlanks(text, position, end);

			if (position >= end)
				break;

			if (text[position] is '+' or '-')
			{
				line.AddTokens(tokens, SyntaxTokenKind.Operator, position, position + 1);
				position++;
				continue;
			}

			int termEnd = position;

			while (termEnd < end && text[termEnd] is not ('+' or '-') && !ScriptLineText.IsBlank(text[termEnd]))
				termEnd++;

			SyntaxTokenKind kind = NumericLiteral.IsLiteral(text.AsSpan(position, termEnd - position))
				? SyntaxTokenKind.Number
				: SyntaxTokenKind.Name;

			line.AddTokens(tokens, kind, position, termEnd);
			position = termEnd;
		}
	}

	/// <summary>Tells whether a span is numbers and names joined by <c>+</c> and <c>-</c>.</summary>
	private static bool IsExpression(string text, int start, int end)
	{
		bool expectTerm = true;
		bool sawTerm = false;
		int position = start;

		while (position < end)
		{
			position = ScriptLineText.SkipBlanks(text, position, end);

			if (position >= end)
				break;

			char character = text[position];

			if (character is '+' or '-')
			{
				// Only a sign may stand before the first term; any later operator needs a term before it.
				if (expectTerm && sawTerm)
					return false;

				expectTerm = true;
				position++;
				continue;
			}

			int termEnd = position;

			while (termEnd < end && text[termEnd] is not ('+' or '-') && !ScriptLineText.IsBlank(text[termEnd]))
				termEnd++;

			if (!expectTerm || !IsTerm(text.AsSpan(position, termEnd - position)))
				return false;

			expectTerm = false;
			sawTerm = true;
			position = termEnd;
		}

		return sawTerm && !expectTerm;
	}

	private static bool IsTerm(ReadOnlySpan<char> term)
	{
		if (NumericLiteral.IsLiteral(term))
			return true;

		if (!(char.IsAsciiLetter(term[0]) || term[0] is '_' or '@'))
			return false;

		foreach (char character in term[1..])
		{
			if (!(char.IsAsciiLetterOrDigit(character) || character == '_'))
				return false;
		}

		return true;
	}
}
