using System.Collections.Frozen;
using IrisScript.Kernel.Runtime;

namespace IrisScript.LanguageService.Reference;

/// <summary>
/// Reads the documentation of a dialect: the shared base dataset of TR4, merged with the overlay of the dialect, which holds only
/// what the dialect adds, removes or says differently.
/// </summary>
/// <remarks>
/// The model of the compiler's catalog holds here too: TR4 is the base, TR5 adds its delta and TRNG adds the NG layer, so a
/// command that two dialects share is written once, and a fix to its text reaches every dialect that has it. A dataset that does
/// not read, or an overlay that names what the base lacks, is a defect of the build, which the dataset tests catch, so a failure
/// throws.
/// </remarks>
internal static class CommandDocsReader
{
	/// <summary>The file name of the base dataset, which holds the documentation of TR4.</summary>
	internal const string BaseFileName = "commands.json";

	private static readonly Lazy<CommandsFile> s_base = new(() => ReferenceDataReader.Deserialize<CommandsFile>(BaseFileName), LazyThreadSafetyMode.ExecutionAndPublication);

	private static readonly FrozenDictionary<IrisScriptDialect, Lazy<CommandData>> s_commands = Enum.GetValues<IrisScriptDialect>()
		.ToFrozenDictionary(dialect => dialect, dialect => new Lazy<CommandData>(() => ReadCommands(dialect), LazyThreadSafetyMode.ExecutionAndPublication));

	/// <summary>Gets the base dataset as written, which documents the commands of TR4.</summary>
	internal static CommandsFile Base => s_base.Value;

	/// <summary>Gets the documentation of a dialect, read once on first use: the base with the overlay of the dialect.</summary>
	/// <exception cref="ArgumentOutOfRangeException"><paramref name="dialect"/> is not a defined dialect.</exception>
	internal static CommandData CommandsOf(IrisScriptDialect dialect) =>
		s_commands.TryGetValue(dialect, out Lazy<CommandData>? commands) ? commands.Value : throw new ArgumentOutOfRangeException(nameof(dialect), dialect, "The dialect is not defined.");

	/// <summary>Gets the file name that the overlay of a dialect has, such as <c>commands-overlay.tr5.json</c>.</summary>
	internal static string OverlayFileName(IrisScriptDialect dialect) => $"commands-overlay.{DialectProfile.For(dialect).Name.ToLowerInvariant()}.json";

	/// <summary>Reads the overlay of a dialect as written, or gives <see langword="null"/> for a dialect that has none, which documents the base alone.</summary>
	internal static CommandOverlay? OverlayOf(IrisScriptDialect dialect)
	{
		string fileName = OverlayFileName(dialect);
		return ReferenceDataReader.FileNames().Contains(fileName, StringComparer.Ordinal) ? ReferenceDataReader.Deserialize<CommandOverlay>(fileName) : null;
	}

	/// <summary>
	/// Merges an overlay into the base: the overlay removes the commands it lists, changes the fields it states of a command that the
	/// base has, and adds the sections, commands and topics that the base lacks.
	/// </summary>
	/// <remarks>
	/// A command that the base has changes down to its parts: a syntax of the overlay replaces the base syntax of its section alone, a
	/// subcommand replaces the base subcommand of its name alone, and a parameter that carries <c>at</c> replaces the base parameter at that
	/// index of its syntax alone, so an entry repeats nothing that it does not change.
	/// The commands come out as the base lists them, the classic ones first, each kind in name order, and the sections and topics keep
	/// the order of the base, with the added ones after them.
	/// </remarks>
	/// <exception cref="InvalidOperationException">
	/// The overlay removes a command that the base lacks, or adds a command without its kind and syntaxes.
	/// </exception>
	internal static CommandsFile Merge(CommandsFile baseFile, CommandOverlay? overlay)
	{
		if (overlay is null)
			return baseFile;

		Dictionary<string, CommandEntry> commands = baseFile.Commands.ToDictionary(command => command.Name, StringComparer.OrdinalIgnoreCase);

		foreach (string name in overlay.Removed ?? [])
		{
			if (!commands.Remove(name))
				throw new InvalidOperationException($"The overlay removes {name}, and the base documents no such command.");
		}

		foreach (CommandEntry entry in overlay.Commands ?? [])
			commands[entry.Name] = commands.TryGetValue(entry.Name, out CommandEntry? existing) ? existing.With(entry) : entry.AsNew();

		return new CommandsFile(
			Sections: [.. MergeByName(baseFile.Sections, overlay.Sections, section => section.Name)],
			Commands: [.. commands.Values.OrderBy(command => KindRank(command.Kind)).ThenBy(command => command.Name, StringComparer.OrdinalIgnoreCase)],
			Topics: [.. MergeByName(baseFile.Topics, overlay.Topics, topic => topic.Name)]
		);
	}

