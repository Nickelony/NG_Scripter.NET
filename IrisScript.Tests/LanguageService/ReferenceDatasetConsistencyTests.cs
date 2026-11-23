using IrisScript.Constants;
using IrisScript.Kernel.Diagnostics;
using IrisScript.Kernel.Syntax;
using IrisScript.Language;
using IrisScript.LanguageService;
using IrisScript.Model;
using IrisScript.Ng;
using IrisScript.Script;
using IrisScript.Tests.Support;

namespace IrisScript.Tests.LanguageService;

/// <summary>
/// Holds the commands of the datasets to the compiler's tables and to <c>scripter_constants.txt</c>, and reports every
/// mismatch.
/// </summary>
[TestClass]
[TestCategory("Fast")]
public sealed class ReferenceDatasetConsistencyTests
{
	private static IrisScriptReference Reference { get; } =
		IrisScriptReference.Load(Path.Combine(AppContext.BaseDirectory, "scripter_constants.txt"), IrisScriptDialect.Trng);

	[TestMethod]
	public void NgCommands_OfTheConstantsFileAndTheDataset_AreTheSame()
	{
		string[] definitions =
		[
			.. UnitRun
				.CommandCatalog.Definitions.Values.Where(definition => definition.Code != NgCommandCode.TriggerGroupWord)
				.Select(definition => definition.Name[..^1])
				.Order(StringComparer.OrdinalIgnoreCase),
		];

		string[] entries =
		[
			.. Reference
				.Commands.Where(command => command.Kind == ReferenceCommandKind.Ng)
				.Select(command => command.Name)
				.Order(StringComparer.OrdinalIgnoreCase),
		];

		Assert.IsEmpty(NgDifferences(definitions, entries), string.Join("\n", NgDifferences(definitions, entries)));
	}

	[TestMethod]
	public void NgSyntaxes_TakeAParameterForEachTypedArgument_TheArrayLast()
	{
		var findings = new List<string>();

		foreach (ReferenceCommand command in Reference.Commands.Where(command => command.Kind == ReferenceCommandKind.Ng))
		{
			if (!UnitRun.CommandCatalog.Definitions.TryGetValue(command.Name + "=", out NgCommandDefinition? definition))
				continue;

			foreach (ReferenceSyntax syntax in command.Syntaxes)
			{
				bool[] arrays = [.. syntax.Parameters.Select(parameter => parameter.IsArray)];
				bool[] expected = [.. definition.ArgumentTypes.Select(type => type.IsArray())];

				if (!arrays.SequenceEqual(expected))
				{
					findings.Add(
						$"{command.Name}: the parameters [{string.Join(", ", arrays)}] read the types [{string.Join(", ", definition.ArgumentTypes)}]"
					);
				}
			}
		}

		Assert.IsEmpty(findings, string.Join("\n", findings));
	}

	// The compiler takes an NG command in [Options] when its definition is Options-only, in [Title] alone when NgCommandPolicies makes it
	// Title-only, and in [Level] and [Title] otherwise (NgParser.AdmitToSection). The dataset names the one section the help names, so a
	// general command stands in [Level] alone. The test holds each entry to that convention and each section to one the compiler accepts.
	// A definition that changes its section must change its entry too.
	[TestMethod]
	public void NgSyntaxSections_FollowTheHelpConvention_InASectionTheCompilerAccepts()
	{
		var findings = new List<string>();
		int checkedCommands = 0;

		foreach (ReferenceCommand command in Reference.Commands.Where(command => command.Kind == ReferenceCommandKind.Ng))
		{
			if (!UnitRun.CommandCatalog.Definitions.TryGetValue(command.Name + "=", out NgCommandDefinition? definition))
				continue;

			bool isTitleOnly = NgCommandPolicies.Get(definition.Code).IsTitleOnly;
			string[] accepted = definition.IsOptionsOnly ? ["Options"] : isTitleOnly ? ["Title"] : ["Level", "Title"];
			string convention = definition.IsOptionsOnly ? "Options" : isTitleOnly ? "Title" : "Level";
			string[] sections = [.. command.Syntaxes.Select(syntax => syntax.Section ?? "(none)").Distinct(StringComparer.Ordinal)];

			checkedCommands++;

			string[] rejected = [.. sections.Except(accepted)];

			if (rejected.Length > 0)
			{
				findings.Add(
					$"{command.Name}: the compiler takes it in [{string.Join(", ", accepted)}], and the entry has syntaxes in [{string.Join(", ", rejected)}]"
				);
			}
			else if (!sections.SequenceEqual([convention]))
			{
				findings.Add($"{command.Name}: the entry stands in [{convention}] by the help convention, and has syntaxes in [{string.Join(", ", sections)}]");
			}
		}

		Assert.IsGreaterThan(50, checkedCommands, "The test met too few NG commands to prove anything.");
		Assert.IsEmpty(findings, string.Join("\n", findings));
	}

