using IrisScript.Kernel.Syntax;
using IrisScript.LanguageService;
using static IrisScript.Tests.LanguageService.LanguageServiceFixtures;

namespace IrisScript.Tests.LanguageService;

[TestClass]
[TestCategory("Fast")]
public sealed class IrisScriptDocumentTests
{
	[TestMethod]
	public void Command_SplitsAtEveryComma_WithItsNameAndExactSpans()
	{
		var document = IrisScriptDocument.Parse("[Level]\r\n  Fog= 1 , $1F,, CL_RED+2 ; red\r\n");

		Assert.AreSequenceEqual(
			[
				"SectionHeader 0:0 '[Level]'",
				"CommandName 1:2 'Fog'",
				"Equals 1:5 '='",
				"Number 1:7 '1'",
				"Comma 1:9 ','",
				"Number 1:11 '$1F'",
				"Comma 1:14 ','",
				"Comma 1:15 ','",
				"Name 1:17 'CL_RED'",
				"Operator 1:23 '+'",
				"Number 1:24 '2'",
				"Comment 1:26 '; red'",
			],
			Describe(document)
		);

		SyntaxLine fog = document.Lines[1];

		Assert.AreEqual("Fog=", fog.Name);
		Assert.AreEqual(0, fog.SectionIndex);
		Assert.AreSequenceEqual(["1", "$1F", string.Empty, "CL_RED+2"], fog.Arguments.Select(argument => argument.Text));
		Assert.AreSequenceEqual(["1:7-1:8", "1:11-1:14", "1:15-1:15", "1:17-1:25"], fog.Arguments.Select(argument => Describe(argument.Range)));
	}

	[TestMethod]
	public void SpaceBeforeTheEquals_IsLeftOutOfTheName()
	{
		SyntaxLine line = IrisScriptDocument.Parse("InputTimeOut = 100").Lines.Single();

		Assert.AreEqual("InputTimeOut=", line.Name);
		Assert.AreEqual("0:0-0:12", Describe(line.NameRange));
	}

	[TestMethod]
	public void ContinuedCommand_JoinsItsLines_AndMapsEachArgumentToItsOwnLine()
	{
		var document = IrisScriptDocument.Parse("Customize= CUST_RAIN, > ; more\r\n\t12,");

		SyntaxLine line = document.Lines.Single();

		Assert.AreEqual("0:0-1:4", Describe(line.Range));
		Assert.AreSequenceEqual(["CUST_RAIN", "12", string.Empty], line.Arguments.Select(argument => argument.Text));
		Assert.AreSequenceEqual(["0:11-0:20", "1:1-1:3", "1:4-1:4"], line.Arguments.Select(argument => Describe(argument.Range)));

		Assert.AreSequenceEqual(
			[
				"CommandName 0:0 'Customize'",
				"Equals 0:9 '='",
				"Name 0:11 'CUST_RAIN'",
				"Comma 0:20 ','",
				"Continuation 0:22 '>'",
				"Comment 0:24 '; more'",
				"Number 1:1 '12'",
				"Comma 1:3 ','",
			],
			Describe(document)
		);
	}

	[TestMethod]
	public void SemicolonComment_EndsTheLine_AndADoubleSlashOnlyWithoutOne()
	{
		var document = IrisScriptDocument.Parse("Name= a // b\r\nName= c // d ; e");

		Assert.AreSequenceEqual(["a", "c // d"], document.Lines.Select(line => line.Arguments.Single().Text));
		Assert.AreSequenceEqual(
			["Comment 0:8 '// b'", "Comment 1:13 '; e'"],
			Describe(document).Where(token => token.StartsWith("Comment", StringComparison.Ordinal))
		);
	}

	[TestMethod]
	public void NameAndLegend_TakeTheirWholeTextAsOneArgument_CommasIncluded()
	{
		var document = IrisScriptDocument.Parse("Name= Cleopatra, Palaces\r\nLegend= One, two\r\nLevel= data\\x,105");

		Assert.AreSequenceEqual(["Cleopatra, Palaces"], document.Lines[0].Arguments.Select(argument => argument.Text));
		Assert.AreSequenceEqual(["One, two"], document.Lines[1].Arguments.Select(argument => argument.Text));
		Assert.AreSequenceEqual(["data\\x", "105"], document.Lines[2].Arguments.Select(argument => argument.Text));
		Assert.AreEqual("Text 2:7 'data\\x'", Describe(document)[^3]);
	}