	private static CommandData ReadCommands(IrisScriptDialect dialect)
	{
		CommandsFile commands = Merge(Base, OverlayOf(dialect));

		return new CommandData(
			Sections:
			[
				.. commands.Sections.Select(section => new ReferenceSection(
					section.Name,
					isLanguageSection: section.File == "language",
					section.Description
				)),
			],
			Commands: [.. commands.Commands.Select(ToCommand)],
			Topics: [.. commands.Topics.Select(topic => new ReferenceTopic(topic.Name, ToKind(topic.Kind), topic.Description))]
		);
	}

	/// <summary>Lists the entries of the base, each replaced by the entry of the overlay that has its name, then the entries that only the overlay has.</summary>
	private static IEnumerable<T> MergeByName<T>(IEnumerable<T> baseEntries, IEnumerable<T>? overlayEntries, Func<T, string> nameOf)
	{
		T[] added = [.. overlayEntries ?? []];
		Dictionary<string, T> byName = added.ToDictionary(nameOf, StringComparer.OrdinalIgnoreCase);

		foreach (T entry in baseEntries)
			yield return byName.GetValueOrDefault(nameOf(entry), entry);

		var inBase = new HashSet<string>(baseEntries.Select(nameOf), StringComparer.OrdinalIgnoreCase);

		foreach (T entry in added.Where(entry => !inBase.Contains(nameOf(entry))))
			yield return entry;
	}

	private static int KindRank(string? kind) =>
		kind switch
		{
			"classic" => 0,
			"ng" => 1,
			_ => 2,
		};

	private static ReferenceCommand ToCommand(CommandEntry entry)
	{
		return new ReferenceCommand(
			entry.Name,
			ToKind(entry.Kind),
			syntaxes: [.. (entry.Syntaxes ?? []).Select(syntax => new ReferenceSyntax(syntax.Section, syntax.Text, ToParameters(syntax.Parameters)))],
			entry.Description,
			subcommands: [.. (entry.Subcommands ?? []).Select(sub => new ReferenceSubcommand(sub.Name, sub.Text, ToParameters(sub.Parameters)))]
		);
	}

	private static ReferenceParameter[] ToParameters(ParameterEntry[]? parameters) =>
		[.. (parameters ?? []).Select(parameter => new ReferenceParameter(parameter.Label, parameter.FlagPrefix, parameter.Array))];

	private static ReferenceCommandKind ToKind(string? kind)
	{
		return kind switch
		{
			"classic" => ReferenceCommandKind.Classic,
			"ng" => ReferenceCommandKind.Ng,
			"directive" => ReferenceCommandKind.Directive,
			_ => throw new InvalidOperationException($"The command kind '{kind}' is unknown."),
		};
	}

	/// <summary>The base dataset: the documented sections, commands and topics.</summary>
	internal sealed record CommandsFile(SectionEntry[] Sections, CommandEntry[] Commands, TopicEntry[] Topics);

	/// <summary>The overlay of a dialect: the base commands it lacks, and the sections, commands and topics it adds or changes.</summary>
	internal sealed record CommandOverlay(string[]? Removed, SectionEntry[]? Sections, CommandEntry[]? Commands, TopicEntry[]? Topics);

	internal sealed record SectionEntry(string Name, string File, string? Description);

	/// <summary>A command of a dataset. The fields of an entry that changes a base command may be left out, and the fields of one that adds a command may not.</summary>
	internal sealed record CommandEntry(string Name, string? Kind, SyntaxEntry[]? Syntaxes, string? Description, SubcommandEntry[]? Subcommands)
	{
		/// <summary>Gets the base entry with each field that this entry states put in its place, the syntaxes and subcommands one by one.</summary>
		/// <exception cref="InvalidOperationException">A syntax or a subcommand of the change cannot merge into the base entry.</exception>
		internal CommandEntry With(CommandEntry change) =>
			this with
			{
				Kind = change.Kind ?? Kind,
				Syntaxes = SyntaxEntry.Merge(Name, Syntaxes, change.Syntaxes),
				Description = change.Description ?? Description,
				Subcommands = SubcommandEntry.Merge(Subcommands, change.Subcommands),
			};

		/// <summary>Gets this entry as a command that the base lacks, which needs its kind and its syntaxes.</summary>
		internal CommandEntry AsNew()
		{
			if (Kind is null || Syntaxes is null)
				throw new InvalidOperationException($"The overlay adds {Name}, and a command that the base lacks needs its kind and its syntaxes.");

			if (Syntaxes.Any(syntax => syntax.Parameters?.Any(parameter => parameter.At is not null) == true))
				throw new InvalidOperationException($"The overlay adds {Name}, and a command that the base lacks has no base parameter to replace by its index.");

			return this;
		}
	}

