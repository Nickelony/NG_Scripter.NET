using System.Collections.Frozen;
using System.Diagnostics.CodeAnalysis;
using IrisScript.Kernel.Runtime;
using IrisScript.Kernel.Syntax;
using IrisScript.Model;

namespace IrisScript.Script;

/// <summary>
/// The table of every classic command of a script, the commands of <c>[Level]</c>, <c>[Title]</c>, <c>[Options]</c>, <c>[Language]</c>
/// and the extension sections, in one base table and a delta for each dialect.
/// </summary>
/// <remarks>
/// The base table holds the commands of TR4, and the delta of a dialect says how its table differs. The NG commands and the
/// directives are no classic commands, so the NG layer and the dialect features own them. Parser classification, encoder dispatch,
/// canonical spelling, the emission sort key, the repeat check, the suggestions for a wrong name and the language service read the
/// composed table of the dialect, so they cannot disagree about which command exists in which dialect and section.
/// </remarks>
internal static class ClassicCommandCatalog
{
	/// <summary>The canonical name of <c>Name=</c>.</summary>
	internal const string NameCommand = "Name=";

	/// <summary>The canonical name of <c>Level=</c>.</summary>
	internal const string LevelCommand = "Level=";

	/// <summary>The canonical name of <c>FMV=</c>.</summary>
	internal const string FmvCommand = "FMV=";

	/// <summary>The canonical name of <c>Cut=</c>.</summary>
	internal const string CutCommand = "Cut=";

	/// <summary>The canonical name of <c>ResidentCut=</c>.</summary>
	internal const string ResidentCutCommand = "ResidentCut=";

	/// <summary>The canonical name of <c>Legend=</c>.</summary>
	internal const string LegendCommand = "Legend=";

	/// <summary>The canonical name of <c>LensFlare=</c>.</summary>
	internal const string LensFlareCommand = "LensFlare=";

	/// <summary>The canonical name of <c>AnimatingMIP=</c>.</summary>
	internal const string AnimatingMipCommand = "AnimatingMIP=";

	/// <summary>The canonical name of <c>LoadCamera=</c>.</summary>
	internal const string LoadCameraCommand = "LoadCamera=";

	/// <summary>The canonical name of <c>InputTimeOut=</c>.</summary>
	internal const string InputTimeOutCommand = "InputTimeOut=";

	/// <summary>The canonical name of <c>Security=</c>.</summary>
	internal const string SecurityCommand = "Security=";

	/// <summary>The canonical name of <c>File=</c>, the one command of <c>[Language]</c>.</summary>
	internal const string FileCommand = "File=";

	/// <summary>The number of the last cut-scene of the TR5 engine, whose table of cut-scene routines ends there.</summary>
	private const int Tr5CutSceneCount = 44;

	/// <summary>The number of keys, and of puzzle items, that the inventory of the TR5 engine holds.</summary>
	private const int Tr5KeyCount = 8;

	/// <summary>The number of animated textures that the TR5 engine takes from one level.</summary>
	private const int Tr5AnimatingMipCount = 8;

	/// <summary>The number of items of one kind that the TR5 engine gives to Lara, or takes from her, at the start of a level.</summary>
	private const int Tr5GivenItemCount = 16;

	/// <summary>The number of the last entry of the TR5 inventory table, which the numbers of the given and taken items index.</summary>
	private const int Tr5InventoryLastNumber = 99;

	/// <summary>The delta of each dialect, which is the whole difference of its table from the base table.</summary>
	private static readonly Dictionary<ClassicCommandSet, ClassicCommandDelta> s_deltas = new()
	{
		// TRNG does not have the command that sets the weather flag, which no engine reads.
		[ClassicCommandSet.Trng] = new() { Removed = ["Weather="] },
		[ClassicCommandSet.Tr4] = new(),

		// The TR5 script has no LoadCamera=, so every opcode after it moves down by one, and it adds the commands that give and
		// take an item. Its engine names the 0x80 flag Office. It has eight keys and eight puzzle items, 44 cut-scenes, and
		// tables of fixed size for the items it gives and takes and for the animated textures of a level.
		[ClassicCommandSet.Tr5] = new()
		{
			Removed = [LoadCameraCommand],
			FirstShiftedTag = 0x92,
			TagShift = -1,
			Renamed = new Dictionary<string, string> { ["Train="] = "Office=" },

			Overrides = new Dictionary<string, Func<ClassicCommandInfo, ClassicCommandInfo>>
			{
				[CutCommand] = info => info with { Layout = [info.Layout[0] with { Maximum = Tr5CutSceneCount }] },
				["Key="] = info => info with { InventoryCount = Tr5KeyCount },
				["Puzzle="] = info => info with { InventoryCount = Tr5KeyCount },
				[AnimatingMipCommand] = info => info with { MaxLines = Tr5AnimatingMipCount },
			},

			Added =
			[
				GiveOrTake(name: "GiveItem=", sortOrder: 33, tag: 0xD9),
				GiveOrTake(name: "TakeItem=", sortOrder: 34, tag: 0xDA),
			],

			Suggestions = new Dictionary<string, string> { ["LoseItem="] = "TakeItem=" },
		},
	};

