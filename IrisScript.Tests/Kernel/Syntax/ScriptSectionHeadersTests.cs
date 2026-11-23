using IrisScript.Kernel.Syntax;

namespace IrisScript.Tests.Kernel.Syntax;

[TestClass]
[TestCategory("Fast")]
public sealed class ScriptSectionHeadersTests
{
	[TestMethod]
	public void Of_GivesEverySectionTypeButNoneItsHeader()
	{
		string[] headers = [.. Enum.GetValues<ScriptSectionType>().Where(type => type != ScriptSectionType.None).Select(ScriptSectionHeaders.Of)];

		Assert.AreEqual(headers.Length, headers.Distinct(StringComparer.OrdinalIgnoreCase).Count());
		Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => ScriptSectionHeaders.Of(ScriptSectionType.None));
	}

	[TestMethod]
	public void FindAndFindLanguage_ReadEachHeaderWholeAndWithoutRegardToCase()
	{
		foreach (ScriptSectionType type in ScriptSectionHeaders.ScriptSections)
		{
			Assert.AreEqual(type, ScriptSectionHeaders.Find(ScriptSectionHeaders.Of(type).ToUpperInvariant()));
			Assert.AreEqual(type, ScriptSectionHeaders.Find(ScriptSectionHeaders.Of(type).ToLowerInvariant()));
			Assert.AreEqual(ScriptSectionType.None, ScriptSectionHeaders.FindLanguage(ScriptSectionHeaders.Of(type)));
			Assert.AreEqual(ScriptSectionType.None, ScriptSectionHeaders.Find(" " + ScriptSectionHeaders.Of(type)));
		}

		foreach (ScriptSectionType type in ScriptSectionHeaders.LanguageSections)
		{
			Assert.AreEqual(type, ScriptSectionHeaders.FindLanguage(ScriptSectionHeaders.Of(type).ToUpperInvariant()));
			Assert.AreEqual(type, ScriptSectionHeaders.FindLanguage(ScriptSectionHeaders.Of(type).ToLowerInvariant()));
			Assert.AreEqual(ScriptSectionType.None, ScriptSectionHeaders.Find(ScriptSectionHeaders.Of(type)));
			Assert.AreEqual(ScriptSectionType.None, ScriptSectionHeaders.FindLanguage(ScriptSectionHeaders.Of(type) + " ; c"));
		}
	}

	[TestMethod]
	public void EverySectionType_BelongsToExactlyOneKindOfFile()
	{
		ScriptSectionType[] listed = [.. ScriptSectionHeaders.ScriptSections, .. ScriptSectionHeaders.LanguageSections];

		Assert.AreSequenceEqual(Enum.GetValues<ScriptSectionType>().Where(type => type != ScriptSectionType.None).Order(), listed.Order());
	}

	[TestMethod]
	[DataRow("Strings", 0)]
	[DataRow("PsxStrings", 1)]
	[DataRow("PcStrings", 2)]
	[DataRow("ExtraNg", -1)]
	[DataRow("Level", -1)]
	[DataRow("None", -1)]
	public void StringTableIndex_IsThePositionAmongTheClassicTables(string typeName, int expected) =>
		Assert.AreEqual(expected, ScriptSectionHeaders.StringTableIndex(Enum.Parse<ScriptSectionType>(typeName)));
}
