using IrisScript.Kernel.Runtime;
using IrisScript.LanguageService.Environment;
using IrisScript.LanguageService.Syntax;
using IrisScript.Ng;

namespace IrisScript.LanguageService.Features;

/// <summary>
/// Colors a document by meaning: sections, classic and NG commands, the names of expressions and the text arguments.
/// </summary>
/// <remarks>
/// A name resolves as the compiler resolves it: a <c>#DEFINE</c> of the same file first (PD-85), then a constant, a
/// plugin constant, a slot and a static. The tokens come in document order, none overlapping another.
/// </remarks>
internal sealed class SemanticTokenProvider
{
	private readonly IrisScriptDocument _document;
	private readonly IrisScriptEnvironment _environment;
	private readonly DialectProfile _profile;
	private readonly HashSet<string> _defines = new(StringComparer.OrdinalIgnoreCase);
	private readonly ChunkedList<IrisScriptSemanticToken> _tokens = new();

	private SemanticTokenProvider(IrisScriptDocument document, IrisScriptEnvironment environment, DialectProfile profile)
	{
		_document = document;
		_environment = environment;
		_profile = profile;
	}

	internal static IReadOnlyList<IrisScriptSemanticToken> GetTokens(
		IrisScriptDocument document,
		IrisScriptEnvironment environment,
		DialectProfile profile
	) => new SemanticTokenProvider(document, environment, profile).Run();

	private ChunkedList<IrisScriptSemanticToken> Run()
	{
		foreach (SyntaxLine line in _document.Defines)
		{
			if (line.Arguments.Count > 0 && !line.Arguments[0].Text.StartsWith('@'))
				_defines.Add(line.Arguments[0].Text);
		}

		foreach (SyntaxLine line in _document.Lines)
			AddLine(line);

		return _tokens;
	}

	private void AddLine(SyntaxLine line)
	{
		ScriptSectionKind section = _document.SectionOf(line)?.Kind ?? ScriptSectionKind.Unknown;
		IrisScriptTokenModifiers trngOnly =
			_profile.Supports(DialectFeature.Directives) ? IrisScriptTokenModifiers.None : IrisScriptTokenModifiers.NotInDialect;

		switch (line.Kind)
		{
			case SyntaxLineKind.SectionHeader:
				Recolor(
					line.NameRange,
					section == ScriptSectionKind.Unknown ? IrisScriptTokenType.UnknownSection : IrisScriptTokenType.Section
				);
				break;

			case SyntaxLineKind.Include:
			case SyntaxLineKind.FirstId:
				Recolor(line.NameRange, IrisScriptTokenType.Directive, trngOnly);

				// The quotes of a file name, which its argument leaves out, are part of the text.
				Recolor(new ScriptRange(line.NameRange.End, line.Range.End), IrisScriptTokenType.Text);
				break;

			case SyntaxLineKind.Define:
				Recolor(line.NameRange, IrisScriptTokenType.Directive, trngOnly);
				AddDefine(line);
				break;

			case SyntaxLineKind.Command:
				AddCommand(line, section);
				break;

			case SyntaxLineKind.Text:
				AddLanguageLine(line);
				break;
		}
	}

	private void AddDefine(SyntaxLine line)
	{
		if (line.Arguments.Count == 0)
			return;

		SyntaxArgument name = line.Arguments[0];

		if (name.Text.StartsWith('@'))
		{
			RecolorAll(line.Arguments, IrisScriptTokenType.Text);
			return;
		}

		Recolor(name.Range, IrisScriptTokenType.Define, IrisScriptTokenModifiers.Declaration);

		if (line.Arguments.Count > 1)
			AddValue(line.Arguments[1]);
	}

	private void AddCommand(SyntaxLine line, ScriptSectionKind section)
	{
		NgCommandDefinition? definition = _environment.FindNgCommand(line.Name);
		bool classic = CommandScopes.IsClassic(_profile, section, line.Name);

		// The compiler's [Options] builder tries its classic commands before the NG ones, as VB6 does.
		if (classic)
		{
			Recolor(line.NameRange, IrisScriptTokenType.ClassicCommand);
		}
		else if (definition is not null)
		{
			Recolor(
				line.NameRange,
				IrisScriptTokenType.NgCommand,
				_profile.Supports(DialectFeature.NgCommands) ? IrisScriptTokenModifiers.None : IrisScriptTokenModifiers.NotInDialect
			);
		}
		else
		{
			Recolor(line.NameRange, IrisScriptTokenType.UnknownCommand);
		}

		NgCommandDefinition? typed = classic ? null : definition;

		for (int index = 0; index < line.Arguments.Count; index++)
		{
			SyntaxArgument argument = line.Arguments[index];

			if (CommandScopes.IsTextArgument(_profile, section, line.Name, typed, index))
				Recolor(argument.Range, IrisScriptTokenType.Text);
			else
				AddValue(argument);
		}
	}