	/// <summary>The composed table of each compiler.</summary>
	private static readonly FrozenDictionary<ClassicCommandSet, ClassicCommandTable> s_tables = s_deltas.ToFrozenDictionary(
		entry => entry.Key,
		entry => ClassicCommandTable.Compose(BuildCommands(), entry.Value)
	);

	/// <summary>Gets the table of the compiler of the rules.</summary>
	internal static ClassicCommandTable For(ClassicRules rules) => s_tables[rules.CommandSet];

	/// <summary>Gets the canonical name of every command that the compiler of the rules knows in the section, in declaration order.</summary>
	/// <remarks>
	/// <c>[Title]</c> takes the commands of <c>[Level]</c>, and <c>[PCExtensions]</c> the commands of <c>[PSXExtensions]</c>, in the
	/// order of their slots.
	/// </remarks>
	internal static IEnumerable<string> NamesOf(ScriptSectionType section, ClassicRules rules) => For(rules).InSection(section).Select(info => info.Name);

	/// <summary>Gets the canonical name of every command that the compiler of the rules knows in any section, each once.</summary>
	internal static IEnumerable<string> NamesOf(ClassicRules rules) => For(rules).Commands.Select(info => info.Name).Distinct(StringComparer.OrdinalIgnoreCase);

	/// <summary>Gets the commands of an extension section in the order of their slots, which are the same for <c>[PCExtensions]</c> and <c>[PSXExtensions]</c>.</summary>
	internal static IReadOnlyList<string> ExtensionSlots(ClassicRules rules) => [.. NamesOf(ScriptSectionType.PcExtensions, rules)];

	/// <summary>Tells whether the compiler of the rules knows a command in a section, without regard to case.</summary>
	internal static bool Contains(string command, ScriptSectionType section, ClassicRules rules) => TryGet(command, section, rules, out _);

	/// <summary>Tells whether the compiler of the rules knows a command in any section, without regard to case.</summary>
	internal static bool ContainsInAnySection(string command, ClassicRules rules) => For(rules).Commands.Any(info => info.Name.Equals(command, StringComparison.OrdinalIgnoreCase));

	/// <summary>Gets the entry of a command the section builder admitted, without regard to case.</summary>
	/// <exception cref="KeyNotFoundException"><paramref name="command"/> is not in the table of the rules.</exception>
	internal static ClassicCommandInfo Get(string command, ScriptSectionType section, ClassicRules rules) =>
		TryGet(command, section, rules, out ClassicCommandInfo? info) ? info : throw new KeyNotFoundException(command);

	/// <summary>
	/// Looks up a command of a section of the compiler of the rules without regard to case, as VB6 matches commands
	/// (<c>Option Compare Text</c>).
	/// </summary>
	internal static bool TryGet(string command, ScriptSectionType section, ClassicRules rules, [NotNullWhen(true)] out ClassicCommandInfo? info) =>
		For(rules).TryGet(command, section, out info);

