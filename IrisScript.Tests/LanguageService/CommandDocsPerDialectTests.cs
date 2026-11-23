using System.Text.Json;
using IrisScript.Kernel.Runtime;
using IrisScript.Kernel.Syntax;
using IrisScript.LanguageService;
using IrisScript.LanguageService.Reference;
using IrisScript.Script;

namespace IrisScript.Tests.LanguageService;

/// <summary>
/// Holds the docs of each dialect, the shared base merged with its overlay, to the compiler's catalog, which says which command exists
/// in which dialect and section, and holds each overlay to what its dialect changes.
/// </summary>
[TestClass]
[TestCategory("Fast")]
public sealed class CommandDocsPerDialectTests
{
	private static readonly ScriptSectionType[] s_commandSections =
	[
		ScriptSectionType.Level,
		ScriptSectionType.Options,
		ScriptSectionType.Language,
		ScriptSectionType.PcExtensions,
		ScriptSectionType.PsxExtensions,
	];

	private static string ConstantsPath => Path.Combine(AppContext.BaseDirectory, "scripter_constants.txt");

	private static IrisScriptReference ReferenceOf(IrisScriptDialect dialect) => IrisScriptReference.Load(ConstantsPath, dialect);

	private static ClassicRules RulesOf(IrisScriptDialect dialect) => DialectProfile.For(dialect).Classic;

	private static IEnumerable<string> DocumentedClassicNames(IrisScriptReference reference) =>
		reference.Commands.Where(command => command.Kind == ReferenceCommandKind.Classic).Select(command => command.Name + "=");

	private static string Serialize<T>(T value) => JsonSerializer.Serialize(value);

	[TestMethod]
	[DataRow(IrisScriptDialect.Trng)]
	[DataRow(IrisScriptDialect.Tr4)]
	[DataRow(IrisScriptDialect.Tr5)]
	public void MergedDocs_AreExactlyTheCatalogCommandsOfTheDialect(IrisScriptDialect dialect)
	{
		string[] catalog = [.. ClassicCommandCatalog.NamesOf(RulesOf(dialect)).Order(StringComparer.OrdinalIgnoreCase)];
		string[] docs = [.. DocumentedClassicNames(ReferenceOf(dialect)).Order(StringComparer.OrdinalIgnoreCase)];

		string[] differences =
		[
			.. Repository.ArchitectureTests.Differences(
				subject: $"Classic commands of {dialect}",
				left: catalog.Select(name => name.ToUpperInvariant()),
				leftName: "the catalog",
				right: docs.Select(name => name.ToUpperInvariant()),
				rightName: $"the merged docs of {dialect}"
			),
		];

		Assert.IsGreaterThan(30, catalog.Length, "The catalog lists too few commands to prove anything.");
		Assert.IsEmpty(differences, string.Join("\n", differences));
	}

	[TestMethod]
	[DataRow(IrisScriptDialect.Trng)]
	[DataRow(IrisScriptDialect.Tr4)]
	[DataRow(IrisScriptDialect.Tr5)]
	public void ClassicDocs_NameOnlySectionsThatTakeTheCommandInTheDialect(IrisScriptDialect dialect)
	{
		IrisScriptReference reference = ReferenceOf(dialect);
		ClassicRules rules = RulesOf(dialect);
		var findings = new List<string>();

		foreach (ReferenceCommand command in reference.Commands.Where(command => command.Kind == ReferenceCommandKind.Classic))
		{
			foreach (string section in command.Syntaxes.Select(syntax => syntax.Section).OfType<string>().Distinct(StringComparer.Ordinal))
			{
				ScriptSectionType type = ScriptSectionHeaders.Find($"[{section}]");

				if (type == ScriptSectionType.None || !ClassicCommandCatalog.Contains(command.Name + "=", type, rules))
					findings.Add($"{command.Name}: the docs give a syntax in [{section}], where {dialect} has no such command");
			}
		}

		Assert.IsEmpty(findings, string.Join("\n", findings));
	}

