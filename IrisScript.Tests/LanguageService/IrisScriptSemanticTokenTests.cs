using IrisScript.LanguageService;
using static IrisScript.Tests.LanguageService.LanguageServiceFixtures;

namespace IrisScript.Tests.LanguageService;

[TestClass]
[TestCategory("Fast")]
public sealed class IrisScriptSemanticTokenTests
{
	private static readonly IrisScriptEnvironment s_environment = CreateEnvironment();

	[TestMethod]
	public void Commands_AreClassicNgOrUnknownByTheirSection()
	{
		Assert.AreSequenceEqual(
			[
				"Section 0:0 '[Options]'",
				"ClassicCommand 1:0 'Title'",
				"Constant 1:7 'ENABLED'",
				"NgCommand 2:0 'Diagnostic'",
				"Constant 2:12 'ENABLED'",
				"Section 3:0 '[Level]'",
				"ClassicCommand 4:0 'Horizon'",
				"Constant 4:9 'ENABLED'",
				"UnknownCommand 5:0 'Title'",
				"Constant 5:7 'ENABLED'",
				"NgCommand 6:0 'Snow'",
				"Number 6:6 '2'",
				"UnknownSection 7:0 '[Bogus]'",
			],
			Tokens("[Options]\r\nTitle= ENABLED\r\nDiagnostic= ENABLED\r\n[Level]\r\nHorizon= ENABLED\r\nTitle= ENABLED\r\nSnow= 2\r\n[Bogus]\r\n")
		);
	}

	[TestMethod]
	public void Names_ResolveAsTheCompilerResolvesThem()
	{
		const string script = "#DEFINE MY_ID 4\r\n[Level]\r\nCustomize= CUST_RAIN, MY_ID, PTEST_ONE, LARA, PLANT0, NOPE, _\r\n";

		Assert.AreSequenceEqual(
			[
				"Directive 0:0 '#DEFINE'",
				"Define+Declaration 0:8 'MY_ID'",
				"Number 0:14 '4'",
				"Section 1:0 '[Level]'",
				"NgCommand 2:0 'Customize'",
				"Constant 2:11 'CUST_RAIN'",
				"Define 2:22 'MY_ID'",
				"PluginConstant 2:29 'PTEST_ONE'",
				"Slot 2:40 'LARA'",
				"StaticObject 2:46 'PLANT0'",
				"UnknownName 2:54 'NOPE'",
				"Constant 2:60 '_'",
			],
			Tokens(script)
		);
	}

	[TestMethod]
	public void TextArguments_AreTextWhateverTheyHold()
	{
		const string script =
			"[Level]\r\nName= CL_RED, Ruins\r\nLevel= DATA\\X,101\r\nKey= 1,Gold Key,0,0,0,0,0,0\r\nWindowsFont= 1, Arial, 0, 12, 1, 2\r\n";

		Assert.AreSequenceEqual(
			[
				"Section 0:0 '[Level]'",
				"ClassicCommand 1:0 'Name'",
				"Text 1:6 'CL_RED, Ruins'",
				"ClassicCommand 2:0 'Level'",
				"Text 2:7 'DATA\\X'",
				"Number 2:14 '101'",
				"ClassicCommand 3:0 'Key'",
				"Number 3:5 '1'",
				"Text 3:7 'Gold Key'",
				"Number 3:16 '0'",
				"Number 3:18 '0'",
				"Number 3:20 '0'",
				"Number 3:22 '0'",
				"Number 3:24 '0'",
				"Number 3:26 '0'",
				"NgCommand 4:0 'WindowsFont'",
				"Number 4:13 '1'",
				"Text 4:16 'Arial'",
				"Number 4:23 '0'",
				"Number 4:26 '12'",
				"Number 4:30 '1'",
				"Number 4:33 '2'",
			],
			Tokens(script)
		);
	}

	[TestMethod]
	public void Tr4Dialect_MarksTheNgCommandsAndDirectives()
	{
		var service = new IrisScriptLanguageService(IrisScriptDialect.Tr4);
		var document = IrisScriptDocument.Parse("#INCLUDE \"a.txt\"\r\n[Level]\r\nSnow= 2\r\nHorizon= ENABLED\r\n");

		Assert.AreSequenceEqual(
			[
				"Directive+NotInDialect 0:0 '#INCLUDE'",
				"Text 0:9 '\"a.txt\"'",
				"Section 1:0 '[Level]'",
				"NgCommand+NotInDialect 2:0 'Snow'",
				"Number 2:6 '2'",
				"ClassicCommand 3:0 'Horizon'",
				"Constant 3:9 'ENABLED'",
			],
			Describe(document, service.GetSemanticTokens(document, s_environment))
		);
	}

