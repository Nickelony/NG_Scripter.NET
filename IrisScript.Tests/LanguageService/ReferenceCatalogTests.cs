using IrisScript.Kernel.Runtime;
using IrisScript.LanguageService;
using IrisScript.LanguageService.Catalog;
using IrisScript.LanguageService.Reference;
using static IrisScript.Tests.LanguageService.LanguageServiceFixtures;

namespace IrisScript.Tests.LanguageService;

[TestClass]
[TestCategory("Fast")]
public sealed class ReferenceCatalogTests
{
	private static readonly IrisScriptEnvironment s_environment = CreateEnvironment();

	[TestMethod]
	public void Catalogs_OfEachDialect_KeepTheWinFormsOrder()
	{
		Assert.AreSequenceEqual(
			[
				"Mnemonic Constants",
				"Enemy Damage Values",
				"Keyboard Scancodes",
				"OCB List",
				"Old Commands List",
				"New Commands List",
				"Sound (SFX) Indices",
				"Moveable Slot Indices",
				"Static Object Indices",
				"Variable Placeholders",
			],
			new IrisScriptLanguageService().GetCatalogs(s_environment).Select(catalog => catalog.Title)
		);

		Assert.AreSequenceEqual(
			["OCB List", "Old Commands List", "Sound (SFX) Indices", "Moveable Slot Indices", "Static Object Indices"],
			new IrisScriptLanguageService(IrisScriptDialect.Tr4).GetCatalogs(s_environment).Select(catalog => catalog.Title)
		);
	}

	// A catalog is shown by every dialect whose features it needs, so a new dialect needs no entry of catalogs.json.
	[TestMethod]
	[DataRow(IrisScriptDialect.Tr4)]
	[DataRow(IrisScriptDialect.Tr5)]
	[DataRow(IrisScriptDialect.Trng)]
	public void Catalogs_OfADialect_AreThoseItsFeaturesAllow(IrisScriptDialect dialect)
	{
		bool hasNgLayer = DialectProfile.For(dialect).Supports(DialectFeature.NgCommands);

		string[] expected = [.. ReferenceDataReader.Shared.Catalogs.Where(info => hasNgLayer || !info.NeedsNgLayer).Select(info => info.Title)];

		Assert.IsNotEmpty(expected);
		Assert.AreSequenceEqual(expected, new IrisScriptLanguageService(dialect).GetCatalogs(s_environment).Select(catalog => catalog.Title));
	}

	// The rows are built by column identity in code and ordered by catalogs.json, so each side must fill what the other names.
	[TestMethod]
	public void EveryColumn_IsFilledByItsRows_AndTheRowsFillNoOtherColumn()
	{
		var findings = new List<string>();

		foreach (CatalogInfo info in ReferenceDataReader.Shared.Catalogs)
		{
			HashSet<string> filled = [.. CatalogBuilder.RowsOf(info.Id, s_environment, DialectProfile.Trng).SelectMany(row => row.Values.Keys)];
			string[] columns = [.. info.Columns.Select(column => column.Id)];

			findings.AddRange(columns.Except(filled).Select(column => $"{info.Id}: no row fills {column}"));
			findings.AddRange(filled.Except(columns).Select(column => $"{info.Id}: the rows fill {column}, which catalogs.json lacks"));

			if (!columns.Contains(info.CopyColumnId))
				findings.Add($"{info.Id}: the copy column {info.CopyColumnId} is no column");

			if (info.Columns.Count(column => column.Kind == ReferenceCatalogColumnKind.Identity) != 1)
				findings.Add($"{info.Id}: a catalog has one identity column");
		}

		Assert.IsEmpty(findings, string.Join("\n", findings));
	}

	[TestMethod]
	public void MnemonicConstants_HoldTheConstantsFileThenThePluginConstants()
	{
		ReferenceCatalog catalog = Catalog("mnemonicConstants");

		Assert.HasCount(1043 + 2, catalog.Rows);
		Assert.AreSequenceEqual(["1", "$0001", "ENABLED"], catalog.Rows[0].Values);
		Assert.IsNull(catalog.Rows[0].Description);
		Assert.AreSequenceEqual(["5", "$0005", "PTEST_ONE"], catalog.Rows[^2].Values);
		Assert.AreEqual("First line\nSecond line", catalog.Rows[^2].Description);
	}

	[TestMethod]
	[DataRow(1, "$0001")]
	[DataRow(-1, "$FFFF")]
	[DataRow(0x40000000, "$40000000")]
	[DataRow(-40000, "$FFFF63C0")]
	public void Hexadecimal_WritesTheWinFormsForm(int value, string expected)
	{
		Assert.AreEqual(expected, CatalogBuilder.Hexadecimal(value));
	}

	[TestMethod]
	public void CommandLists_NameSectionsAndCommandsAsWritten()
	{
		ReferenceCatalog old = Catalog("oldCommandsList");
		ReferenceCatalog added = Catalog("newCommandsList");

		Assert.AreSequenceEqual(["[Language]", "[Level]", "[Options]"], old.Rows.Take(3).Select(row => row.Values[0]));
		Assert.AreEqual("Unknown", old.Rows[^1].Values[0]);
		Assert.Contains("FMV=", old.Rows.Select(row => row.Values[0]));
		Assert.AreSequenceEqual(["#DEFINE", "#FIRST_ID", "#INCLUDE", "AddEffect="], added.Rows.Take(4).Select(row => row.Values[0]));
		Assert.Contains("CryptPersonalKey=", added.Rows.Select(row => row.Values[0]));
	}

	[TestMethod]
	public void SlotCatalogs_ListTheProjectsObjectsH_OrTheStockOneWithoutIt()
	{
		Assert.HasCount(4, Catalog("moveableSlotIndices").Rows);
		Assert.HasCount(492, Catalog("moveableSlotIndices", CreateEnvironment(objectsH: null)).Rows);
		Assert.HasCount(161, Catalog("staticObjectIndices", CreateEnvironment(objectsH: null)).Rows);
		Assert.AreSequenceEqual(["0", "$0000", "LARA"], Catalog("moveableSlotIndices").Rows[0].Values);
	}

	[TestMethod]
	public void EnemyDamage_LeavesTheArgumentsAnEnemyLacksEmpty()
	{
		Assert.AreSequenceEqual(
			["35", "SKELETON", "-128 to +127 (Default: 80)", string.Empty, string.Empty],
			Catalog("enemyDamageValues").Rows[1].Values
		);
	}

	[TestMethod]
	public void Placeholders_ReadAsAScriptWritesThem()
	{
		Assert.AreSequenceEqual(["#0020", "Text1"], Catalog("variablePlaceholders").Rows[0].Values);
	}

	private static ReferenceCatalog Catalog(string id, IrisScriptEnvironment? environment = null) =>
		new IrisScriptLanguageService().GetCatalogs(environment ?? s_environment).Single(catalog => catalog.Id == id);
}