	/// <summary>
	/// Builds VB6's <c>VetTagLevels</c> (<c>Module1.bas:3934-3940</c>) with the tags VB6
	/// writes (<c>Module1.bas:5763-6297</c>).
	/// </summary>
	private static ClassicCommandInfo[] BuildCommands()
	{
		return
		[
			// The section header writes the name, and the CD slot that Level= records.
			new(NameCommand, SortOrder: 0) { Handler = ClassicHandler.SectionHeader },
			new(LevelCommand, SortOrder: 31) { Handler = ClassicHandler.Level },
			new(FmvCommand, SortOrder: 8)
			{
				Tag = 0x80,
				RepeatsFreely = true,
				Handler = ClassicHandler.Fmv,
			},

			new(CutCommand, SortOrder: 19)
			{
				Tag = 0x84,
				OmitsZeroPayload = true,
				Layout = [new(Kind: ClassicFieldKind.Byte, Minimum: 0, Maximum: 31, Holder: "a cutscene number")],
			},

			new(ResidentCutCommand, SortOrder: 18)
			{
				Tag = 0x85,
				OmitsZeroPayload = true,
				SortsBySlot = true,

				Layout =
				[
					new(Kind: ClassicFieldKind.TagOffset, Minimum: 1, Maximum: 4, Holder: "a cutscene number"),
					new(ClassicFieldKind.Byte, Minimum: 0, Holder: "a room number"),
				],
			},

			Layer(name: "Layer1=", sortOrder: 10, tag: 0x89, flag: ScriptLevelFlags.Layer1),
			Layer(name: "Layer2=", sortOrder: 11, tag: 0x8A, flag: ScriptLevelFlags.Layer2),
			new("UVRotate=", SortOrder: 9)
			{
				Tag = 0x8B,
				OmitsZeroPayload = true,
				Layout = [new(ClassicFieldKind.Byte)],
			},

			new(LegendCommand, SortOrder: 16) { Tag = 0x8C, Handler = ClassicHandler.Legend },

			new(LensFlareCommand, SortOrder: 12)
			{
				Tag = 0x8D,
				LevelFlag = ScriptLevelFlags.LensFlare,
				Handler = ClassicHandler.LensFlare,
			},

			new("Mirror=", SortOrder: 14)
			{
				Tag = 0x8E,
				LevelFlag = ScriptLevelFlags.Mirror,

				Layout =
				[
					new(ClassicFieldKind.Byte, Minimum: 0, Holder: "a room number"),
					new(ClassicFieldKind.DWord, Minimum: 0, Holder: "a mirror origin"),
				],
			},

			new("Fog=", SortOrder: 13)
			{
				Tag = 0x8F,
				OmitsZeroPayload = true,
				Layout = [Color(), Color(), Color()],
			},

			new(AnimatingMipCommand, SortOrder: 15)
			{
				Tag = 0x90,
				OmitsZeroPayload = true,
				SortsBySlot = true,
				Handler = ClassicHandler.AnimatingMip,
			},

			new(LoadCameraCommand, SortOrder: 28)
			{
				Tag = 0x91,

				Layout =
				[
					new(ClassicFieldKind.DWord),
					new(ClassicFieldKind.DWord),
					new(ClassicFieldKind.DWord),
					new(ClassicFieldKind.DWord),
					new(ClassicFieldKind.DWord),
					new(ClassicFieldKind.DWord),
					new(ClassicFieldKind.Byte, Minimum: 0, Holder: "a room number"),
				],
			},

			new("ResetHUB=", SortOrder: 29)
			{
				Tag = 0x92,
				LevelFlag = ScriptLevelFlags.ResetHub,
				Layout = [new(ClassicFieldKind.Byte, Minimum: 0, Holder: "a level number")],
			},

			Switch("YoungLara=", sortOrder: 17, ScriptLevelFlags.YoungLara),
			Switch("Horizon=", sortOrder: 20, ScriptLevelFlags.Horizon),
			Switch("StarField=", sortOrder: 21, ScriptLevelFlags.StarField),
			Switch("Lightning=", sortOrder: 22, ScriptLevelFlags.Lightning),
			Switch("Train=", sortOrder: 23, ScriptLevelFlags.Train),
			Switch("Pulse=", sortOrder: 24, ScriptLevelFlags.Pulse),
			Switch("ColAddHorizon=", sortOrder: 25, ScriptLevelFlags.ColAddHorizon),
			Switch("Timer=", sortOrder: 26, ScriptLevelFlags.Timer),
			Switch("RemoveAmulet=", sortOrder: 27, ScriptLevelFlags.RemoveAmulet),
			Switch("NoLevel=", sortOrder: 30, ScriptLevelFlags.NoLevel),

			// TR4 sets the bit that the VB6 compiler of TRNG reserves and never sets.
			new("Weather=", SortOrder: 32)
			{
				LevelFlag = ScriptLevelFlags.Weather,
				Layout = [new(ClassicFieldKind.Switch)],
			},

			Inventory(name: "Key=", sortOrder: 1, kind: ClassicInventoryKind.Item, tag: 0x93, count: 12),
			Inventory(name: "Puzzle=", sortOrder: 3, kind: ClassicInventoryKind.Item, tag: 0x9F, count: 12),
			Inventory(name: "Pickup=", sortOrder: 5, kind: ClassicInventoryKind.Item, tag: 0xAB, count: 4),
			Inventory(name: "Examine=", sortOrder: 7, kind: ClassicInventoryKind.Item, tag: 0xAF, count: 3),
			Inventory(name: "KeyCombo=", sortOrder: 2, kind: ClassicInventoryKind.Combo, tag: 0xB2, count: 8),
			Inventory(name: "PuzzleCombo=", sortOrder: 4, kind: ClassicInventoryKind.Combo, tag: 0xC2, count: 8),
			Inventory(name: "PickupCombo=", sortOrder: 6, kind: ClassicInventoryKind.Combo, tag: 0xD2, count: 4),

			// The commands of the other sections, which no dialect changes. The order of the [Options] commands is the one that the
			// unknown-command error offers a typo.
			Setting("LoadSave=", ScriptSectionType.Options, ScriptMainFlags.LoadSave),
			Setting("Title=", ScriptSectionType.Options, ScriptMainFlags.Title),
			Setting("PlayAnyLevel=", ScriptSectionType.Options, ScriptMainFlags.PlayAnyLevel),
			Setting("FlyCheat=", ScriptSectionType.Options, ScriptMainFlags.FlyCheat),
			Setting("DemoDisc=", ScriptSectionType.Options, ScriptMainFlags.DemoDisc),
			Setting(InputTimeOutCommand, ScriptSectionType.Options),
			Setting(SecurityCommand, ScriptSectionType.Options),
			Setting(FileCommand, ScriptSectionType.Language),

			// The slots of an extension section, in the order VB6 numbers them (Module1.bas:4525).
			ExtensionSlot(LevelCommand),
			ExtensionSlot(FmvCommand),
			ExtensionSlot(CutCommand),
		];
	}

