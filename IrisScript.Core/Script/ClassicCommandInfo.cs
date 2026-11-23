using IrisScript.Kernel.Syntax;
using IrisScript.Model;

namespace IrisScript.Script;

/// <summary>One classic command of a script section, as the catalog declares it.</summary>
/// <param name="Name">The canonical spelling, with its <c>=</c>, that every message and comparison uses.</param>
/// <param name="SortOrder">
/// The command's index in VB6's emission order table, <c>VetOrdineTag</c> (<c>Module1.bas:5068-5074</c>).
/// </param>
internal sealed record ClassicCommandInfo(string Name, int SortOrder)
{
	/// <summary>Gets the sections that take the command, which the lookups by section read.</summary>
	/// <remarks>
	/// A command of <c>[Level]</c> stands in <c>[Title]</c> too, because both take one set of commands. A command of another section,
	/// such as <c>Security=</c> of <c>[Options]</c>, needs no sort order, tag or layout, which only the lines of a level section use.
	/// </remarks>
	internal IReadOnlyList<ScriptSectionType> Sections { get; init; } = [ScriptSectionType.Level, ScriptSectionType.Title];

	/// <summary>Gets the flag that an <c>[Options]</c> command of the main flags sets when it is enabled, or none.</summary>
	internal ScriptMainFlags MainFlag { get; init; }

	/// <summary>
	/// Gets a value indicating whether the layout of the files writes nothing for the command when the bytes after its tag are
	/// all zero, because the engine reads zero as a value that was never given.
	/// </summary>
	internal bool OmitsZeroPayload { get; init; }

	/// <summary>
	/// Gets a value indicating whether each line of the command stands for itself, so a script may repeat it with other
	/// arguments and no line overrides another.
	/// </summary>
	internal bool RepeatsFreely { get; init; }

	/// <summary>Gets a value indicating whether the first argument of the command names a slot that the emission order follows.</summary>
	internal bool SortsBySlot { get; init; }

	/// <summary>Gets how the encoder writes the command; by default, from its tag and layout.</summary>
	internal ClassicHandler Handler { get; init; }

	/// <summary>Gets the first byte the command writes, or 0 for a command that writes no tag.</summary>
	/// <remarks>
	/// An inventory command adds its item and piece to this base, and a <see cref="ClassicFieldKind.TagOffset"/> field
	/// adds to it.
	/// </remarks>
	internal byte Tag { get; init; }

	/// <summary>Gets the arguments the generic encoder reads, one field per argument in order.</summary>
	internal IReadOnlyList<ClassicField> Layout { get; init; } = [];

	/// <summary>
	/// Gets the level flag the command sets, unless an <c>ENABLED</c>/<c>DISABLED</c> field turns it off.
	/// </summary>
	internal ScriptLevelFlags LevelFlag { get; init; }

	/// <summary>
	/// Gets the inventory kind, which also decides whether the item and piece numbers refine the sort key.
	/// </summary>
	internal ClassicInventoryKind Inventory { get; init; }

	/// <summary>
	/// Gets the number of inventory items or combos the command can name, or 0 for a command
	/// that is not an inventory command.
	/// </summary>
	internal int InventoryCount { get; init; }

	/// <summary>
	/// Gets the most lines of the command that one section may hold, or 0 when the engine sets no limit.
	/// </summary>
	/// <remarks>
	/// An engine that keeps the lines in a table of fixed size writes past it for a line more.
	/// </remarks>
	internal int MaxLines { get; init; }
}
