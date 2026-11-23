using IrisScript.LanguageService;

namespace IrisScript.Tests.LanguageService;

/// <summary>Pins the outline and the folding ranges of a document.</summary>
[TestClass]
[TestCategory("Fast")]
public sealed class IrisScriptFeatureTests
{
	private static readonly IrisScriptLanguageService s_service = new();

	private const string Script =
		"#INCLUDE \"Top.txt\"\r\n[Options]\r\n#DEFINE MY_ID 3\r\n[Title]\r\nLoadCamera= 0,0,0,0,0,0,0\r\n[Level]\r\nName= Coastal Ruins\r\n#INCLUDE \"a.txt\"\r\n#INCLUDE \"b.txt\"\r\nLevel= data\\coastal,101\r\n[Level]\r\nLevel= data\\x,102\r\n";

	[TestMethod]
	public void Symbols_NameEachLevelByItsNameText_AndHoldTheIncludesAndDefinesOfTheirSection()
	{
		var document = IrisScriptDocument.Parse(Script);

		Assert.AreSequenceEqual(
			[
				"Include 'Top.txt' 0:0-0:18 []",
				"Section '[Options]' 1:0-2:15 [Define 'MY_ID' = 3]",
				"Section '[Title]' 3:0-4:25 []",
				"Level 'Coastal Ruins' 5:0-9:23 [Include 'a.txt', Include 'b.txt']",
				"Level '[Level]' 10:0-11:17 []",
			],
			s_service.GetDocumentSymbols(document).Select(Describe)
		);
	}

	[TestMethod]
	public void Symbols_OfALevel_NameItsHeaderAsTheDetail()
	{
		IrisScriptSymbol level = s_service.GetDocumentSymbols(IrisScriptDocument.Parse(Script))[3];

		Assert.AreEqual("[Level]", level.Detail);
		Assert.AreEqual("5:0-5:7", LanguageServiceFixtures.Describe(level.SelectionRange));
	}

	[TestMethod]
	public void Folding_FoldsSectionsIncludeRunsCommentRunsAndContinuedCommands()
	{
		var document = IrisScriptDocument.Parse(
			"; one\r\n; two\r\n[Level]\r\n#INCLUDE a.txt\r\n#INCLUDE b.txt\r\nCustomize= CUST_RAIN, >\r\n12\r\nName= A\r\n"
		);

		Assert.AreSequenceEqual(
			["Comment 0-1", "Section 2-7", "Imports 3-4", "Continuation 5-6"],
			s_service.GetFoldingRanges(document).Select(range => $"{range.Kind} {range.StartLine}-{range.EndLine}")
		);
	}

	[TestMethod]
	public void Folding_GivesSectionsAndContinuationsDistinctKinds_AndNeverTheRegionKind()
	{
		var document = IrisScriptDocument.Parse("[Level]\r\nCustomize= CUST_RAIN, >\r\n12\r\nName= A\r\n");

		IrisScriptFoldingKind[] kinds = [.. s_service.GetFoldingRanges(document).Select(range => range.Kind)];

		IrisScriptFoldingKind[] expected = [IrisScriptFoldingKind.Section, IrisScriptFoldingKind.Continuation];
		string[] names = ["Section", "Continuation", "Comment", "Imports"];

		Assert.AreSequenceEqual(expected, kinds);
		Assert.AreSequenceEqual(names, Enum.GetNames<IrisScriptFoldingKind>());
	}

	// The LSP forbids an empty or blank symbol name, and the outline names a header as the document writes it.
	[TestMethod]
	public void Symbols_LeaveOutAnEntryWithoutAVisibleName_AndKeepAnUnterminatedHeaderAsWritten()
	{
		var document = IrisScriptDocument.Parse(
			"#INCLUDE \"  \"\r\n#DEFINE @plugins clear\r\n#DEFINE MY_ID 3\r\n[Level\r\n#INCLUDE \"x.txt\"\r\n[Options] junk\r\n"
		);

		Assert.AreSequenceEqual(
			["Define 'MY_ID' 2:0-2:15 []", "Section '[Level' 3:0-4:16 [Include 'x.txt']", "Section '[Options]' 5:0-5:14 []"],
			s_service.GetDocumentSymbols(document).Select(Describe)
		);
	}

	[TestMethod]
	public void Tr4Dialect_OutlinesTheSectionsAlone_AndFoldsNoIncludeRun()
	{
		var service = new IrisScriptLanguageService(IrisScriptDialect.Tr4);
		var document = IrisScriptDocument.Parse("#INCLUDE a.txt\r\n[Level]\r\n#DEFINE X 1\r\n#INCLUDE b.txt\r\n#INCLUDE c.txt\r\nName= A\r\n");

		Assert.AreSequenceEqual(["Level 'A' 1:0-5:7 []"], service.GetDocumentSymbols(document).Select(Describe));
		Assert.AreSequenceEqual(["Section 1-5"], service.GetFoldingRanges(document).Select(range => $"{range.Kind} {range.StartLine}-{range.EndLine}"));
		Assert.AreSequenceEqual(["Section 1-5", "Imports 3-4"], s_service.GetFoldingRanges(document).Select(range => $"{range.Kind} {range.StartLine}-{range.EndLine}"));
	}

	[TestMethod]
	public void Symbols_OfALanguageFile_AreItsSections()
	{
		var document = IrisScriptDocument.Parse("[Strings]\r\nA\r\n[PCStrings]\r\nB\r\n", IrisScriptDocumentKind.Language);

		Assert.AreSequenceEqual(
			["Section '[Strings]' 0:0-1:1 []", "Section '[PCStrings]' 2:0-3:1 []"],
			s_service.GetDocumentSymbols(document).Select(Describe)
		);
	}

	private static string Describe(IrisScriptSymbol symbol)
	{
		string children = string.Join(
			", ",
			symbol.Children.Select(child => $"{child.Kind} '{child.Name}'{(child.Detail is null ? string.Empty : " = " + child.Detail)}")
		);
		return $"{symbol.Kind} '{symbol.Name}' {LanguageServiceFixtures.Describe(symbol.Range)} [{children}]";
	}
}
