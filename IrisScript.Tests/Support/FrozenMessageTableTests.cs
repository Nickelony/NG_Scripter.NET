namespace IrisScript.Tests.Support;

[TestClass]
[TestCategory("Fast")]
public sealed class FrozenMessageTableTests
{
	// These pairs are the stable contract a host filters by, and each stands for a family that a hole could confuse.
	[TestMethod]
	[DataRow("Unknown command for [Level] section: Layr2=; correct its name or remove the line", "IRIS3040")]
	[DataRow("Syntax error: missing command, because the line has no '=' character", "IRIS3023")]
	[DataRow("The include file was not found: Levels.txt", "IRIS3038")]
	[DataRow("Replace IGNORE with the _ discard", "IRIS5009")]
	[DataRow("Missing language file: French.txt", "IRIS4016")]
	[DataRow("Objects.h was not found: C:/TRLE/Objects.h", "IRIS2006")]
	[DataRow("Cannot find level name in language file: Ruins", "IRIS6025")]
	[DataRow("Argument 2 of Snow= is invalid: FOO is neither a number nor a known name", "IRIS9001")]
	[DataRow("Argument 1 of Horizon= is invalid: MAYBE is neither ENABLED nor DISABLED", "IRIS9010")]
	[DataRow("Engine folder was not found: C:/TRLE", "IRIS1005")]
	[DataRow("Could not delete Script.dat: access denied", "IRIS7003")]
	[DataRow("Could not delete Script.dat.bak after publishing the outputs: access denied; delete it", "IRIS7008")]
	[DataRow("Could not delete temporary file Script.tmp: access denied", "IRIS7009")]
	[DataRow("The ImportFile= mode 5 lies outside 0 to 2; write 0, IMPORT_MEMORY or IMPORT_TEMPORARY", "IRIS3006")]
	[DataRow("The ImportFile= ID 70000 lies outside -32768 to 65535, the values its word holds", "IRIS3012")]
	public void Find_GivesTheFrozenCodeOfAMessage(string message, string code)
	{
		Assert.AreEqual(code, FrozenMessageTable.Find(message));
	}

	[TestMethod]
	public void Find_GivesNoCodeToAMessageNoRowNames()
	{
		Assert.IsNull(FrozenMessageTable.Find("A message that a later compiler writes"));
	}

	[TestMethod]
	public void Mismatches_ReportsAValidCodeThatIsNotTheFrozenOne_AndSkipsTheServicesCodesAndUnknownMessages()
	{
		CompilerDiagnostic[] diagnostics =
		[
			Make(DiagnosticIds.ArgumentOutOfRange, "Argument 1 of Snow= is invalid: X"),
			Make(DiagnosticIds.ArgumentInvalid, "Argument 1 of Snow= is invalid: X"),
			Make(DiagnosticIds.EnemyDamageLineSkipped, "The enemy damage line 'x' is skipped"),
			Make(DiagnosticIds.ArgumentInvalid, "A message that a later compiler writes"),
		];

		string[] expected = ["IRIS9007 should be IRIS9001: Argument 1 of Snow= is invalid: X"];

		Assert.AreSequenceEqual(expected, FrozenMessageTable.Mismatches(diagnostics).ToArray());
	}

	// A newer code is no business of the oracle, even when a broad row matches its message: this message reads as IRIS3012.
	[TestMethod]
	public void Mismatches_SkipsACodeThatIsNotFrozen_EvenWhenABroadRowMatchesItsMessage()
	{
		const string message = "The ImportFile= path 'x' names a folder";

		Assert.AreEqual("IRIS3012", FrozenMessageTable.Find(message));
		Assert.IsEmpty(FrozenMessageTable.Mismatches([Make("IRIS3045", message)]).ToArray());
	}

	private static CompilerDiagnostic Make(string code, string message) =>
		new()
		{
			Code = code,
			Message = message,
			Severity = DiagnosticSeverity.Error,
		};
}