	[TestMethod]
	public void Directives_ReadTheirFileNameAndDefine()
	{
		var document = IrisScriptDocument.Parse(
			"#INCLUDE \"My Levels.txt\"\r\n#include Other.txt\r\n#DEFINE MY_ID 12+FOO\r\n#DEFINE @Plugin_X 2\r\n#FIRST_ID TriggerGroup=5"
		);

		Assert.AreSequenceEqual(
			[SyntaxLineKind.Include, SyntaxLineKind.Include, SyntaxLineKind.Define, SyntaxLineKind.Define, SyntaxLineKind.FirstId],
			document.Lines.Select(line => line.Kind)
		);

		Assert.AreSequenceEqual(["My Levels.txt", "Other.txt"], document.Includes.Select(line => line.Arguments.Single().Text));
		Assert.AreSequenceEqual(["0:10-0:23", "1:9-1:18"], document.Includes.Select(line => Describe(line.Arguments.Single().Range)));
		Assert.AreSequenceEqual(["MY_ID", "12+FOO"], document.Defines[0].Arguments.Select(argument => argument.Text));
		Assert.AreSequenceEqual(["@Plugin_X", "2"], document.Defines[1].Arguments.Select(argument => argument.Text));

		Assert.AreSequenceEqual(
			[
				"Directive 0:0 '#INCLUDE'",
				"Text 0:9 '\"My Levels.txt\"'",
				"Directive 1:0 '#include'",
				"Text 1:9 'Other.txt'",
				"Directive 2:0 '#DEFINE'",
				"Name 2:8 'MY_ID'",
				"Number 2:14 '12'",
				"Operator 2:16 '+'",
				"Name 2:17 'FOO'",
				"Directive 3:0 '#DEFINE'",
				"Text 3:8 '@Plugin_X'",
				"Number 3:18 '2'",
				"Directive 4:0 '#FIRST_ID'",
				"Text 4:10 'TriggerGroup=5'",
			],
			Describe(document)
		);
	}

	// The compiler stops at the first of these lines; the syntax model reads past each one.
	[TestMethod]
	public void LinesTheCompilerStopsAt_AreReadAndTheParseGoesOn()
	{
		var document = IrisScriptDocument.Parse(
			"Stray line\r\n[Options]\r\n#INCLUDEX a\r\n[Bogus]\r\nNoEquals here\r\n[Level]\r\nUnknown= 1\r\nName= Last"
		);

		Assert.AreSequenceEqual(
			[
				SyntaxLineKind.Invalid,
				SyntaxLineKind.SectionHeader,
				SyntaxLineKind.Invalid,
				SyntaxLineKind.SectionHeader,
				SyntaxLineKind.Invalid,
				SyntaxLineKind.SectionHeader,
				SyntaxLineKind.Command,
				SyntaxLineKind.Command,
			],
			document.Lines.Select(line => line.Kind)
		);

		Assert.AreSequenceEqual(
			[ScriptSectionKind.Options, ScriptSectionKind.Unknown, ScriptSectionKind.Level],
			document.Sections.Select(section => section.Kind)
		);

		Assert.AreSequenceEqual([-1, 0, 0, 1, 1, 2, 2, 2], document.Lines.Select(line => line.SectionIndex));
		Assert.AreEqual("Unknown 0:0 'Stray line'", Describe(document)[0]);
	}

	[TestMethod]
	public void Section_RunsFromItsHeaderToItsLastLine_LeavingTrailingCommentsOut()
	{
		var document = IrisScriptDocument.Parse("[Title]\r\nLoadCamera= 0\r\n\r\n; note\r\n[Level]\r\nName= A");

		Assert.AreSequenceEqual(["0:0-1:13", "4:0-5:7"], document.Sections.Select(section => Describe(section.Range)));
		Assert.AreSequenceEqual(["Title", "Level"], document.Sections.Select(section => section.Name));
	}

	[TestMethod]
	public void LanguageDocument_ReadsHeadersCommentsStringsAndExtraNgLines()
	{
		var document = IrisScriptDocument.Parse(
			"; head\r\n[Strings]\r\nLevel one\r\n  ; indented\r\n[ExtraNG]\r\n12: Hello, world\r\nTHE LAST STRING ENTRY\r\n13: ignored",
			IrisScriptDocumentKind.Language
		);

		Assert.AreSequenceEqual(
			[
				"Comment 0:0 '; head'",
				"SectionHeader 1:0 '[Strings]'",
				"Text 2:0 'Level one'",
				"Text 3:2 '; indented'",
				"SectionHeader 4:0 '[ExtraNG]'",
				"Number 5:0 '12'",
				"Text 5:4 'Hello, world'",
				"Directive 6:0 'THE LAST STRING ENTRY'",
				"Comment 7:0 '13: ignored'",
			],
			Describe(document)
		);

		Assert.AreSequenceEqual([ScriptSectionKind.Strings, ScriptSectionKind.ExtraNg], document.Sections.Select(section => section.Kind));
		Assert.AreSequenceEqual(["12", "Hello, world"], document.Lines[4].Arguments.Select(argument => argument.Text));
	}

