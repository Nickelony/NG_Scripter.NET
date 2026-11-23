using IrisScript.Kernel.Diagnostics;
using IrisScript.Kernel.Runtime;
using IrisScript.Kernel.Syntax;

namespace IrisScript.Script;

/// <summary>Reports a command that no table of its section lists.</summary>
internal static class UnknownCommands
{
	/// <summary>
	/// Reports the command as one that another dialect has in the section, or as unknown to the section.
	/// </summary>
	/// <param name="gate">The gate of the run, whose rules name the dialect.</param>
	/// <param name="diagnostics">The sink that receives the error.</param>
	/// <param name="section">The section that holds the line.</param>
	/// <param name="command">The command as the author wrote it.</param>
	/// <param name="location">The place of the command.</param>
	/// <param name="candidates">The commands of the section, from which a typo finds its suggestion.</param>
	/// <param name="takesNgCommand">
	/// Tells whether a dialect with the NG layer takes a command in a section, or <see langword="null"/> when the section holds
	/// no NG command, as <c>[Language]</c> and the extension sections do.
	/// </param>
	/// <remarks>
	/// A dialect that does not have the command in the section is told apart from the one that has it: only a command that another
	/// dialect has in this very section is "not available" in the dialect of the run, and a dialect without the NG layer reports that
	/// as <see cref="DiagnosticIds.ScriptFeatureNotInDialect"/>. Every other command, in every section and every dialect, is
	/// <see cref="DiagnosticIds.UnknownCommand"/> with the message of its section and the command that the name most likely means. A
	/// dialect with the NG layer keeps its code for a command that a classic dialect alone has.
	/// </remarks>
	internal static void Report(
		DialectGate gate,
		DiagnosticSink diagnostics,
		ScriptSectionType section,
		string command,
		SourceLocation location,
		IEnumerable<string> candidates,
		Func<string, ScriptSectionType, bool>? takesNgCommand = null
	)
	{
		bool hasNg = gate.Allows(DialectFeature.NgCommands);

		string[] others =
		[
			.. DialectProfile
				.All.Where(profile => profile.Classic.CommandSet != gate.Classic.CommandSet && HasCommand(profile, command, section, takesNgCommand))
				.Select(profile => profile.Name),
		];

		if (others.Length > 0)
		{
			string code = hasNg ? DiagnosticIds.UnknownCommand : DiagnosticIds.ScriptFeatureNotInDialect;
			diagnostics.Error(code, ScriptCommandMessages.NotInDialect(command, gate.DialectName, others), location);
			return;
		}

		string? suggestion = CommandSuggestions.Suggest(command, gate.Classic, candidates);

		diagnostics.Error(DiagnosticIds.UnknownCommand, ScriptCommandMessages.UnknownCommand(ScriptSectionHeaders.Of(section), command, suggestion), location);
	}

	private static bool HasCommand(DialectProfile profile, string command, ScriptSectionType section, Func<string, ScriptSectionType, bool>? takesNgCommand) =>
		ClassicCommandCatalog.Contains(command, section, profile.Classic)
		|| (profile.Supports(DialectFeature.NgCommands) && takesNgCommand?.Invoke(command, section) == true);
}
