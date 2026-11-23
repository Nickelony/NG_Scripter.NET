using IrisScript.Kernel.Diagnostics;
using IrisScript.Kernel.Runtime;
using IrisScript.Language;
using IrisScript.LanguageService;
using IrisScript.Model;
using static IrisScript.Tests.LanguageService.LanguageServiceFixtures;

namespace IrisScript.Tests.LanguageService;

/// <summary>
/// Holds the syntax model of a language file to the compiler's reading of it: a line that is a string for the compiler is a
/// string line here, so the index of every later string agrees.
/// </summary>
[TestClass]
[TestCategory("Fast")]
public sealed class IrisScriptLanguageSyntaxTests
{
	// The compiler stores a line of spaces or tabs as a string and skips a line that is empty or starts with a semicolon.
	[TestMethod]
	[DataRow("[Strings]\nA\n   \nB\n\t\n; comment\n\nC\n[PSXStrings]\n \nD\n[PCStrings]\nE\n")]
	[DataRow("[Strings]\n\n\n    \n\t \t\nA\n")]
	[DataRow("; head\n   \n[Strings]\nA\n[PCStrings]\n  \nB\n[ExtraNG]\n5: Five\n")]
	public void ClassicStrings_AreTheCompilersStrings_PerSection(string text)
	{
		var run = new CompilationRun(conciseLogging: true);
		DiagnosticSink diagnostics = run.Diagnostics;
		LanguageData? data = new LanguageParser(run.Logger, diagnostics, run.Gate).Parse("Test.txt", text);

		Assert.IsNotNull(data, string.Join("\n", diagnostics.Recorded.Select(diagnostic => diagnostic.Message)));

		var document = IrisScriptDocument.Parse(text, IrisScriptDocumentKind.Language);

		int Count(ScriptSectionKind kind) =>
			document.Lines.Count(line => line.Kind == SyntaxLineKind.Text && document.SectionOf(line)?.Kind == kind);

		Assert.AreEqual(data.TotalSectionStrings, Count(ScriptSectionKind.Strings));
		Assert.AreEqual(data.TotalPsxStrings, Count(ScriptSectionKind.PsxStrings));
		Assert.AreEqual(data.TotalPcStrings, Count(ScriptSectionKind.PcStrings));
	}

	[TestMethod]
	public void BlankLineUnderAClassicHeader_IsAnEmptyString_WithoutAToken()
	{
		var document = IrisScriptDocument.Parse("[Strings]\r\nA\r\n   \r\n\r\nB\r\n", IrisScriptDocumentKind.Language);

		Assert.AreSequenceEqual(["SectionHeader 0:0 '[Strings]'", "Text 1:0 'A'", "Text 4:0 'B'"], Describe(document));
		Assert.AreSequenceEqual(["[Strings]", "A", string.Empty, "B"], document.Lines.Select(line => line.Arguments.FirstOrDefault()?.Text ?? line.Name));

		SyntaxLine blank = document.Lines[2];

		Assert.AreEqual(SyntaxLineKind.Text, blank.Kind);
		Assert.AreEqual("2:0-2:3", Describe(blank.Range));
		Assert.AreEqual("2:3-2:3", Describe(blank.Arguments.Single().Range));
		Assert.AreEqual(0, blank.SectionIndex);
	}

	[TestMethod]
	public void BlankLineAboveTheFirstHeader_AndAfterTheEndMark_IsNoString()
	{
		var document = IrisScriptDocument.Parse(
			"   \r\n[ExtraNG]\r\n5: Five\r\n  \r\nTHE LAST STRING ENTRY\r\n   \r\n",
			IrisScriptDocumentKind.Language
		);

		Assert.AreSequenceEqual(
			[SyntaxLineKind.SectionHeader, SyntaxLineKind.Text, SyntaxLineKind.Text],
			document.Lines.Select(line => line.Kind)
		);
	}

	// The compiler trims spaces alone in [ExtraNG], so an indented semicolon with a tab is no comment there, and the line fails.
	[TestMethod]
	public void ExtraNg_TrimsSpacesOnly_AsTheCompilerDoes()
	{
		var document = IrisScriptDocument.Parse(
			"[ExtraNG]\r\n  ; spaces only\r\n\t; with a tab\r\n\t\r\n7: Seven\r\n",
			IrisScriptDocumentKind.Language
		);

		Assert.AreSequenceEqual(
			["SectionHeader 0:0 '[ExtraNG]'", "Comment 1:2 '; spaces only'", "Unknown 2:1 '; with a tab'", "Number 4:0 '7'", "Text 4:3 'Seven'"],
			Describe(document)
		);

		Assert.AreSequenceEqual(
			[SyntaxLineKind.SectionHeader, SyntaxLineKind.Text, SyntaxLineKind.Text, SyntaxLineKind.Text],
			document.Lines.Select(line => line.Kind)
		);

		// The compiler fails the line with a tab and the line with a tab before a semicolon alike, as a line without an index.
		Assert.AreSequenceEqual([0, 0, 2], document.Lines.Skip(1).Select(line => line.Arguments.Count));
	}
}
