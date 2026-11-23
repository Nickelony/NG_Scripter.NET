using IrisScript.LanguageService;
using IrisScript.Tests.Support;

namespace IrisScript.Tests.LanguageService;

/// <summary>Pins what the reference reads from <c>scripter_constants.txt</c>, the only source of those facts.</summary>
[TestClass]
public sealed class IrisScriptReferenceTests
{
	private static IrisScriptReference Reference { get; } =
		IrisScriptReference.Load(Path.Combine(AppContext.BaseDirectory, "scripter_constants.txt"), IrisScriptDialect.Trng);

	[TestMethod]
	[TestCategory("Fast")]
	public void ShippedConstantsFile_ReadsWithoutADiagnostic()
	{
		DiagnosticAssert.NoDiagnostics(Reference.Diagnostics);
		Assert.HasCount(1043, Reference.Constants);
		Assert.HasCount(61, Reference.EnemyDamages);
		Assert.HasCount(85, Reference.Scancodes);
		Assert.HasCount(164, Reference.Placeholders);
	}

	// These names were missing from the copy TombIDE kept, so completion lacked constants that a compile accepts.
	[TestMethod]
	[TestCategory("Fast")]
	[DataRow("EXTRA_DONT_CHANGE_AI_ON_SHOT")]
	[DataRow("CUST_INIT_FLIP_MESH")]
	[DataRow("CUST_TEXT_ON_FIXED_CAMERA")]
	[DataRow("TCMD_TIMER_FIELD")]
	[DataRow("GT_PICKED_UP_ITEM")]
	[DataRow("PARAM_SCALE_MOV_ITEM")]
	[DataRow("PARAM_TRANSFORMER")]
	[DataRow("TRANF_CROSS_FADE")]
	[DataRow("TRANF_SCALE_FROM")]
	[DataRow("TRANF_SCALE_TO")]
	[DataRow("TRANF_SCALE_TARGET")]
	[DataRow("FCOMB_EQUIP")]
	[DataRow("FCOMB_USE")]
	[DataRow("FCOMB_COMBINE")]
	[DataRow("FCOMB_SEPARATE")]
	public void Constant_ThatTheCompilerKnows_IsInTheReference(string name)
	{
		Assert.IsTrue(Reference.TryGetConstant(name, out _), name);
	}

	// TombIDE's copy wrote '.' as the decimal value of both, which a reader of the hexadecimal $40000000 never gives.
	[TestMethod]
	[TestCategory("Fast")]
	[DataRow("GTD_IGNORE_HEIGHT")]
	[DataRow("MPS_DISABLE")]
	public void Constant_WithAHexadecimalValue_ReadsItsValue(string name)
	{
		Assert.IsTrue(Reference.TryGetConstant(name, out ReferenceConstant? constant));
		Assert.AreEqual(0x40000000, constant.Value);
	}

	[TestMethod]
	[TestCategory("Fast")]
	public void ConstantRemark_ReadsEachGreaterThanSignAsALineBreak()
	{
		Assert.IsTrue(Reference.TryGetConstant("DEMF_MUTE_TRACK", out ReferenceConstant? constant));

		Assert.AreEqual(
			"Used in Demo script command.\nYou can silent the audio tracks while the demo is playing with this flipeffect.\nThis flag doesn't affect the sound effects.",
			constant.Description
		);
	}

	[TestMethod]
	[TestCategory("Fast")]
	public void ConstantWithoutARemark_HasNoDescription()
	{
		Assert.IsTrue(Reference.TryGetConstant("CL_WHITE", out ReferenceConstant? constant));
		Assert.AreEqual(new ReferenceConstant("CL_WHITE", 2, description: null), constant);
	}

	[TestMethod]
	[TestCategory("Fast")]
	public void EnemyDamage_ReadsEveryArgumentOfAnEnemy()
	{
		EnemyDamage horseman = Reference.EnemyDamages.Single(enemy => enemy.Name == "HORSEMAN");

		Assert.AreEqual(53, horseman.Slot);

		Assert.AreSequenceEqual(
			[
				new EnemyDamageArgument(1, "-128", "+127", "10", note: null),
				new EnemyDamageArgument(2, "-128", "+127", "20", note: null),
				new EnemyDamageArgument(3, "-1000", "+1000", "150", note: null),
			],
			horseman.Arguments
		);
	}

	[TestMethod]
	[TestCategory("Fast")]
	[DataRow("JEEP", "-1000 to +1000 (Default: 150) <Collision shock>")]
	[DataRow("WRAITH1", "-1000 to +1000 (Default: <Formula> ExtraFlame=ENABLED)")]
	[DataRow("HYDRA", "0 to +1000 (Default: 120) <Hydra hits with its beak>")]
	public void EnemyDamageArgument_FormatsAsTheCatalogShowsIt(string enemy, string expected)
	{
		Assert.AreEqual(expected, Reference.EnemyDamages.Single(entry => entry.Name == enemy).Arguments[0].ToString());
	}

	[TestMethod]
	[TestCategory("Fast")]
	public void ScancodesAndPlaceholders_KeepTheirFileOrder()
	{
		Assert.AreEqual(new ReferenceScancode(1, "ESCAPE"), Reference.Scancodes[0]);
		Assert.AreEqual(new ReferenceScancode(88, "F12"), Reference.Scancodes[^1]);
		Assert.AreEqual(new ReferencePlaceholder("0020", "Text1"), Reference.Placeholders[0]);
		Assert.AreEqual(new ReferencePlaceholder("017F", "Store Byte P4"), Reference.Placeholders[^1]);
	}