	// An entry with no syntax passes the test above and the one below it for a section it names nowhere, and it leaves hover and signature
	// help with nothing to show.
	[TestMethod]
	[DataRow(IrisScriptDialect.Trng)]
	[DataRow(IrisScriptDialect.Tr4)]
	[DataRow(IrisScriptDialect.Tr5)]
	public void ClassicDocs_GiveEachCommandAtLeastOneSyntax(IrisScriptDialect dialect)
	{
		string[] findings =
		[
			.. ReferenceOf(dialect)
				.Commands.Where(command => command.Kind == ReferenceCommandKind.Classic && command.Syntaxes.Count == 0)
				.Select(command => $"{command.Name}: the docs give it no syntax"),
		];

		Assert.IsEmpty(findings, string.Join("\n", findings));
	}

	[TestMethod]
	[DataRow(IrisScriptDialect.Trng)]
	[DataRow(IrisScriptDialect.Tr4)]
	[DataRow(IrisScriptDialect.Tr5)]
	public void SettingDocs_CoverEveryCommandOfEverySection(IrisScriptDialect dialect)
	{
		IrisScriptReference reference = ReferenceOf(dialect);
		ClassicRules rules = RulesOf(dialect);
		var findings = new List<string>();

		foreach (ScriptSectionType section in s_commandSections)
		{
			string header = ScriptSectionHeaders.Of(section).Trim('[', ']');

			foreach (string name in ClassicCommandCatalog.NamesOf(section, rules))
			{
				bool documented = reference.TryGetCommand(name, out ReferenceCommand? command) && command.Syntaxes.Any(syntax => syntax.Section == header);

				if (!documented)
					findings.Add($"{name}: the catalog has it in [{header}] of {dialect}, and the docs give it no syntax there");
			}
		}

		Assert.IsEmpty(findings, string.Join("\n", findings));
	}

	// Cut= is a command of [Level] and, with another meaning, of both extension sections, so hover reads the syntax of the section.
	[TestMethod]
	[DataRow(IrisScriptDialect.Trng, "0-31")]
	[DataRow(IrisScriptDialect.Tr4, "0-31")]
	[DataRow(IrisScriptDialect.Tr5, "0-44")]
	public void CutDocs_GiveTheLevelCommandASyntaxOfItsOwn(IrisScriptDialect dialect, string range)
	{
		Assert.IsTrue(ReferenceOf(dialect).TryGetCommand("Cut", out ReferenceCommand? cut));

		ReferenceSyntax level = cut.Syntaxes.Single(syntax => syntax.Section == "Level");
		ReferenceSyntax[] extensions = [.. cut.Syntaxes.Where(syntax => syntax.Section is "PCExtensions" or "PSXExtensions")];

		Assert.Contains(range, level.Text);
		Assert.HasCount(2, extensions);
		Assert.IsTrue(extensions.All(syntax => !syntax.Text.Contains(range, StringComparison.Ordinal)));
	}

	[TestMethod]
	public void NgAndDirectiveDocs_ExistInTheDialectsThatHaveTheirFeatures()
	{
		foreach (IrisScriptDialect dialect in Enum.GetValues<IrisScriptDialect>())
		{
			IrisScriptReference reference = ReferenceOf(dialect);
			var profile = DialectProfile.For(dialect);

			Assert.AreEqual(profile.Supports(DialectFeature.NgCommands), reference.Commands.Any(command => command.Kind == ReferenceCommandKind.Ng), dialect.ToString());
			Assert.AreEqual(profile.Supports(DialectFeature.Directives), reference.Commands.Any(command => command.Kind == ReferenceCommandKind.Directive), dialect.ToString());
		}
	}

	// The base documents TR4, as the catalog's base table holds the commands of TR4, so TR4 needs no overlay, and a dialect that has one
	// states only what differs.
	[TestMethod]
	public void Tr4_HasNoOverlay_AndTheBaseIsItsDocs()
	{
		Assert.IsNull(CommandDocsReader.OverlayOf(IrisScriptDialect.Tr4));

		string[] merged = [.. CommandDocsReader.CommandsOf(IrisScriptDialect.Tr4).Commands.Select(command => command.Name)];
		string[] documented = [.. CommandDocsReader.Base.Commands.Select(command => command.Name).Order(StringComparer.OrdinalIgnoreCase)];

		Assert.AreSequenceEqual(documented, merged.Order(StringComparer.OrdinalIgnoreCase));
		Assert.IsNotNull(CommandDocsReader.OverlayOf(IrisScriptDialect.Trng));
		Assert.IsNotNull(CommandDocsReader.OverlayOf(IrisScriptDialect.Tr5));
	}