	[TestMethod]
	public void ContinuedCommand_GivesEachLineItsOwnTokens()
	{
		Assert.AreSequenceEqual(
			["Section 0:0 '[Level]'", "NgCommand 1:0 'Customize'", "Constant 1:11 'CUST_RAIN'", "Number 2:0 '12'"],
			Tokens("[Level]\r\nCustomize= CUST_RAIN, >\r\n12\r\n")
		);
	}

	[TestMethod]
	public void LineOfAnIncludeFile_AboveItsFirstHeader_TakesAnySectionsCommands()
	{
		Assert.AreSequenceEqual(
			[
				"ClassicCommand 0:0 'Horizon'",
				"Constant 0:9 'ENABLED'",
				"ClassicCommand 1:0 'Title'",
				"Constant 1:7 'ENABLED'",
				"NgCommand 2:0 'Snow'",
				"Number 2:6 '1'",
			],
			Tokens("Horizon= ENABLED\r\nTitle= ENABLED\r\nSnow= 1\r\n")
		);
	}

	[TestMethod]
	public void LanguageDocument_ColorsItsSectionsStringsAndExtraNgIndexes()
	{
		var document = IrisScriptDocument.Parse(
			"[Strings]\r\nLevel one\r\n[ExtraNG]\r\n12: Hello\r\nTHE LAST STRING ENTRY\r\n",
			IrisScriptDocumentKind.Language
		);

		Assert.AreSequenceEqual(
			[
				"Section 0:0 '[Strings]'",
				"Text 1:0 'Level one'",
				"Section 2:0 '[ExtraNG]'",
				"Number 3:0 '12'",
				"Text 3:4 'Hello'",
				"Directive 4:0 'THE LAST STRING ENTRY'",
			],
			Describe(document, new IrisScriptLanguageService().GetSemanticTokens(document, s_environment))
		);
	}

	[TestMethod]
	public void Tokens_ComeInDocumentOrder_NoneOverlappingAnother()
	{
		var document = IrisScriptDocument.Parse(
			"#DEFINE A 1+B\r\n[Options]\r\nPlugin= 1, Plugin_Test, IGNORE\r\n[Level]\r\nCustomize= CUST_RAIN, > ; more\r\n 12 ,A ; end\r\nName= A, B\r\n#INCLUDE \"x.txt\" tail\r\n[Bad] junk\r\n"
		);

		IReadOnlyList<IrisScriptSemanticToken> tokens = new IrisScriptLanguageService().GetSemanticTokens(document, s_environment);

		IrisScriptDocumentTests.AssertOrdered(tokens.Select(token => (token.Line, token.Character, token.Length)));
		Assert.HasCount(20, tokens);
	}

	// A line of many arguments costs a few steps for each one: the walk from the start of the line that the first version made
	// took tens of seconds for this line, where the search takes milliseconds.
	[TestMethod]
	public void LineWithManyArguments_IsTokenizedInLinearTime()
	{
		const int count = 40_000;

		string script = "[Level]\r\nAnimation= " + string.Join(", ", Enumerable.Range(0, count).Select(index => index % 2 == 0 ? "LARA" : "12")) + "\r\n";
		var document = IrisScriptDocument.Parse(script);

		var watch = System.Diagnostics.Stopwatch.StartNew();
		IReadOnlyList<IrisScriptSemanticToken> tokens = new IrisScriptLanguageService().GetSemanticTokens(document, s_environment);
		watch.Stop();

		Assert.HasCount(count + 2, tokens);
		Assert.AreEqual(IrisScriptTokenType.Slot, tokens[2].Type);
		Assert.AreEqual(IrisScriptTokenType.Number, tokens[3].Type);
		Assert.IsLessThan(5_000, watch.ElapsedMilliseconds, "The tokens took " + watch.ElapsedMilliseconds + " ms.");
		IrisScriptDocumentTests.AssertOrdered(tokens.Select(token => (token.Line, token.Character, token.Length)));
	}

	[TestMethod]
	public void Legend_NamesEveryTypeAndModifier()
	{
		Assert.HasCount(Enum.GetValues<IrisScriptTokenType>().Length, IrisScriptSemanticTokenLegend.TokenTypes);
		Assert.HasCount(Enum.GetValues<IrisScriptTokenModifiers>().Length - 1, IrisScriptSemanticTokenLegend.TokenModifiers);
		Assert.AreEqual("string", IrisScriptSemanticTokenLegend.TokenTypes[(int)IrisScriptTokenType.Text]);
		Assert.AreEqual("notInDialect", IrisScriptSemanticTokenLegend.TokenModifiers[1]);
	}

	private static IReadOnlyList<string> Tokens(string script)
	{
		var document = IrisScriptDocument.Parse(script);
		return Describe(document, new IrisScriptLanguageService().GetSemanticTokens(document, s_environment));
	}
}