	[TestMethod]
	public void ScriptSections_OfTheDataset_AreTheHeadersOfTheCompiler()
	{
		string[] headers =
		[
			.. ScriptSectionHeaders.ScriptSections.Select(ScriptSectionHeaders.Of).Order(StringComparer.Ordinal),
		];

		string[] listed =
		[
			.. Reference
				.Sections.Where(section => !section.IsLanguageSection)
				.Select(section => "[" + section.Name + "]")
				.Order(StringComparer.Ordinal),
		];

		string[] differences =
		[
			.. Repository.ArchitectureTests.Differences(
				subject: "Script sections",
				left: headers,
				leftName: "ScriptSectionHeaders",
				right: listed,
				rightName: "the TRNG docs"
			),
		];

		Assert.IsEmpty(differences, string.Join("\n", differences));
	}

	// The language headers sit in the kernel's table, so a header the compiler gains fails here whether or not the dataset lists it. The
	// test then asks the parser and the service about each header, and about one that no parser reads, to show that it can fail.
	[TestMethod]
	public void LanguageSections_OfTheDataset_AreTheHeadersTheCompilerAndTheServiceRead()
	{
		string[] listed = [.. Reference.Sections.Where(section => section.IsLanguageSection).Select(section => section.Name)];
		string[] parserHeaders = [.. ScriptSectionHeaders.LanguageSections.Select(type => ScriptSectionHeaders.Of(type).Trim('[', ']'))];

		string[] differences =
		[
			.. Repository.ArchitectureTests.Differences(
				subject: "Language sections",
				left: parserHeaders.Order(StringComparer.OrdinalIgnoreCase),
				leftName: "LanguageParser",
				right: listed.Order(StringComparer.OrdinalIgnoreCase),
				rightName: "the TRNG docs"
			),
		];

		Assert.IsEmpty(differences, string.Join("\n", differences));

		string[] compilerRejects = [.. listed.Where(name => !LanguageParser.TryParseSectionHeader("[" + name + "]", out _, out _))];
		string[] serviceRejects = [.. listed.Where(name => !ServiceReadsLanguageHeader(name))];

		Assert.IsEmpty(
			compilerRejects,
			"Language sections of the TRNG docs that the language parser does not read: " + string.Join(", ", compilerRejects)
		);
		Assert.IsEmpty(serviceRejects, "Language sections of the TRNG docs that the service does not read: " + string.Join(", ", serviceRejects));

		const string unread = "Strings2";

		Assert.IsFalse(LanguageParser.TryParseSectionHeader("[" + unread + "]", out _, out _), "The language parser reads a header that no list names.");
		Assert.IsFalse(ServiceReadsLanguageHeader(unread), "The service reads a language header that the parser does not.");
	}

	private static bool ServiceReadsLanguageHeader(string name) =>
		IrisScriptDocument.Parse("[" + name + "]\n", IrisScriptDocumentKind.Language).Sections.Any(section => section.Kind != ScriptSectionKind.Unknown);

	[TestMethod]
	public void Directives_OfTheDataset_AreTheOnesTheScriptParserReads()
	{
		string[] listed = [.. Reference.Commands.Where(command => command.Kind == ReferenceCommandKind.Directive).Select(command => command.Name)];

		string[] differences =
		[
			.. Repository.ArchitectureTests.Differences(
				subject: "Directives",
				left: ScriptDirectives.Names.Order(StringComparer.OrdinalIgnoreCase),
				leftName: "ScriptDirectives",
				right: listed.Order(StringComparer.OrdinalIgnoreCase),
				rightName: "the TRNG docs"
			),
		];

		Assert.IsEmpty(differences, string.Join("\n", differences));
	}