	// A part that an overlay repeats from the base says nothing new, and a later fix to the base would reach the other dialects and
	// leave this one as it was, which is the copy that the overlay exists to avoid. The parts are the fields of a command, the syntax of
	// a section, the subcommand of a name and the parameter at an index, because the merge replaces a base command by those parts.
	[TestMethod]
	[DataRow(IrisScriptDialect.Trng)]
	[DataRow(IrisScriptDialect.Tr4)]
	[DataRow(IrisScriptDialect.Tr5)]
	public void Overlay_RepeatsNoBaseEntryUnchanged(IrisScriptDialect dialect)
	{
		CommandDocsReader.CommandOverlay? overlay = CommandDocsReader.OverlayOf(dialect);
		CommandDocsReader.CommandsFile baseFile = CommandDocsReader.Base;
		List<string> findings = RepeatedParts(baseFile, overlay);

		findings.AddRange(
			(overlay?.Sections ?? [])
				.Where(section => baseFile.Sections.Any(existing => Serialize(existing) == Serialize(section)))
				.Select(section => $"{section.Name}: the overlay repeats a section of the base")
		);

		findings.AddRange(
			(overlay?.Topics ?? [])
				.Where(topic => baseFile.Topics.Any(existing => Serialize(existing) == Serialize(topic)))
				.Select(topic => $"{topic.Name}: the overlay repeats a topic of the base")
		);

		Assert.IsEmpty(findings, $"{dialect}: " + string.Join("; ", findings));
	}

	// The guard has to see each part that an overlay may copy: the fields, a syntax of a section, one parameter of it, a subcommand, and
	// a list of parameters that restates the base list to change one of them.
	[TestMethod]
	public void RepeatedParts_SeesEveryPartOfACommandThatTheOverlayCopies()
	{
		var baseFile = new CommandDocsReader.CommandsFile(
			Sections: [],
			Commands:
			[
				new(
					"Key",
					"classic",
					[
						new("Level", "Key= {1-12}, {NAME}", [new("{1-12}", null, false), new("{NAME}", null, false)]),
						new("PCExtensions", "Key= .TR4", [new(".TR4", null, false)]),
					],
					"Sets a key.",
					[new("ONE", "One", null), new("TWO", "Two", null)]
				),
			],
			Topics: []
		);

		CommandDocsReader.CommandEntry Entry(
			CommandDocsReader.SyntaxEntry[]? syntaxes = null,
			CommandDocsReader.SubcommandEntry[]? subcommands = null,
			string? kind = null,
			string? description = null
		) => new("Key", kind, syntaxes, description, subcommands);

		CommandDocsReader.CommandOverlay OverlayOf(CommandDocsReader.CommandEntry entry) => new(null, null, [entry], null);

		(CommandDocsReader.CommandEntry Entry, string Finding)[] copies =
		[
			(Entry(kind: "classic"), "the kind"),
			(Entry(description: "Sets a key."), "the description"),
			(Entry(syntaxes: [new("PCExtensions", "Key= .TR4", null)]), "the syntax of PCExtensions"),
			(Entry(syntaxes: [new("PCExtensions", "Key= .TR4", [new(".TR4", null, false)])]), "the syntax of PCExtensions"),
			(Entry(syntaxes: [new("Level", "Key= {1-8}, {NAME}", [new("{NAME}", null, false, At: 1)])]), "parameter 1 of the syntax of Level"),
			(Entry(syntaxes: [new("Level", "Key= {1-8}, {NAME}", [new("{1-8}", null, false), new("{NAME}", null, false)])]), "parameter 1 of the syntax of Level"),
			(Entry(subcommands: [new("TWO", "Two", null)]), "the subcommand TWO"),
		];

		foreach ((CommandDocsReader.CommandEntry entry, string finding) in copies)
		{
			List<string> found = RepeatedParts(baseFile, OverlayOf(entry));

			Assert.IsTrue(found.Any(text => text.Contains(finding, StringComparison.Ordinal)), $"{finding}: {string.Join("; ", found)}");
		}

		CommandDocsReader.CommandEntry[] changes =
		[
			Entry(syntaxes: [new("Level", "Key= {1-8}, {NAME}", [new("{1-8}", null, false, At: 0)])]),
			Entry(syntaxes: [new("Level", "Key= {1-8}", [new("{1-8}", null, false)])]),
			Entry(subcommands: [new("TWO", "Two, changed", null)]),
			Entry(description: "Sets a key of the inventory."),
		];

		foreach (CommandDocsReader.CommandEntry change in changes)
			Assert.IsEmpty(RepeatedParts(baseFile, OverlayOf(change)), Serialize(change));
	}