	/// <summary>
	/// Creates a layer whose three colors are unsigned and whose speed is signed, so a negative speed reverses
	/// the movement.
	/// </summary>
	private static ClassicCommandInfo Layer(string name, int sortOrder, byte tag, ScriptLevelFlags flag)
	{
		return new(name, sortOrder)
		{
			Tag = tag,
			LevelFlag = flag,
			Layout = [Color(), Color(), Color(), new(ClassicFieldKind.Byte)],
		};
	}

	/// <summary>Creates a command of the TR5 script that names an inventory entry, which the engine keeps in a table of a few lines.</summary>
	private static ClassicCommandInfo GiveOrTake(string name, int sortOrder, byte tag) =>
		new(name, sortOrder)
		{
			Tag = tag,
			RepeatsFreely = true,
			MaxLines = Tr5GivenItemCount,
			Layout = [new(ClassicFieldKind.Word, Minimum: 0, Maximum: Tr5InventoryLastNumber, Holder: "an inventory number")],
		};

	/// <summary>
	/// Creates a command of <c>[Options]</c> or <c>[Language]</c>, which the lines of a level section never meet, so it has no sort order,
	/// tag or layout.
	/// </summary>
	private static ClassicCommandInfo Setting(string name, ScriptSectionType section, ScriptMainFlags flag = ScriptMainFlags.None) =>
		new(name, SortOrder: 0) { Sections = [section], MainFlag = flag };

	/// <summary>Creates the command of an extension slot, which <c>[PCExtensions]</c> and <c>[PSXExtensions]</c> both take.</summary>
	private static ClassicCommandInfo ExtensionSlot(string name) =>
		new(name, SortOrder: 0) { Sections = [ScriptSectionType.PcExtensions, ScriptSectionType.PsxExtensions] };

	private static ClassicField Color() => new(ClassicFieldKind.Byte, Minimum: 0, Holder: "a color");

	private static ClassicCommandInfo Switch(string name, int sortOrder, ScriptLevelFlags flag) =>
		new(name, sortOrder)
		{
			LevelFlag = flag,
			Layout = [new(ClassicFieldKind.Switch)],
		};

	/// <summary>Creates an inventory command, whose tag is the first of its items.</summary>
	private static ClassicCommandInfo Inventory(string name, int sortOrder, ClassicInventoryKind kind, byte tag, int count)
	{
		return new(name, sortOrder)
		{
			Tag = tag,
			Inventory = kind,
			InventoryCount = count,
			Handler = kind == ClassicInventoryKind.Combo ? ClassicHandler.InventoryCombo : ClassicHandler.InventoryItem,
		};
	}
}