	[TestMethod]
	public void Positions_CountUtf16UnitsOfTheLineAsWritten()
	{
		var document = IrisScriptDocument.Parse("\tName= Été \U0001F600, x");

		SyntaxArgument name = document.Lines.Single().Arguments.Single();

		Assert.AreEqual("Été \U0001F600, x", name.Text);
		Assert.AreEqual("0:7-0:16", Describe(name.Range));
	}

	[TestMethod]
	public void LineTerminators_CrLfLfAndCr_EachEndALine()
	{
		var document = IrisScriptDocument.Parse("A= 1\r\nB= 2\nC= 3\rD= 4\r\n");

		Assert.AreEqual(4, document.LineCount);
		Assert.AreSequenceEqual([0, 1, 2, 3], document.Lines.Select(line => line.Range.Start.Line));
	}

	[TestMethod]
	public void PluginLines_AreTheCommandsNamedPlugin()
	{
		var document = IrisScriptDocument.Parse("[Options]\r\nPlugin= 1, Plugin_Video, IGNORE\r\nplugin= 2,Plugin_X,0\r\nTitle= ENABLED");

		Assert.AreSequenceEqual(["Plugin_Video", "Plugin_X"], document.PluginLines.Select(line => line.Arguments[1].Text));
	}

	// The compiler's splitter replaces the terminators of the whole text first; the syntax model splits without that copy.
	[TestMethod]
	[DataRow("")]
	[DataRow("a")]
	[DataRow("a\r\n")]
	[DataRow("a\r\n\r\nb")]
	[DataRow("a\rb\nc\r\n\rd\n")]
	[DataRow("\n\n")]
	public void Lines_AreTheCompilersLines(string text)
	{
		var document = IrisScriptDocument.Parse(text);
		string[] expected = SourceLines.Split(text);

		Assert.AreSequenceEqual(expected, Enumerable.Range(0, document.LineCount).Select(document.GetLineText));
	}

	// The lines and the syntax lines of a long document are chunked, so a chunk border must not move a line.
	[TestMethod]
	public void LongDocument_KeepsEveryLineAndSyntaxLineAcrossTheChunkBorders()
	{
		string text = string.Concat(Enumerable.Range(0, 5000).Select(index => "Snow= " + index + "\r\n"));
		var document = IrisScriptDocument.Parse(text);

		Assert.AreEqual(5000, document.LineCount);
		Assert.AreSequenceEqual(
			SourceLines.Split(text),
			Enumerable.Range(0, document.LineCount).Select(document.GetLineText)
		);

		Assert.HasCount(5000, document.Lines);
		Assert.AreEqual("4999", document.Lines[^1].Arguments.Single().Text);
		Assert.AreEqual("2048", document.Lines[2048].Arguments.Single().Text);
	}

	// An editor counts a line after a final terminator, which LineCount leaves out, as the compiler does.
	[TestMethod]
	public void LineAfterTheLast_ReadsAsEmpty_AndNoLineBeyondIt()
	{
		var document = IrisScriptDocument.Parse("a\r\n");

		Assert.AreEqual(1, document.LineCount);
		Assert.AreEqual(string.Empty, document.GetLineText(1));
		Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => document.GetLineText(2));
		Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => document.GetLineText(-1));
	}

	[TestMethod]
	public void Tokens_ComeInDocumentOrder_NoneOverlappingAnother()
	{
		var document = IrisScriptDocument.Parse(
			"; c\r\n[Level]\r\nCustomize= CUST_RAIN, > ; more\r\n 12 ,13 ; end\r\nName= A, B\r\n#INCLUDE \"x.txt\" tail\r\n[Bad] junk > x\r\n"
		);

		AssertOrdered(document.Tokens.Select(token => (token.Line, token.Character, token.Length)));
	}

	internal static void AssertOrdered(IEnumerable<(int Line, int Character, int Length)> tokens)
	{
		(int Line, int End) previous = (-1, 0);

		foreach ((int line, int character, int length) in tokens)
		{
			Assert.IsTrue(
				line > previous.Line || (line == previous.Line && character >= previous.End),
				$"{line}:{character} overlaps or precedes the token before it"
			);
			Assert.IsGreaterThan(0, length);

			previous = (line, character + length);
		}
	}

	[TestMethod]
	public void EmptyDocument_HasNoLine()
	{
		var document = IrisScriptDocument.Parse(string.Empty);

		Assert.AreEqual(0, document.LineCount);
		Assert.IsEmpty(document.Tokens);
		Assert.IsEmpty(document.Lines);
	}
}