	/// <summary>
	/// Colors the numbers and names of an expression argument, and text that is no expression, from its syntax tokens.
	/// </summary>
	private void AddValue(SyntaxArgument argument)
	{
		(int first, int end) = TokensIn(argument.Range);

		for (int index = first; index < end; index++)
		{
			SyntaxToken token = _document.Tokens[index];

			IrisScriptTokenType? type = token.Kind switch
			{
				SyntaxTokenKind.Number => IrisScriptTokenType.Number,
				SyntaxTokenKind.Name => ClassifyName(_document.GetLineText(token.Line).Substring(token.Character, token.Length)),
				SyntaxTokenKind.Text => IrisScriptTokenType.Text,
				_ => null,
			};

			if (type is { } known)
				_tokens.Add(new IrisScriptSemanticToken(token.Line, token.Character, token.Length, known, IrisScriptTokenModifiers.None));
		}
	}

	private IrisScriptTokenType ClassifyName(string name)
	{
		if (_defines.Contains(name))
			return IrisScriptTokenType.Define;

		// The discard stands for IGNORE, a constant (PD-97), and the words of a switch are words of the classic commands, which a
		// dialect without the NG layer has although it has no constants.
		if (name == "_" || name.Equals("ENABLED", StringComparison.OrdinalIgnoreCase) || name.Equals("DISABLED", StringComparison.OrdinalIgnoreCase))
			return IrisScriptTokenType.Constant;

		return _environment.Classify(name) switch
		{
			NameKind.Constant => IrisScriptTokenType.Constant,
			NameKind.PluginConstant => IrisScriptTokenType.PluginConstant,
			NameKind.Slot => IrisScriptTokenType.Slot,
			NameKind.Static => IrisScriptTokenType.StaticObject,
			_ => IrisScriptTokenType.UnknownName,
		};
	}

	private void AddLanguageLine(SyntaxLine line)
	{
		// The end mark of [ExtraNG] is the one string line without arguments.
		if (line.Arguments.Count == 0)
		{
			Recolor(line.Range, IrisScriptTokenType.Directive);
			return;
		}

		if (line.Arguments.Count == 2)
			Recolor(line.Arguments[0].Range, IrisScriptTokenType.Number);

		Recolor(line.Arguments[^1].Range, IrisScriptTokenType.Text);
	}

	private void RecolorAll(IReadOnlyList<SyntaxArgument> arguments, IrisScriptTokenType type)
	{
		foreach (SyntaxArgument argument in arguments)
			Recolor(argument.Range, type);
	}

	/// <summary>Gives every syntax token of a range but the punctuation and the comments one meaning.</summary>
	/// <remarks>
	/// The syntax tokens never leave their line, so a range that a <c>&gt;</c> continues gives one token per line.
	/// </remarks>
	private void Recolor(ScriptRange range, IrisScriptTokenType type, IrisScriptTokenModifiers modifiers = IrisScriptTokenModifiers.None)
	{
		(int first, int end) = TokensIn(range);

		for (int index = first; index < end; index++)
		{
			SyntaxToken token = _document.Tokens[index];

			if (token.Kind is not (SyntaxTokenKind.Comment or SyntaxTokenKind.Continuation or SyntaxTokenKind.Comma or SyntaxTokenKind.Equals))
				_tokens.Add(new IrisScriptSemanticToken(token.Line, token.Character, token.Length, type, modifiers));
		}
	}

	/// <summary>Finds the indexes of the syntax tokens that start inside a range, as a first index and an end.</summary>
	/// <remarks>
	/// Each bound is a binary search of the tokens, which stand in document order, so a line of many arguments costs a
	/// few steps for each one and not a walk from the start of the line.
	/// </remarks>
	private (int First, int End) TokensIn(ScriptRange range)
	{
		if (range.Start == range.End)
			return (0, 0);

		return (FirstTokenFrom(range.Start), FirstTokenFrom(range.End));
	}

	/// <summary>Finds the index of the first syntax token that starts at or after a position.</summary>
	private int FirstTokenFrom(ScriptPosition position)
	{
		IReadOnlyList<SyntaxToken> tokens = _document.Tokens;

		int low = 0;
		int high = tokens.Count;

		while (low < high)
		{
			int middle = low + ((high - low) / 2);
			SyntaxToken token = tokens[middle];

			if (new ScriptPosition(token.Line, token.Character) < position)
				low = middle + 1;
			else
				high = middle;
		}

		return low;
	}
}