	private static List<string> RepeatedParts(CommandDocsReader.CommandsFile baseFile, CommandDocsReader.CommandOverlay? overlay)
	{
		var findings = new List<string>();

		foreach (CommandDocsReader.CommandEntry entry in overlay?.Commands ?? [])
		{
			CommandDocsReader.CommandEntry? existing = baseFile.Commands.FirstOrDefault(command => command.Name.Equals(entry.Name, StringComparison.OrdinalIgnoreCase));

			if (existing is null)
				continue;

			if (entry.Kind is not null && entry.Kind == existing.Kind)
				findings.Add($"{entry.Name}: the overlay repeats the kind of the base");

			if (entry.Description is not null && entry.Description == existing.Description)
				findings.Add($"{entry.Name}: the overlay repeats the description of the base");

			if (entry.Kind is null && entry.Syntaxes is null && entry.Description is null && entry.Subcommands is null)
				findings.Add($"{entry.Name}: the overlay names a base command and changes nothing");

			foreach (CommandDocsReader.SyntaxEntry syntax in entry.Syntaxes ?? [])
			{
				CommandDocsReader.SyntaxEntry? baseSyntax = existing.Syntaxes?.FirstOrDefault(candidate => string.Equals(candidate.Section, syntax.Section, StringComparison.OrdinalIgnoreCase));

				if (baseSyntax is not null)
					findings.AddRange(RepeatedParts(entry.Name, syntax, baseSyntax));
			}

			findings.AddRange(
				(entry.Subcommands ?? [])
					.Where(subcommand => existing.Subcommands?.Any(candidate => Serialize(candidate) == Serialize(subcommand)) == true)
					.Select(subcommand => $"{entry.Name}: the overlay repeats the subcommand {subcommand.Name} of the base")
			);
		}

		return findings;
	}

	private static IEnumerable<string> RepeatedParts(string command, CommandDocsReader.SyntaxEntry syntax, CommandDocsReader.SyntaxEntry baseSyntax)
	{
		string where = $"{command}: the overlay repeats";
		string section = $"the syntax of {syntax.Section}";

		CommandDocsReader.ParameterEntry[] parameters = syntax.Parameters ?? [];
		bool restatesList = parameters.All(parameter => parameter.At is null) && parameters.Length == (baseSyntax.Parameters?.Length ?? 0);

		if (syntax.Text == baseSyntax.Text && (syntax.Parameters is null || (restatesList && parameters.SequenceEqual(baseSyntax.Parameters ?? []))))
		{
			yield return $"{where} {section} of the base";
			yield break;
		}

		foreach ((CommandDocsReader.ParameterEntry parameter, int position) in parameters.Select((parameter, position) => (parameter, position)))
		{
			int index = parameter.At ?? position;
			bool listed = parameter.At is not null || restatesList;

			if (listed && index < (baseSyntax.Parameters?.Length ?? 0) && parameter with { At = null } == baseSyntax.Parameters![index])
				yield return $"{where} parameter {index} of {section} of the base";
		}
	}

