using IrisScript.Kernel.Diagnostics;
using IrisScript.Kernel.Infrastructure;
using IrisScript.Kernel.Runtime;
using IrisScript.Kernel.Syntax;
using IrisScript.Model;

namespace IrisScript.Script;

/// <summary>
/// Collects the three file extensions of the <c>[PCExtensions]</c> or the <c>[PSXExtensions]</c> sections of a script.
/// </summary>
/// <remarks>
/// The slots are <c>Level=</c>, <c>FMV=</c> and <c>Cut=</c>,
/// in VB6's order (<c>Module1.bas:4525</c>, <c>5522-5586</c>).
/// </remarks>
internal sealed class ExtensionsSectionBuilder
{
	private readonly DiagnosticSink _diagnostics;
	private readonly ScriptSectionType _section;
	private readonly DialectGate _gate;
	private readonly IReadOnlyList<string> _slotCommands;
	private readonly SettingRecorder _settings;
	private readonly string?[] _extensions = new string?[ParsedScript.ExtensionSlotCount];
	private readonly SourceLocation[] _locations = new SourceLocation[ParsedScript.ExtensionSlotCount];

	/// <remarks>
	/// <paramref name="section"/> is the type of the sections the builder collects, <c>[PCExtensions]</c> or <c>[PSXExtensions]</c>,
	/// and the catalog of the dialect of the <paramref name="gate"/> names their slots.
	/// </remarks>
	internal ExtensionsSectionBuilder(DiagnosticSink diagnostics, ScriptSectionType section, DialectGate gate)
	{
		_diagnostics = diagnostics;
		_section = section;
		_gate = gate;
		_slotCommands = ClassicCommandCatalog.ExtensionSlots(gate.Classic);
		_settings = new SettingRecorder(diagnostics);
	}

	/// <summary>Gets the three extension slots; a slot no line fills is <see langword="null"/>.</summary>
	internal IReadOnlyList<string?> Extensions => _extensions;

	/// <summary>
	/// Gets the location of the command of the line that fills each slot; a slot no line fills points at no line.
	/// </summary>
	internal IReadOnlyList<SourceLocation> Locations => _locations;

	/// <summary>Gets the number of slots the lines fill, each counted once, as VB6 counts them.</summary>
	internal int FilledCount { get; private set; }

	/// <summary>
	/// Gets the location of the first header of the sections the builder collects; none when the script
	/// has no such section.
	/// </summary>
	internal SourceLocation HeaderLocation { get; private set; }

	/// <summary>Records the header line of a section the builder collects; the first header is kept.</summary>
	internal void AddHeader(SourceLocation location)
	{
		if (HeaderLocation == default)
			HeaderLocation = location;
	}

	/// <summary>Adds a command line of an extensions section.</summary>
	/// <returns>
	/// <see langword="true"/> when the line is valid; otherwise, <see langword="false"/>, after an error.
	/// </returns>
	internal bool TryAdd(ScriptCommandLine line)
	{
		int index = FindSlot(line.Command);

		if (index < 0)
		{
			UnknownCommands.Report(_gate, _diagnostics, _section, line.Command, line.CommandLocation, candidates: _slotCommands);
			return false;
		}

		if (
			!ScriptArgumentResolver.CheckArgumentCount(
				diagnostics: _diagnostics,
				args: line.Arguments,
				expected: 1,
				command: line.Command,
				location: line.CommandLocation
			)
		)
		{
			return false;
		}

		if (!_settings.TryRecord(key: _slotCommands[index], value: line.Arguments[0], line))
			return false;

		if (string.IsNullOrEmpty(_extensions[index]))
			FilledCount++;

		_extensions[index] = line.Arguments[0];
		_locations[index] = line.CommandLocation;

		return true;
	}

	private int FindSlot(string command)
	{
		for (int i = 0; i < _slotCommands.Count; i++)
		{
			if (_slotCommands[i].IgnoreCaseEquals(command))
				return i;
		}

		return -1;
	}
}
