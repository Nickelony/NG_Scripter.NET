using System.Collections.Frozen;
using System.Diagnostics.CodeAnalysis;
using IrisScript.Constants;
using IrisScript.Kernel.Diagnostics;
using IrisScript.LanguageService.Reference;

namespace IrisScript.LanguageService;

/// <summary>
/// Holds the reference facts of IrisScript for one dialect: the commands, sections and help texts of the embedded dataset of the
/// dialect, and what <c>scripter_constants.txt</c> holds.
/// </summary>
/// <remarks>
/// The documentation is the base dataset merged with the overlay of the dialect, so a command that the dialect lacks has no entry, and
/// which commands exist is the compiler's catalog to say. The constants file stays the only source of the constants, the enemy damages, the scancodes and the placeholders,
/// read as a compile reads it. An instance never changes, so any thread may read it.
/// </remarks>
public sealed class IrisScriptReference
{
	private readonly FrozenDictionary<string, ReferenceCommand> _commands;
	private readonly FrozenDictionary<string, ReferenceConstant> _constants;

	private IrisScriptReference(
		IrisScriptDialect dialect,
		CommandData commandData,
		ReferenceData data,
		ConstantsContent constants,
		IReadOnlyList<CompilerDiagnostic> diagnostics
	)
	{
		Dialect = dialect;
		Sections = commandData.Sections;
		Commands = commandData.Commands;
		Topics = commandData.Topics;
		Ocbs = data.Ocbs;
		Sounds = data.Sounds;
		DefaultMoveables = data.Moveables;
		DefaultStatics = data.Statics;
		Constants = constants.Constants;
		EnemyDamages = constants.EnemyDamages;
		Scancodes = constants.Scancodes;
		Placeholders = constants.Placeholders;
		Diagnostics = diagnostics;

		_commands = commandData.Commands.ToFrozenDictionary(command => command.Name, StringComparer.OrdinalIgnoreCase);
		_constants = constants.Constants.ToFrozenDictionary(constant => constant.Name, StringComparer.OrdinalIgnoreCase);
	}

	/// <summary>Gets the dialect whose documentation the reference holds.</summary>
	public IrisScriptDialect Dialect { get; }

	/// <summary>Gets the sections of a script and of a language file, script sections first.</summary>
	public IReadOnlyList<ReferenceSection> Sections { get; }

	/// <summary>Gets the commands and directives, the classic ones first, each kind in name order.</summary>
	public IReadOnlyList<ReferenceCommand> Commands { get; }

	/// <summary>Gets the help topics that explain several commands.</summary>
	public IReadOnlyList<ReferenceTopic> Topics { get; }

	/// <summary>Gets the constants of the constants file in file order, each with the value a compile reads.</summary>
	public IReadOnlyList<ReferenceConstant> Constants { get; }

	/// <summary>Gets the enemies whose damage <c>Enemy=</c> sets, in file order.</summary>
	public IReadOnlyList<EnemyDamage> EnemyDamages { get; }

	/// <summary>Gets the keyboard scancodes in file order.</summary>
	public IReadOnlyList<ReferenceScancode> Scancodes { get; }

	/// <summary>Gets the variable placeholders in file order.</summary>
	public IReadOnlyList<ReferencePlaceholder> Placeholders { get; }

	/// <summary>Gets the objects whose OCB setting the help explains.</summary>
	public IReadOnlyList<ReferenceOcb> Ocbs { get; }

	/// <summary>Gets the sound effects of the stock sound map, in index order.</summary>
	public IReadOnlyList<ReferenceSound> Sounds { get; }

	/// <summary>Gets the moveable slots of the stock <c>Objects.h</c> as the compiler reads it, in index order.</summary>
	/// <remarks>
	/// The list ends with the sentinel <c>NUMBER_OBJECTS</c>, as the compiler's catalog of a project does, because a script
	/// may write the name. A test holds the list to the compiler's reading of the stock file.
	/// </remarks>
	public IReadOnlyList<ReferenceSlot> DefaultMoveables { get; }

	/// <summary>Gets the static objects of the stock <c>Objects.h</c> as the compiler reads it, in index order.</summary>
	/// <remarks>
	/// The list ends with the sentinel <c>NUMBER_STATIC_OBJECTS</c>, which the compiler's catalog lists too.
	/// </remarks>
	public IReadOnlyList<ReferenceSlot> DefaultStatics { get; }