	[TestMethod]
	public void ClassicOptions_OfTheDataset_AreTheOnesTheCompilerAccepts()
	{
		var run = new UnitRun();
		var builder = new OptionsSectionBuilder(
			run.Run,
			run.Evaluator,
			ngCommandNames: new HashSet<string>(StringComparer.OrdinalIgnoreCase),
			engineDirectoryPath: run.Root
		);
		var findings = new List<string>();

		foreach (ReferenceCommand command in ClassicCommandsOf("Options"))
		{
			string line = command.Name + "= 0";
			(string name, List<string> arguments) = ScriptLineLexer.ParseCommandLine(line);

			builder.TryAdd(new ScriptCommandLine(line, line, name, arguments, new SourceLocation(1, File: "Script.txt")));

			string unknown = ScriptCommandMessages.UnknownCommand("[Options]", name);

			if (run.Run.Diagnostics.Recorded.Any(diagnostic => diagnostic.Message == unknown))
				findings.Add(command.Name);
		}

		Assert.IsEmpty(findings, "Classic options the compiler does not know: " + string.Join(", ", findings));
		Assert.AreSequenceEqual(
			["DemoDisc", "FlyCheat", "InputTimeout", "LoadSave", "PlayAnyLevel", "Security", "Title"],
			ClassicCommandsOf("Options").Select(command => command.Name)
		);
	}

	// The help names these prefixes, and the constants file defines no constant of any; CUST_NEW_SOUND_ENGINE says no NSE_ value exists yet.
	private static readonly string[] s_prefixesWithoutConstants = ["ASF_", "DWF_", "NSE_"];

