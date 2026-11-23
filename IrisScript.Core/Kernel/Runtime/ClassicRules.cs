namespace IrisScript.Kernel.Runtime;

/// <summary>Which classic commands a dialect has, and how its engine lays out the classic files.</summary>
/// <remarks>
/// Every dialect reads a line as TRNG does, so the rules hold no reading: they name the command table of the dialect and
/// the layout and the limits of the files that its engine loads. No step of the compile asks which dialect it compiles.
/// </remarks>
internal sealed record ClassicRules
{
	/// <summary>Gets the rules of TRNG, which are those of TR4 with the commands of the NG layer and without <c>Weather=</c>.</summary>
	internal static ClassicRules Trng { get; } =
		new()
		{
			CommandSet = ClassicCommandSet.Trng,
			PublishesMainLanguageOnly = true,
		};

	/// <summary>Gets the rules of TR4, which lay out the files as the DOS <c>script.exe</c> wrote them.</summary>
	internal static ClassicRules Tr4 { get; } =
		new()
		{
			CommandSet = ClassicCommandSet.Tr4,
			DefaultInputTimeOut = 1800,
			PadsLevelNames = true,
			FloorsLensFlareCoordinates = true,
			OmitsZeroPayload = true,
			SortsSlotCommandsBySlot = true,
			SortsCommandsStably = true,
			AddsEmptyTitle = true,
		};

	/// <summary>Gets the rules of TR5, which are those of TR4 with the commands and the limits of the TR5 engine.</summary>
	/// <remarks>
	/// The engine holds the names of its levels in a table of 40 entries, and it reads the language file by a string count that
	/// is built into it, which the language file of a shipped build confirms.
	/// </remarks>
	internal static ClassicRules Tr5 { get; } =
		Tr4 with
		{
			CommandSet = ClassicCommandSet.Tr5,
			MaxSections = 40,
			LanguageStringCount = 309,
		};

	/// <summary>Gets the set of classic commands the dialect has.</summary>
	internal ClassicCommandSet CommandSet { get; init; }

	/// <summary>
	/// Gets a value indicating whether a script without a <c>[Title]</c> section gets an empty first section, which a section
	/// that holds only its end byte fills.
	/// </summary>
	internal bool AddsEmptyTitle { get; init; }

	/// <summary>Gets the <c>InputTimeOut=</c> value of a script that gives none.</summary>
	internal int DefaultInputTimeOut { get; init; }

	/// <summary>Gets a value indicating whether the level names table is padded to an even length.</summary>
	internal bool PadsLevelNames { get; init; }

	/// <summary>
	/// Gets a value indicating whether a command that flags <c>ClassicCommandInfo.OmitsZeroPayload</c> writes
	/// nothing when the bytes after its tag are all zero.
	/// </summary>
	internal bool OmitsZeroPayload { get; init; }

	/// <summary>
	/// Gets a value indicating whether the lines of a command that flags <c>ClassicCommandInfo.SortsBySlot</c>
	/// sort by their slot, instead of keeping the unstable order of the lines that share one sort key.
	/// </summary>
	internal bool SortsSlotCommandsBySlot { get; init; }

	/// <summary>
	/// Gets a value indicating whether lines that share a sort key keep the order of the script, instead of the order that
	/// the exchange sort of VB6 leaves them in, which reverses them when a line of a lower key follows.
	/// </summary>
	internal bool SortsCommandsStably { get; init; }

	/// <summary>
	/// Gets a value indicating whether a <c>LensFlare=</c> coordinate divides by 256 rounding down, as a shift does, instead
	/// of toward zero.
	/// </summary>
	/// <remarks>
	/// This is how the stored word is computed from the value, and neither rounding gives the value of the line back.
	/// </remarks>
	internal bool FloorsLensFlareCoordinates { get; init; }

	/// <summary>
	/// Gets a value indicating whether a compile ships one main language and removes the language files of the engine folder
	/// that it no longer lists, instead of shipping every language.
	/// </summary>
	internal bool PublishesMainLanguageOnly { get; init; }

	/// <summary>
	/// Gets the most sections the engine holds in its table of levels, the empty title that the rules add included, or 0 when
	/// only the byte of the section count limits it.
	/// </summary>
	internal int MaxSections { get; init; }

	/// <summary>
	/// Gets the number of strings that the engine reads from a language file, the three tables together, or 0 when the engine
	/// reads the count from the file.
	/// </summary>
	internal int LanguageStringCount { get; init; }
}
