namespace IrisScript.Script;

/// <summary>Words the diagnostics for a command line that no section builder or encoder accepts.</summary>
internal static class ScriptCommandMessages
{
	/// <summary>Words the error for a command that its section does not know.</summary>
	/// <remarks>
	/// The section is its header, such as <c>[Level]</c>, and the command is as the author wrote it. A suggestion replaces
	/// the advice that follows the command.
	/// </remarks>
	internal static string UnknownCommand(string sectionHeader, string command, string? suggestion = null) =>
		$"Unknown command for {sectionHeader} section: {command}; {(suggestion is null ? "correct its name or remove the line" : $"did you mean {suggestion}?")}";

	/// <summary>Words the error for a command that another dialect knows and the dialect of the run does not.</summary>
	internal static string NotInDialect(string command, string dialect, IEnumerable<string> otherDialects) =>
		$"The command {command} is not available in {dialect}; it is a {string.Join(" or ", otherDialects)} command";
}