	[TestMethod]
	public void FlagPrefixes_EachNameAConstant_ButThoseTheConstantsFileLacks()
	{
		string[] prefixes =
		[
			.. Reference
				.Commands.SelectMany(command =>
					command.Syntaxes.SelectMany(syntax => syntax.Parameters).Concat(command.Subcommands.SelectMany(sub => sub.Parameters))
				)
				.Select(parameter => parameter.FlagPrefix)
				.OfType<string>()
				.Distinct(StringComparer.Ordinal),
		];

		string[] unmatched =
		[
			.. prefixes
				.Where(prefix => !Reference.Constants.Any(constant => constant.Name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
				.Order(StringComparer.Ordinal),
		];

		Assert.IsNotEmpty(prefixes);
		Assert.AreSequenceEqual(s_prefixesWithoutConstants, unmatched, "Flag prefixes that name no constant: " + string.Join(", ", unmatched));
	}

	[TestMethod]
	public void Subcommands_EachNameAConstant()
	{
		string[] unknown =
		[
			.. Reference
				.Commands.SelectMany(command => command.Subcommands)
				.Select(sub => sub.Name)
				.Where(name => !Reference.TryGetConstant(name, out _))
				.Order(StringComparer.Ordinal),
		];

		Assert.IsEmpty(unknown, "Subcommands that name no constant: " + string.Join(", ", unknown));
	}

	[TestMethod]
	public void ParameterLabels_StandInTheirSyntaxInOrder()
	{
		var findings = new List<string>();

		foreach (ReferenceCommand command in Reference.Commands)
		{
			IEnumerable<(string Text, IReadOnlyList<ReferenceParameter> Parameters)> lines =
			[
				.. command.Syntaxes.Select(syntax => (syntax.Text, syntax.Parameters)),
				.. command.Subcommands.Select(sub => (sub.Text, sub.Parameters)),
			];

			foreach ((string text, IReadOnlyList<ReferenceParameter> parameters) in lines)
			{
				int position = 0;

				foreach (ReferenceParameter parameter in parameters)
				{
					int found = text.IndexOf(parameter.Label, position, StringComparison.Ordinal);

					if (found < 0)
					{
						findings.Add($"{command.Name}: '{parameter.Label}' does not follow column {position} of '{text}'");
						break;
					}

					position = found + parameter.Label.Length;
				}
			}
		}

		Assert.IsEmpty(findings, string.Join("\n", findings));
	}

	[TestMethod]
	public void Names_AreUniqueWithoutRegardToCase()
	{
		string[] duplicates =
		[
			.. Reference
				.Commands.Select(command => command.Name)
				.Concat(Reference.Sections.Select(section => "[" + section.Name + "]"))
				.Concat(Reference.Ocbs.Select(ocb => "OCB " + ocb.Name))
				.GroupBy(name => name, StringComparer.OrdinalIgnoreCase)
				.Where(group => group.Count() > 1)
				.Select(group => group.Key),
		];

		Assert.IsEmpty(duplicates, string.Join(", ", duplicates));
	}

	[TestMethod]
	public void IndexedDatasets_NumberTheirEntriesFromZeroInOrder()
	{
		Assert.AreSequenceEqual(Enumerable.Range(0, Reference.Sounds.Count), Reference.Sounds.Select(sound => sound.Index));
		Assert.AreSequenceEqual(Enumerable.Range(0, Reference.DefaultMoveables.Count), Reference.DefaultMoveables.Select(slot => slot.Index));
		Assert.AreSequenceEqual(Enumerable.Range(0, Reference.DefaultStatics.Count), Reference.DefaultStatics.Select(slot => slot.Index));
	}

	// The compiler has no stock list of its own, and the stock TRLE Objects.h of its test fixtures is the source: the dataset lists what
	// the compiler's catalog reads from that file, so a project without an Objects.h shows what the compiler would resolve for the stock
	// one. The compiler's catalog lists NUMBER_OBJECTS and NUMBER_STATIC_OBJECTS as names, so the dataset keeps both.
	[TestMethod]
	public void DefaultSlots_AreWhatTheCompilerReadsFromTheStockObjectsH()
	{
		var log = new CompilerLog(conciseLogging: true);
		var diagnostics = new DiagnosticSink(log);
		var catalog = new ObjectsHCatalog(log, diagnostics);

		catalog.Load(TestFixtures.StockObjectsHPath);

		DiagnosticAssert.NoDiagnostics(diagnostics.Recorded);
		Assert.AreSequenceEqual(Slots(catalog.SlotConstants), Reference.DefaultMoveables);
		Assert.AreSequenceEqual(Slots(catalog.StaticConstants), Reference.DefaultStatics);

		Assert.AreEqual(new ReferenceSlot(491, "NUMBER_OBJECTS"), Reference.DefaultMoveables[^1]);
		Assert.AreEqual(new ReferenceSlot(160, "NUMBER_STATIC_OBJECTS"), Reference.DefaultStatics[^1]);
		Assert.AreEqual(new ReferenceSlot(107, "FISH"), Reference.DefaultMoveables[107]);
	}

	private static ReferenceSlot[] Slots(IReadOnlyDictionary<string, int> names) =>
		[.. names.OrderBy(entry => entry.Value).Select(entry => new ReferenceSlot(entry.Value, entry.Key))];

	[TestMethod]
	public void Datasets_HoldTheirCounts()
	{
		Assert.HasCount(40, Reference.Commands.Where(command => command.Kind == ReferenceCommandKind.Classic));
		Assert.HasCount(55, Reference.Commands.Where(command => command.Kind == ReferenceCommandKind.Ng));
		Assert.HasCount(3, Reference.Commands.Where(command => command.Kind == ReferenceCommandKind.Directive));
		Assert.HasCount(10, Reference.Sections);
		Assert.HasCount(54, SubcommandsOf("Customize"));
		Assert.HasCount(17, SubcommandsOf("Parameters"));
		Assert.HasCount(1, Reference.Topics);
		Assert.HasCount(70, Reference.Ocbs);
		Assert.HasCount(370, Reference.Sounds);
		Assert.HasCount(492, Reference.DefaultMoveables);
		Assert.HasCount(161, Reference.DefaultStatics);
	}

	private static IReadOnlyList<ReferenceSubcommand> SubcommandsOf(string command)
	{
		Assert.IsTrue(Reference.TryGetCommand(command, out ReferenceCommand? found));

		return found.Subcommands;
	}

	private static IEnumerable<ReferenceCommand> ClassicCommandsOf(string section) =>
		Reference.Commands.Where(command =>
			command.Kind == ReferenceCommandKind.Classic && command.Syntaxes.Any(syntax => syntax.Section == section)
		);

	private static string[] NgDifferences(string[] definitions, string[] entries)
	{
		return
		[
			.. Repository.ArchitectureTests.Differences(
				subject: "NG commands",
				left: definitions,
				leftName: "scripter_constants.txt",
				right: entries,
				rightName: "the TRNG docs"
			),
		];
	}
}
