using IrisScript.Kernel.Syntax;

namespace IrisScript.Tests.Kernel.Syntax;

[TestClass]
[TestCategory("Fast")]
public sealed class LanguageFileLinesTests
{
	[TestMethod]
	[DataRow("", true)]
	[DataRow("; comment", true)]
	[DataRow(";", true)]
	[DataRow(" ; indented", false)]
	[DataRow("\t;", false)]
	[DataRow("text", false)]
	[DataRow(" ", false)]
	public void IsSkippedClassicLine_IsAnEmptyLineOrOneThatStartsWithASemicolon(string line, bool expected) =>
		Assert.AreEqual(expected, LanguageFileLines.IsSkippedClassicLine(line));

	[TestMethod]
	public void IsEndMark_MatchesWithoutRegardToCase()
	{
		Assert.IsTrue(LanguageFileLines.IsEndMark("THE LAST STRING ENTRY"));
		Assert.IsTrue(LanguageFileLines.IsEndMark("the last string entry"));
		Assert.IsFalse(LanguageFileLines.IsEndMark("THE LAST STRING ENTRY "));
		Assert.IsFalse(LanguageFileLines.IsEndMark("THE LAST STRING"));
	}

	[TestMethod]
	[DataRow("", "Skipped")]
	[DataRow("    ", "Skipped")]
	[DataRow("  ; note", "Skipped")]
	[DataRow("\t; note", "Malformed")]
	[DataRow("\t", "Malformed")]
	[DataRow("  the last string entry  ", "EndMark")]
	[DataRow("\tTHE LAST STRING ENTRY", "Malformed")]
	[DataRow(" [Strings] ", "Header")]
	[DataRow("[extrang]", "Header")]
	[DataRow("5: Five", "Entry")]
	[DataRow("no colon here", "Malformed")]
	public void ReadExtraNg_TellsWhatTheLineIs_TrimmingSpacesAlone(string line, string expected) =>
		Assert.AreEqual(Enum.Parse<LanguageFileLines.ExtraNgLineKind>(expected), LanguageFileLines.ReadExtraNg(line).Kind, line);

	[TestMethod]
	public void ReadExtraNg_GivesThePositionsOfTheIndexAndTheText()
	{
		const string line = "  12 : a: b  ";

		LanguageFileLines.ExtraNgLine read = LanguageFileLines.ReadExtraNg(line);

		Assert.AreEqual(LanguageFileLines.ExtraNgLineKind.Entry, read.Kind);
		Assert.AreEqual("12", line[read.Start..read.IndexEnd]);
		Assert.AreEqual(5, read.Colon);
		Assert.AreEqual("a: b", line[read.TextStart..read.End]);
	}

	// A tab is content in [ExtraNG], so it stays in the index and the text, as the compiler's Trim(' ') leaves it.
	[TestMethod]
	public void ReadExtraNg_KeepsATabInTheIndexAndTheText()
	{
		const string line = "\t5:\ttext\t";

		LanguageFileLines.ExtraNgLine read = LanguageFileLines.ReadExtraNg(line);

		Assert.AreEqual("\t5", line[read.Start..read.IndexEnd]);
		Assert.AreEqual("\ttext\t", line[read.TextStart..read.End]);
	}

	[TestMethod]
	public void ReadExtraNg_ReadsAHeaderInsideTheSectionAsAHeader()
	{
		Assert.AreEqual(ScriptSectionType.Strings, LanguageFileLines.ReadExtraNg("[Strings]").Header);
		Assert.AreEqual(ScriptSectionType.ExtraNg, LanguageFileLines.ReadExtraNg(" [ExtraNG]").Header);
	}

	[TestMethod]
	[DataRow("TAG: text", 4)]
	[DataRow(": text", 1)]
	[DataRow("a b: text", -1)]
	[DataRow("text", -1)]
	[DataRow("lowercase:x", 10)]
	public void FindTagEnd_IsTheIndexAfterTheColonOfAWordWithoutSpaces(string text, int expected) =>
		Assert.AreEqual(expected, LanguageFileLines.FindTagEnd(text));
}