	[TestMethod]
	[TestCategory("Fast")]
	public void CryptPersonalKey_IsAnNgCommandOfTheOptions()
	{
		Assert.IsTrue(Reference.TryGetCommand("CryptPersonalKey=", out ReferenceCommand? command));
		Assert.AreEqual(ReferenceCommandKind.Ng, command.Kind);
		Assert.AreEqual("Options", command.Syntaxes.Single().Section);
		Assert.StartsWith("Syntax: CryptPersonalKey=YourKey", command.Description);
	}

	// FMV= is the TR4 gameflow command CMD_FMV (0x80) in [Level], and the extension of the movies in the extension sections.
	[TestMethod]
	[TestCategory("Fast")]
	public void Fmv_IsOneClassicCommandWithASyntaxForEachOfItsSections()
	{
		Assert.IsTrue(Reference.TryGetCommand("FMV", out ReferenceCommand? command));
		Assert.AreEqual(ReferenceCommandKind.Classic, command.Kind);
		Assert.AreSequenceEqual(["Level", "PCExtensions", "PSXExtensions"], command.Syntaxes.Select(syntax => syntax.Section));
	}

	// The datasets keep what the help wrote, and these classic commands, which the compiler accepts, have no help text. Whether any of
	// them does nothing in script.exe is a fact only the owner has, so the commands stay and the list is pinned until then.
	[TestMethod]
	[TestCategory("Fast")]
	public void ClassicCommandsWithoutHelpText_AreTheKnownSeven()
	{
		string[] withoutHelp =
		[
			.. Reference
				.Commands.Where(command => command.Kind == ReferenceCommandKind.Classic && string.IsNullOrEmpty(command.Description))
				.Select(command => command.Name)
				.Order(StringComparer.Ordinal),
		];

		Assert.AreSequenceEqual(new[] { "Cut", "File", "Layer2", "NoLevel", "Pulse", "Security", "StarField" }, withoutHelp);
	}

	[TestMethod]
	[TestCategory("Fast")]
	public void Names_ThatAreNoConstantsOfTheCompiler_AreAbsent()
	{
		Assert.IsFalse(Reference.TryGetConstant("TRUE", out _));
		Assert.IsFalse(Reference.TryGetConstant("FALSE", out _));
	}

	[TestMethod]
	[TestCategory("IO")]
	public void MissingConstantsFile_LeavesItsFactsEmptyWithAnError()
	{
		string path = Path.Combine(TestWorkspace.TempRoot, "missing-" + Guid.NewGuid().ToString("N"), "scripter_constants.txt");

		var reference = IrisScriptReference.Load(path, IrisScriptDialect.Trng);

		CompilerDiagnostic error = reference.Diagnostics.Single();

		Assert.IsTrue(error.IsError);
		Assert.StartsWith("Constants file was not found: ", error.Message);
		Assert.IsNull(error.Exception);
		Assert.IsEmpty(reference.Constants);
		Assert.HasCount(98, reference.Commands);
	}

	[TestMethod]
	[TestCategory("Fast")]
	public void Command_IsFoundWithoutRegardToCaseWithOrWithoutItsEquals()
	{
		Assert.IsTrue(Reference.TryGetCommand("addeffect=", out ReferenceCommand? command));
		Assert.AreEqual("AddEffect", command.Name);
		Assert.IsTrue(Reference.TryGetCommand("#include", out _));
		Assert.IsFalse(Reference.TryGetCommand("Unknown", out _));
	}

	// The service skips a malformed line of the constants file with a warning of its own, which no compile reports and which takes a
	// code of the service's group, one for each kind of line.
	[TestMethod]
	[TestCategory("IO")]
	public void SkippedLines_OfTheConstantsFile_TakeTheServicesOwnCodes()
	{
		string path = Path.Combine(TestWorkspace.TempRoot, "skipped-" + Guid.NewGuid().ToString("N"), "scripter_constants.txt");
		string[] lines =
		[
			"<START_DAMAGE_ENEMY>",
			"not an enemy line",
			"<END>",
			"<START_SCANCODES>",
			"no pair here",
			"<END>",
			"<START_PLACEFOLDERS>",
			"ZZ:not four digits",
			"<END>",
		];

		var overlay = new VirtualFileSystem(new Dictionary<string, string> { [path] = string.Join("\r\n", lines) + "\r\n" });

		var reference = IrisScriptReference.Load(path, IrisScriptDialect.Trng, overlay);

		string[] expected =
		[
			$"{DiagnosticIds.EnemyDamageLineSkipped} 2 The enemy damage line 'not an enemy line' is skipped, because it does not read SLOT: NAME ArgN: Range=[MIN / MAX] Default=VALUE",
			$"{DiagnosticIds.ScancodeLineSkipped} 5 The scancode line 'no pair here' is skipped, because it does not read VALUE:KEY",
			$"{DiagnosticIds.PlaceholderLineSkipped} 8 The placeholder line 'ZZ:not four digits' is skipped, because it does not read XXXX:TEXT",
		];

		string[] actual = [.. reference.Diagnostics.Select(diagnostic => $"{diagnostic.Code} {diagnostic.LineNumber} {diagnostic.Message}")];

		Assert.AreSequenceEqual(expected, actual);
		Assert.IsTrue(reference.Diagnostics.All(diagnostic => diagnostic.IsWarning && diagnostic.SourceFile == Path.GetFullPath(path)));
	}
}
