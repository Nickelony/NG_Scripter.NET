using System.Collections.Frozen;
using System.Diagnostics.CodeAnalysis;
using IrisScript.Kernel.Syntax;

namespace IrisScript.Script;

/// <summary>The classic commands of one compiler, each in the sections that take it: the base table with its delta applied.</summary>
/// <remarks>
/// A table never changes, so the catalog composes each once and any thread may read it.
/// </remarks>
internal sealed class ClassicCommandTable
{
	private readonly FrozenDictionary<ScriptSectionType, FrozenDictionary<string, ClassicCommandInfo>> _bySection;
	private readonly FrozenDictionary<ScriptSectionType, IReadOnlyList<ClassicCommandInfo>> _inSection;
	private readonly FrozenDictionary<string, string> _suggestions;

	private ClassicCommandTable(
		IReadOnlyList<ClassicCommandInfo> commands,
		Dictionary<ScriptSectionType, Dictionary<string, ClassicCommandInfo>> bySection,
		IReadOnlyDictionary<string, string> suggestions
	)
	{
		Commands = commands;

		_bySection = bySection.ToFrozenDictionary(entry => entry.Key, entry => entry.Value.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase));

		_inSection = commands
			.SelectMany(info => info.Sections.Select(section => (section, info)))
			.GroupBy(entry => entry.section, entry => entry.info)
			.ToFrozenDictionary(group => group.Key, group => (IReadOnlyList<ClassicCommandInfo>)[.. group]);

		_suggestions = suggestions.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);
	}

	/// <summary>Gets the commands of every section in their canonical names, without the aliases; a name that two sections take is listed for each.</summary>
	internal IReadOnlyList<ClassicCommandInfo> Commands { get; }

	/// <summary>Composes the table of a compiler from the base table and its delta.</summary>
	/// <remarks>
	/// The delta reads and changes the commands of <c>[Level]</c> and <c>[Title]</c>, and the commands of the other sections stay as
	/// the base table has them, so <c>Cut=</c> of <c>[PCExtensions]</c> is no <c>Cut=</c> of <c>[Level]</c>. A command that the delta adds
	/// stands in the sections that it names.
	/// </remarks>
	/// <exception cref="InvalidOperationException">
	/// The delta removes, overrides or renames a name that is no command of <c>[Level]</c> in the base table, or suggests a command that
	/// the composed table lacks, so a mistyped key fails when the table is first used rather than changing nothing.
	/// </exception>
	internal static ClassicCommandTable Compose(IEnumerable<ClassicCommandInfo> baseCommands, ClassicCommandDelta delta)
	{
		ClassicCommandInfo[] baseTable = [.. baseCommands];

		RequireLevelCommands(baseTable, "removes", delta.Removed);
		RequireLevelCommands(baseTable, "overrides", delta.Overrides.Keys);
		RequireLevelCommands(baseTable, "renames", delta.Renamed.Keys);

		var removed = new HashSet<string>(delta.Removed, StringComparer.OrdinalIgnoreCase);
		var overrides = new Dictionary<string, Func<ClassicCommandInfo, ClassicCommandInfo>>(delta.Overrides, StringComparer.OrdinalIgnoreCase);

		var commands = new List<ClassicCommandInfo>();
		var bySection = new Dictionary<ScriptSectionType, Dictionary<string, ClassicCommandInfo>>();

		foreach (ClassicCommandInfo info in baseTable)
		{
			if (!info.Sections.Contains(ScriptSectionType.Level))
			{
				Add(commands, bySection, info, info.Name);
				continue;
			}

			if (removed.Contains(info.Name))
				continue;

			ClassicCommandInfo current = overrides.TryGetValue(info.Name, out Func<ClassicCommandInfo, ClassicCommandInfo>? change) ? change(info) : info;

			if (delta.FirstShiftedTag > 0 && current.Tag >= delta.FirstShiftedTag)
				current = current with { Tag = (byte)(current.Tag + delta.TagShift) };

			if (delta.Renamed.TryGetValue(info.Name, out string? renamed))
			{
				current = current with { Name = renamed };
				Add(commands, bySection, current, info.Name);
				continue;
			}

			Add(commands, bySection, current, current.Name);
		}

		foreach (ClassicCommandInfo info in delta.Added)
			Add(commands, bySection, info, info.Name);

		foreach ((string wrongName, string suggestion) in delta.Suggestions)
		{
			if (!commands.Any(info => info.Name.Equals(suggestion, StringComparison.OrdinalIgnoreCase)))
				throw new InvalidOperationException($"The delta suggests {suggestion} for {wrongName}, and no command of the composed table has that name.");
		}

		return new ClassicCommandTable(commands, bySection, delta.Suggestions);
	}

	private static void RequireLevelCommands(ClassicCommandInfo[] baseTable, string action, IEnumerable<string> names)
	{
		foreach (string name in names)
		{
			bool known = baseTable.Any(info => info.Sections.Contains(ScriptSectionType.Level) && info.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

			if (!known)
				throw new InvalidOperationException($"The delta {action} {name}, and the base table has no command of that name in [Level].");
		}
	}

	/// <summary>Lists the commands of a section by their canonical names, in the order the catalog declares them.</summary>
	/// <returns>The commands, or none for a section that takes no classic command.</returns>
	internal IReadOnlyList<ClassicCommandInfo> InSection(ScriptSectionType section) => _inSection.GetValueOrDefault(section, []);

	/// <summary>Finds a command or an alias of a section without regard to case, as VB6 matches commands (<c>Option Compare Text</c>).</summary>
	internal bool TryGet(string command, ScriptSectionType section, [NotNullWhen(true)] out ClassicCommandInfo? info)
	{
		if (_bySection.TryGetValue(section, out FrozenDictionary<string, ClassicCommandInfo>? names))
			return names.TryGetValue(command, out info);

		info = null;
		return false;
	}

	/// <summary>Finds the command that the delta suggests for a wrong name, without regard to case.</summary>
	internal bool TryGetSuggestion(string command, [NotNullWhen(true)] out string? suggestion) => _suggestions.TryGetValue(command, out suggestion);

	/// <summary>Records a command in the list and in each of its sections, by its canonical name and by the name a script may write instead.</summary>
	private static void Add(
		List<ClassicCommandInfo> commands,
		Dictionary<ScriptSectionType, Dictionary<string, ClassicCommandInfo>> bySection,
		ClassicCommandInfo info,
		string writtenName
	)
	{
		commands.Add(info);

		foreach (ScriptSectionType section in info.Sections)
		{
			if (!bySection.TryGetValue(section, out Dictionary<string, ClassicCommandInfo>? names))
				bySection[section] = names = new Dictionary<string, ClassicCommandInfo>(StringComparer.OrdinalIgnoreCase);

			names[info.Name] = info;
			names[writtenName] = info;
		}
	}
}