	/// <summary>A syntax of a command. The syntax of an overlay names the section whose base syntax it changes.</summary>
	internal sealed record SyntaxEntry(string? Section, string Text, ParameterEntry[]? Parameters)
	{
		/// <summary>
		/// Merges the syntaxes of an overlay into those of the base: the syntax of a section replaces the base syntax of that section
		/// in its place, and a syntax of a section that the base lacks follows the others.
		/// </summary>
		/// <exception cref="InvalidOperationException">
		/// The overlay gives two syntaxes of one section, or a parameter that carries an index without a base syntax to change.
		/// </exception>
		internal static SyntaxEntry[]? Merge(string command, SyntaxEntry[]? baseSyntaxes, SyntaxEntry[]? changes)
		{
			if (changes is null)
				return baseSyntaxes;

			var bySection = new Dictionary<string, SyntaxEntry>(StringComparer.OrdinalIgnoreCase);

			foreach (SyntaxEntry change in changes)
			{
				if (!bySection.TryAdd(change.Section ?? string.Empty, change))
					throw new InvalidOperationException($"The overlay gives two syntaxes of {command} for the section '{change.Section}', and a section holds one.");
			}

			var merged = new List<SyntaxEntry>();

			foreach (SyntaxEntry existing in baseSyntaxes ?? [])
				merged.Add(bySection.Remove(existing.Section ?? string.Empty, out SyntaxEntry? change) ? existing.With(command, change) : existing);

			merged.AddRange(bySection.Values.Select(change => change.AsNew(command)));

			return [.. merged];
		}

		/// <summary>Gets the base syntax with the text that this change states, and its parameters merged one by one.</summary>
		private SyntaxEntry With(string command, SyntaxEntry change) =>
			this with
			{
				Text = change.Text,
				Parameters = ParameterEntry.Merge(command, Section, Parameters, change.Parameters),
			};

		/// <summary>Gets a syntax of a section that the base lacks, which has no base parameter to replace by its index.</summary>
		private SyntaxEntry AsNew(string command) =>
			Parameters?.Any(parameter => parameter.At is not null) == true
				? throw new InvalidOperationException($"The overlay changes a parameter of {command} in the section '{Section}' by its index, and the base has no syntax of that section.")
				: this;
	}

	/// <summary>A subcommand of a command, whose name identifies it.</summary>
	internal sealed record SubcommandEntry(string Name, string Text, ParameterEntry[]? Parameters)
	{
		/// <summary>
		/// Merges the subcommands of an overlay into those of the base: a subcommand replaces the base subcommand of its name in its
		/// place, and a subcommand that the base lacks follows the others.
		/// </summary>
		internal static SubcommandEntry[]? Merge(SubcommandEntry[]? baseSubcommands, SubcommandEntry[]? changes)
		{
			if (changes is null)
				return baseSubcommands;

			Dictionary<string, SubcommandEntry> byName = changes.ToDictionary(change => change.Name, StringComparer.OrdinalIgnoreCase);
			var merged = new List<SubcommandEntry>();

			foreach (SubcommandEntry existing in baseSubcommands ?? [])
				merged.Add(byName.Remove(existing.Name, out SubcommandEntry? change) ? change : existing);

			merged.AddRange(byName.Values);

			return [.. merged];
		}
	}

	/// <summary>
	/// A parameter of a syntax. In the overlay, an <see cref="At"/> index makes it replace the base parameter at that position of the
	/// syntax, and a list without indexes replaces the base list.
	/// </summary>
	internal sealed record ParameterEntry(string Label, string? FlagPrefix, bool Array, int? At = null)
	{
		/// <summary>Merges the parameters of an overlay syntax into those of the base syntax of the same section.</summary>
		/// <exception cref="InvalidOperationException">The list mixes parameters with and without an index, or an index lies outside the base list.</exception>
		internal static ParameterEntry[]? Merge(string command, string? section, ParameterEntry[]? baseParameters, ParameterEntry[]? changes)
		{
			if (changes is null)
				return baseParameters;

			if (changes.All(change => change.At is null))
				return changes;

			if (changes.Any(change => change.At is null))
				throw new InvalidOperationException($"The overlay gives parameters of {command} in the section '{section}' with and without an index, and a list takes one kind.");

			ParameterEntry[] merged = [.. baseParameters ?? []];

			foreach (ParameterEntry change in changes)
			{
				int index = change.At.GetValueOrDefault();

				if ((uint)index >= (uint)merged.Length)
					throw new InvalidOperationException($"The overlay changes parameter {index} of {command} in the section '{section}', and the base syntax has {merged.Length}.");

				merged[index] = change with { At = null };
			}

			return merged;
		}
	}

	internal sealed record TopicEntry(string Name, string Kind, string Description);
}