	/// <summary>
	/// Gets the problems the constants file holds, such as a line a compile skips, or the failure to read it.
	/// </summary>
	public IReadOnlyList<CompilerDiagnostic> Diagnostics { get; }

	/// <summary>Reads the reference facts of a dialect with the constants of a <c>scripter_constants.txt</c> file.</summary>
	/// <param name="constantsFilePath">The path of the <c>scripter_constants.txt</c> file.</param>
	/// <param name="dialect">
	/// The dialect whose commands the reference documents. It has no default, because a reference of the wrong dialect documents
	/// other commands than the service of the dialect offers, and <see cref="IrisScriptLanguageService.GetCommands"/> rejects it.
	/// </param>
	/// <remarks>
	/// A file that does not exist leaves the facts of the constants file empty, with the compiler's error in
	/// <see cref="Diagnostics"/>, and a file that cannot be read does the same with an error that keeps the exception.
	/// </remarks>
	/// <exception cref="ArgumentOutOfRangeException"><paramref name="dialect"/> is not a defined dialect.</exception>
	public static IrisScriptReference Load(string constantsFilePath, IrisScriptDialect dialect)
	{
		ArgumentNullException.ThrowIfNull(constantsFilePath);
		return Load(constantsFilePath, dialect, overlay: null);
	}

	/// <summary>
	/// Reads the reference facts, taking the text of the constants file from an overlay when it holds the file.
	/// </summary>
	internal static IrisScriptReference Load(string constantsFilePath, IrisScriptDialect dialect, VirtualFileSystem? overlay)
	{
		var diagnostics = new DiagnosticSink(new CompilerLog(conciseLogging: true));
		ConstantsFileReader.ConstantsFileRead read = ConstantsFileReader.Read(constantsFilePath, overlay, diagnostics);

		return Read(dialect, read.File.FilePath, read.File.Lines, diagnostics);
	}

	/// <summary>
	/// Reads the reference facts from the lines of a constants file that the caller read, reporting to its sink, whose
	/// diagnostics the reference keeps.
	/// </summary>
	internal static IrisScriptReference Read(IrisScriptDialect dialect, string constantsFilePath, IReadOnlyList<string> lines, DiagnosticSink diagnostics)
	{
		var content = ConstantsContent.Read(lines, constantsFilePath, diagnostics);
		return new IrisScriptReference(dialect, CommandDocsReader.CommandsOf(dialect), ReferenceDataReader.Shared, content, [.. diagnostics.Recorded]);
	}

	/// <summary>
	/// Finds a command or directive by its name, without regard to case, with or without its <c>=</c>.
	/// </summary>
	public bool TryGetCommand(string name, [NotNullWhen(true)] out ReferenceCommand? command)
	{
		ArgumentNullException.ThrowIfNull(name);
		return _commands.TryGetValue(name.EndsWith('=') ? name[..^1] : name, out command);
	}

	/// <summary>Finds a constant of the constants file by its name, without regard to case.</summary>
	public bool TryGetConstant(string name, [NotNullWhen(true)] out ReferenceConstant? constant)
	{
		ArgumentNullException.ThrowIfNull(name);
		return _constants.TryGetValue(name, out constant);
	}

	private sealed record ConstantsContent(
		IReadOnlyList<ReferenceConstant> Constants,
		IReadOnlyList<EnemyDamage> EnemyDamages,
		IReadOnlyList<ReferenceScancode> Scancodes,
		IReadOnlyList<ReferencePlaceholder> Placeholders
	)
	{
		internal static ConstantsContent Read(IReadOnlyList<string> lines, string filePath, DiagnosticSink diagnostics)
		{
			return new ConstantsContent(
				ConstantsReferenceReader.ReadConstants(lines, filePath, diagnostics),
				ConstantsReferenceReader.ReadEnemyDamages(lines, filePath, diagnostics),
				ConstantsReferenceReader.ReadScancodes(lines, filePath, diagnostics),
				ConstantsReferenceReader.ReadPlaceholders(lines, filePath, diagnostics)
			);
		}
	}
}