	// The overlay names a classic command only when the catalog of its dialect has it, an NG command only when the dialect has the NG layer,
	// and a directive only when it has the directives. What it removes is a base command that the catalog of the dialect lacks.
	[TestMethod]
	[DataRow(IrisScriptDialect.Trng)]
	[DataRow(IrisScriptDialect.Tr4)]
	[DataRow(IrisScriptDialect.Tr5)]
	public void Overlay_NamesNoCommandTheDialectLacks(IrisScriptDialect dialect)
	{
		CommandDocsReader.CommandOverlay? overlay = CommandDocsReader.OverlayOf(dialect);
		var profile = DialectProfile.For(dialect);
		var findings = new List<string>();

		foreach (CommandDocsReader.CommandEntry entry in overlay?.Commands ?? [])
		{
			string? kind = entry.Kind ?? CommandDocsReader.Base.Commands.FirstOrDefault(command => command.Name.Equals(entry.Name, StringComparison.OrdinalIgnoreCase))?.Kind;

			bool offered = kind switch
			{
				"classic" => ClassicCommandCatalog.ContainsInAnySection(entry.Name + "=", profile.Classic),
				"ng" => profile.Supports(DialectFeature.NgCommands),
				"directive" => profile.Supports(DialectFeature.Directives),
				_ => false,
			};

			if (!offered)
				findings.Add($"{entry.Name}: the overlay documents it, and {dialect} has no such command");
		}

		foreach (string name in overlay?.Removed ?? [])
		{
			if (!CommandDocsReader.Base.Commands.Any(command => command.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
				findings.Add($"{name}: the overlay removes it, and the base documents no such command");

			if (ClassicCommandCatalog.ContainsInAnySection(name + "=", profile.Classic))
				findings.Add($"{name}: the overlay removes it, and the catalog of {dialect} has it");
		}

		foreach (CommandDocsReader.SectionEntry section in overlay?.Sections ?? [])
		{
			if (section.Name == "ExtraNG" && !profile.Supports(DialectFeature.ExtraNgStrings))
				findings.Add($"{section.Name}: the overlay documents the section, and {dialect} has no [ExtraNG]");
		}

		Assert.IsEmpty(findings, $"{dialect}: " + string.Join("; ", findings));
	}

	// The TR5 engine holds eight keys and eight puzzle items, so the TR5 docs name the range 1-8 where the other dialects name 1-12.
	[TestMethod]
	[DataRow(IrisScriptDialect.Trng, "{1-12}")]
	[DataRow(IrisScriptDialect.Tr4, "{1-12}")]
	[DataRow(IrisScriptDialect.Tr5, "{1-8}")]
	public void KeyAndPuzzleDocs_NameTheNumberOfItemsOfTheDialect(IrisScriptDialect dialect, string range)
	{
		IrisScriptReference reference = ReferenceOf(dialect);

		foreach (string name in new[] { "Key", "Puzzle" })
		{
			Assert.IsTrue(reference.TryGetCommand(name, out ReferenceCommand? command), name);

			ReferenceSyntax syntax = command.Syntaxes.Single(candidate => candidate.Section == "Level");

			Assert.StartsWith($"{name}= {range}, ", syntax.Text, name);
			Assert.AreEqual(range, syntax.Parameters[0].Label, name);
		}
	}

	[TestMethod]
	[DataRow(IrisScriptDialect.Trng)]
	[DataRow(IrisScriptDialect.Tr4)]
	[DataRow(IrisScriptDialect.Tr5)]
	public void GetCommands_OffersWhatTheCatalogHasAndTheDocsDescribe(IrisScriptDialect dialect)
	{
		var service = new IrisScriptLanguageService(dialect);
		IrisScriptReference reference = ReferenceOf(dialect);

		string[] offered = [.. service.GetCommands(reference).Where(command => command.Kind == ReferenceCommandKind.Classic).Select(command => command.Name + "=")];

		Assert.AreSequenceEqual(
			ClassicCommandCatalog.NamesOf(RulesOf(dialect)).Select(name => name.ToUpperInvariant()).Order(StringComparer.Ordinal),
			offered.Select(name => name.ToUpperInvariant()).Order(StringComparer.Ordinal)
		);
	}

	// The TRNG docs have no Weather=, so a TR4 service that took them would drop a TR4 command from its completion.
	[TestMethod]
	public void GetCommands_OfATr4Service_KeepsWeather()
	{
		var service = new IrisScriptLanguageService(IrisScriptDialect.Tr4);

		Assert.IsTrue(service.GetCommands(ReferenceOf(IrisScriptDialect.Tr4)).Any(command => command.Name == "Weather"));
	}

	[TestMethod]
	[DataRow(IrisScriptDialect.Tr4, IrisScriptDialect.Trng)]
	[DataRow(IrisScriptDialect.Tr5, IrisScriptDialect.Trng)]
	[DataRow(IrisScriptDialect.Trng, IrisScriptDialect.Tr4)]
	[DataRow(IrisScriptDialect.Tr4, IrisScriptDialect.Tr5)]
	public void GetCommands_RejectsAReferenceOfAnotherDialect(IrisScriptDialect service, IrisScriptDialect reference)
	{
		ArgumentException failure = Assert.ThrowsExactly<ArgumentException>(() => new IrisScriptLanguageService(service).GetCommands(ReferenceOf(reference)));

		Assert.AreEqual("reference", failure.ParamName);
		Assert.Contains($"documents the {reference} dialect", failure.Message);
		Assert.Contains($"load the reference with {service}", failure.Message);
	}
}
