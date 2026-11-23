using IrisScript.LanguageService.Reference;

namespace IrisScript.Tests.LanguageService;

/// <summary>Pins how an overlay merges into the base docs: what it removes, changes and adds, and the order of the result.</summary>
[TestClass]
[TestCategory("Fast")]
public sealed class CommandDocsMergeTests
{
	private static readonly CommandDocsReader.SyntaxEntry s_levelSyntax = new("Level", "Fog= {R}", null);

	private static readonly CommandDocsReader.CommandsFile s_base = new(
		Sections: [new("Level", "script", "The level."), new("Strings", "language", null)],
		Commands:
		[
			new("Fog", "classic", [s_levelSyntax], "Sets the fog.", null),
			new("Key", "classic", [new("Level", "Key= {1-12}", null)], "Sets a key.", null),
			new("Weather", "classic", [new("Level", "Weather= ENABLED", null)], null, null),
		],
		Topics: [new("Unknown", "classic", "Unclear commands.")]
	);

	private static string[] Names(CommandDocsReader.CommandsFile file) => [.. file.Commands.Select(command => command.Name)];

	[TestMethod]
	public void Merge_WithoutAnOverlay_IsTheBase() => Assert.AreSame(s_base, CommandDocsReader.Merge(s_base, overlay: null));

	[TestMethod]
	public void Merge_RemovesTheListedCommands_AndChangesOnlyTheFieldsAnEntryStates()
	{
		var overlay = new CommandDocsReader.CommandOverlay(
			Removed: ["weather"],
			Sections: null,
			Commands: [new("Key", Kind: null, Syntaxes: [new("Level", "Key= {1-8}", null)], Description: null, Subcommands: null)],
			Topics: null
		);

		CommandDocsReader.CommandsFile merged = CommandDocsReader.Merge(s_base, overlay);
		CommandDocsReader.CommandEntry key = merged.Commands.Single(command => command.Name == "Key");

		Assert.AreSequenceEqual(new[] { "Fog", "Key" }, Names(merged));
		Assert.AreEqual("Key= {1-8}", key.Syntaxes?.Single().Text);
		Assert.AreEqual("classic", key.Kind);
		Assert.AreEqual("Sets a key.", key.Description);
	}

	[TestMethod]
	public void Merge_AddsWhatTheBaseLacks_ClassicFirstEachKindInNameOrder_AndTheSectionsAndTopicsAfterTheBase()
	{
		var overlay = new CommandDocsReader.CommandOverlay(
			Removed: null,
			Sections: [new("ExtraNG", "language", null)],
			Commands:
			[
				new("#INCLUDE", "directive", [new(null, "#INCLUDE", null)], null, null),
				new("AddEffect", "ng", [new("Level", "AddEffect=", null)], null, null),
				new("Aardvark", "classic", [new("Level", "Aardvark=", null)], null, null),
			],
			Topics: [new("Extra", "ng", "More.")]
		);

		CommandDocsReader.CommandsFile merged = CommandDocsReader.Merge(s_base, overlay);

		Assert.AreSequenceEqual(new[] { "Aardvark", "Fog", "Key", "Weather", "AddEffect", "#INCLUDE" }, Names(merged));
		Assert.AreSequenceEqual(new[] { "Level", "Strings", "ExtraNG" }, merged.Sections.Select(section => section.Name));
		Assert.AreSequenceEqual(new[] { "Unknown", "Extra" }, merged.Topics.Select(topic => topic.Name));
	}

	[TestMethod]
	public void Merge_AnOverlaySectionOfTheBaseName_ReplacesItInPlace()
	{
		var overlay = new CommandDocsReader.CommandOverlay(null, [new("Level", "script", "The level of this dialect.")], null, null);

		CommandDocsReader.CommandsFile merged = CommandDocsReader.Merge(s_base, overlay);

		Assert.AreSequenceEqual(new[] { "Level", "Strings" }, merged.Sections.Select(section => section.Name));
		Assert.AreEqual("The level of this dialect.", merged.Sections[0].Description);
	}

