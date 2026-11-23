namespace IrisScript.Script;

/// <summary>How the commands of one compiler differ from the base table of the classic commands.</summary>
/// <remarks>
/// The table of a dialect is the base table with its delta applied in this order: remove, override, shift the opcodes,
/// rename, add. A delta that is empty leaves the base table as it is.
/// </remarks>
internal sealed record ClassicCommandDelta
{
	/// <summary>Gets the canonical names of the commands that the compiler does not know.</summary>
	internal IReadOnlyList<string> Removed { get; init; } = [];

	/// <summary>Gets the changes to a command that the compiler reads differently, each by the name of the command.</summary>
	/// <remarks>
	/// An override states the fields that differ and leaves the others to the base entry, so a change to the base entry reaches the
	/// table of the compiler.
	/// </remarks>
	internal IReadOnlyDictionary<string, Func<ClassicCommandInfo, ClassicCommandInfo>> Overrides { get; init; } =
		new Dictionary<string, Func<ClassicCommandInfo, ClassicCommandInfo>>();

	/// <summary>Gets the first opcode that moves, or 0 when none moves.</summary>
	/// <remarks>
	/// A command whose tag is this opcode or higher moves by <see cref="TagShift"/>, which keeps the order of the tags,
	/// because a compiler that lacks a command also lacks its opcode.
	/// </remarks>
	internal int FirstShiftedTag { get; init; }

	/// <summary>Gets the number that a tag at or above <see cref="FirstShiftedTag"/> moves by.</summary>
	internal int TagShift { get; init; }

	/// <summary>Gets the commands that the compiler names differently, from the base name to the name it uses.</summary>
	/// <remarks>
	/// The base name stays an alias of the renamed command, so a script written for the base name still compiles.
	/// </remarks>
	internal IReadOnlyDictionary<string, string> Renamed { get; init; } = new Dictionary<string, string>();

	/// <summary>Gets the commands that only this compiler knows, with the opcodes it gives them.</summary>
	internal IReadOnlyList<ClassicCommandInfo> Added { get; init; } = [];

	/// <summary>Gets the wrong names that authors are known to write, each with the command that it means.</summary>
	/// <remarks>
	/// A wrong name stays an unknown command, and its error ends with the suggestion.
	/// </remarks>
	internal IReadOnlyDictionary<string, string> Suggestions { get; init; } = new Dictionary<string, string>();
}
