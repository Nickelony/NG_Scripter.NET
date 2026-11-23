using IrisScript.Kernel.Runtime;
using IrisScript.Kernel.Syntax;
using IrisScript.Model;

namespace IrisScript.Script;

/// <summary>
/// Lays out the bytes of a classic section as the engine of the dialect expects its file, and checks the limits of the
/// tables that the engine keeps the section in.
/// </summary>
/// <remarks>
/// A line reads the same in every dialect, so the layout changes what the compiler writes and never how it reads a line.
/// </remarks>
internal sealed class ClassicSectionLayout
{
	private readonly CompilationRun _run;
	private readonly ClassicRules _rules;

	internal ClassicSectionLayout(CompilationRun run)
	{
		_run = run;
		_rules = run.Dialect.Classic;
	}

	/// <summary>Tells whether a compiled line holds a tag and a payload of zero bytes only, which the rules may omit.</summary>
	internal bool HasZeroPayload(ScriptCommandLine line, List<byte> compiledBytes, int start)
	{
		return _rules.OmitsZeroPayload
			&& ClassicCommandCatalog.TryGet(line.Command, ScriptSectionType.Level, _rules, out ClassicCommandInfo? info)
			&& info.OmitsZeroPayload
			&& compiledBytes.Skip(start + 1).All(value => value == 0);
	}

	/// <summary>Removes the bytes of the lines whose payload is zero, and leaves the ranges of the others as they are.</summary>
	/// <remarks>
	/// The ranges follow the order of the compiled lines, and the lines stay in the repeat check, which counts what the
	/// script wrote.
	/// </remarks>
	internal static void RemoveZeroPayloads(List<byte> compiledBytes, List<(int Start, int Length)> ranges, HashSet<int> zeroPayloads)
	{
		foreach (int index in zeroPayloads.OrderByDescending(index => ranges[index].Start))
			compiledBytes.RemoveRange(ranges[index].Start, ranges[index].Length);
	}

	/// <summary>Reports each command that a section holds on more lines than the engine takes.</summary>
	/// <returns><see langword="false"/> when a command has too many lines; otherwise, <see langword="true"/>.</returns>
	internal bool TryCheckLineLimits(ParsedSection section)
	{
		bool success = true;

		IEnumerable<IGrouping<ClassicCommandInfo, ScriptCommandLine>> limited = section
			.ClassicLines.Select(line => (Line: line, Found: ClassicCommandCatalog.TryGet(line.Command, ScriptSectionType.Level, _rules, out ClassicCommandInfo? info), Info: info))
			.Where(entry => entry.Found && entry.Info!.MaxLines > 0)
			.GroupBy(entry => entry.Info!, entry => entry.Line);

		foreach (IGrouping<ClassicCommandInfo, ScriptCommandLine> lines in limited)
		{
			int maximum = lines.Key.MaxLines;

			if (lines.Count() <= maximum)
				continue;

			_run.Diagnostics.Error(
				DiagnosticIds.CommandLinesTooMany,
				$"The {lines.Key.Name} command appears {lines.Count()} times in the [{section.SectionType}] section, and the engine takes at most {maximum}; remove the extra lines",
				lines.ElementAt(maximum).CommandLocation
			);

			success = false;
		}

		return success;
	}
}