	[TestMethod]
	public void Merge_RemovingACommandTheBaseLacks_Fails()
	{
		var overlay = new CommandDocsReader.CommandOverlay(Removed: ["Nowhere"], Sections: null, Commands: null, Topics: null);

		InvalidOperationException failure = Assert.ThrowsExactly<InvalidOperationException>(() => CommandDocsReader.Merge(s_base, overlay));

		Assert.Contains("Nowhere", failure.Message);
	}

	[TestMethod]
	public void Merge_AddingACommandWithoutItsKindAndSyntaxes_Fails()
	{
		var overlay = new CommandDocsReader.CommandOverlay(
			Removed: null,
			Sections: null,
			Commands: [new("Office", Kind: null, Syntaxes: null, Description: "Only a description.", Subcommands: null)],
			Topics: null
		);

		InvalidOperationException failure = Assert.ThrowsExactly<InvalidOperationException>(() => CommandDocsReader.Merge(s_base, overlay));

		Assert.Contains("Office", failure.Message);
	}
	// A command with three syntaxes, one of which has two parameters, and two subcommands: the parts that an overlay changes one by one.
	private static readonly CommandDocsReader.CommandsFile s_parts = new(
		Sections: [],
		Commands:
		[
			new(
				"Cut",
				"classic",
				[
					new("Level", "Cut= {0-31}, {NAME}", [new("{0-31}", null, false), new("{NAME}", null, false)]),
					new("PCExtensions", "Cut= .TR4", [new(".TR4", null, false)]),
					new("PSXExtensions", "Cut= .CUT", [new(".CUT", null, false)]),
				],
				"Plays a cut-scene.",
				[new("ONE", "One", null), new("TWO", "Two", null)]
			),
		],
		Topics: []
	);

	private static CommandDocsReader.CommandEntry MergedCut(CommandDocsReader.SyntaxEntry[]? syntaxes = null, CommandDocsReader.SubcommandEntry[]? subcommands = null)
	{
		var overlay = new CommandDocsReader.CommandOverlay(null, null, [new("Cut", Kind: null, syntaxes, Description: null, subcommands)], null);

		return CommandDocsReader.Merge(s_parts, overlay).Commands.Single();
	}

	[TestMethod]
	public void Merge_ASyntaxOfOneSection_ReplacesThatSectionsSyntaxAlone()
	{
		CommandDocsReader.CommandEntry cut = MergedCut(syntaxes: [new("Level", "Cut= {0-44}, {NAME}", [new("{0-44}", null, false), new("{NAME}", null, false)])]);

		Assert.AreSequenceEqual(new[] { "Level", "PCExtensions", "PSXExtensions" }, cut.Syntaxes!.Select(syntax => syntax.Section));
		Assert.AreEqual("Cut= {0-44}, {NAME}", cut.Syntaxes![0].Text);
		Assert.AreEqual("Cut= .TR4", cut.Syntaxes![1].Text);
		Assert.AreEqual("Cut= .CUT", cut.Syntaxes![2].Text);
		Assert.AreEqual("Plays a cut-scene.", cut.Description);
	}

	[TestMethod]
	public void Merge_AParameterWithAnIndex_ReplacesThatParameterAlone()
	{
		CommandDocsReader.CommandEntry cut = MergedCut(syntaxes: [new("Level", "Cut= {0-44}, {NAME}", [new("{0-44}", null, false, At: 0)])]);

		CommandDocsReader.SyntaxEntry level = cut.Syntaxes![0];

		Assert.AreEqual("Cut= {0-44}, {NAME}", level.Text);
		Assert.AreSequenceEqual(new[] { "{0-44}", "{NAME}" }, level.Parameters!.Select(parameter => parameter.Label));
		Assert.IsTrue(level.Parameters!.All(parameter => parameter.At is null), "The merged parameters keep no index.");
		Assert.AreEqual("Cut= .TR4", cut.Syntaxes![1].Text);
	}

	[TestMethod]
	public void Merge_AParameterListWithoutIndexes_ReplacesTheBaseList()
	{
		CommandDocsReader.CommandEntry cut = MergedCut(syntaxes: [new("Level", "Cut= {0-44}", [new("{0-44}", null, false)])]);

		Assert.AreSequenceEqual(new[] { "{0-44}" }, cut.Syntaxes![0].Parameters!.Select(parameter => parameter.Label));
	}

	[TestMethod]
	public void Merge_ASyntaxWithoutParameters_KeepsTheParametersOfTheBaseSyntax()
	{
		CommandDocsReader.CommandEntry cut = MergedCut(syntaxes: [new("Level", "Cut= {0-44}, {NAME}", null)]);

		Assert.AreEqual("Cut= {0-44}, {NAME}", cut.Syntaxes![0].Text);
		Assert.AreSequenceEqual(new[] { "{0-31}", "{NAME}" }, cut.Syntaxes![0].Parameters!.Select(parameter => parameter.Label));
	}

	[TestMethod]
	public void Merge_ASyntaxOfASectionTheBaseLacks_FollowsTheBaseSyntaxes()
	{
		CommandDocsReader.CommandEntry cut = MergedCut(syntaxes: [new("Options", "Cut= ENABLED", [new("ENABLED", null, false)])]);

		Assert.AreSequenceEqual(new[] { "Level", "PCExtensions", "PSXExtensions", "Options" }, cut.Syntaxes!.Select(syntax => syntax.Section));
	}

	[TestMethod]
	public void Merge_ASubcommandOfTheBaseName_ReplacesThatSubcommandAlone_AndANewOneFollows()
	{
		CommandDocsReader.CommandEntry cut = MergedCut(subcommands: [new("TWO", "Two, changed", null), new("THREE", "Three", null)]);

		Assert.AreSequenceEqual(new[] { "ONE", "TWO", "THREE" }, cut.Subcommands!.Select(subcommand => subcommand.Name));
		Assert.AreSequenceEqual(new[] { "One", "Two, changed", "Three" }, cut.Subcommands!.Select(subcommand => subcommand.Text));
	}

	[TestMethod]
	public void Merge_TwoSyntaxesOfOneSection_Fails()
	{
		InvalidOperationException failure = Assert.ThrowsExactly<InvalidOperationException>(() =>
			MergedCut(syntaxes: [new("Level", "Cut= {A}", null), new("level", "Cut= {B}", null)])
		);

		Assert.Contains("Cut", failure.Message);
	}

	[TestMethod]
	public void Merge_ParametersWithAndWithoutAnIndex_Fails()
	{
		InvalidOperationException failure = Assert.ThrowsExactly<InvalidOperationException>(() =>
			MergedCut(syntaxes: [new("Level", "Cut= {A}, {B}", [new("{A}", null, false, At: 0), new("{B}", null, false)])])
		);

		Assert.Contains("with and without an index", failure.Message);
	}

	[TestMethod]
	public void Merge_AnIndexOutsideTheBaseParameters_Fails()
	{
		InvalidOperationException failure = Assert.ThrowsExactly<InvalidOperationException>(() =>
			MergedCut(syntaxes: [new("Level", "Cut= {A}", [new("{A}", null, false, At: 2)])])
		);

		Assert.Contains("parameter 2", failure.Message);
	}

	[TestMethod]
	public void Merge_AnIndexInASectionTheBaseLacks_Fails()
	{
		InvalidOperationException failure = Assert.ThrowsExactly<InvalidOperationException>(() =>
			MergedCut(syntaxes: [new("Options", "Cut= ENABLED", [new("ENABLED", null, false, At: 0)])])
		);

		Assert.Contains("Options", failure.Message);
	}

	[TestMethod]
	public void Merge_AnIndexInACommandTheBaseLacks_Fails()
	{
		var overlay = new CommandDocsReader.CommandOverlay(
			Removed: null,
			Sections: null,
			Commands: [new("Office", "classic", [new("Level", "Office= ENABLED", [new("ENABLED", null, false, At: 0)])], null, null)],
			Topics: null
		);

		InvalidOperationException failure = Assert.ThrowsExactly<InvalidOperationException>(() => CommandDocsReader.Merge(s_base, overlay));

		Assert.Contains("Office", failure.Message);
	}
}
