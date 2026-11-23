using System.Collections.Frozen;
using IrisScript.Kernel.Diagnostics;
using IrisScript.Kernel.Runtime;
using IrisScript.LanguageService.Environment;
using IrisScript.LanguageService.Reference;
using IrisScript.Ng;
using IrisScript.Plugins;
using IrisScript.Project;

namespace IrisScript.LanguageService;

/// <summary>
/// Holds what a project gives the language service besides its scripts: the constants file, the slot and static names
/// of <c>Objects.h</c> and the plugin constants.
/// </summary>
/// <remarks>
/// It reads each input as a compile reads it, through the overlay of unsaved files, with the compiler's own readers.
/// An instance never changes, so any thread may read it.
/// </remarks>
public sealed class IrisScriptEnvironment
{
	private readonly FrozenDictionary<string, NameKind> _names;
	private readonly NgCommandCatalog _ngCommands;

	private IrisScriptEnvironment(
		ProjectEnvironment project,
		IrisScriptReference reference,
		NgCommandCatalog ngCommands,
		IReadOnlyList<ReferenceSlot> moveables,
		IReadOnlyList<ReferenceSlot> statics,
		IReadOnlyList<ReferencePluginConstant> pluginConstants,
		IReadOnlyList<CompilerDiagnostic> diagnostics,
		bool knowsNames
	)
	{
		Reference = reference;
		Moveables = moveables;
		Statics = statics;
		PluginConstants = pluginConstants;
		Diagnostics = diagnostics;

		Project = project;

		_ngCommands = ngCommands;
		_names = knowsNames ? BuildNames(reference, moveables, statics, pluginConstants) : FrozenDictionary<string, NameKind>.Empty;
	}

	/// <summary>
	/// Gets the project environment that this environment is read from, which a host hands to an analysis so that the compiler
	/// reads the constants file, <c>Objects.h</c> and the plugin scripts no second time.
	/// </summary>
	public ProjectEnvironment Project { get; }

	/// <summary>Gets the reference facts, with the constants of the project's constants file.</summary>
	public IrisScriptReference Reference { get; }

	/// <summary>
	/// Gets the moveable slots of the project's <c>Objects.h</c> in position order, or none without the file.
	/// </summary>
	public IReadOnlyList<ReferenceSlot> Moveables { get; }

	/// <summary>
	/// Gets the static objects of the project's <c>Objects.h</c> in position order, or none without the file.
	/// </summary>
	public IReadOnlyList<ReferenceSlot> Statics { get; }

	/// <summary>Gets the constants of the plugin scripts, in plugin order and then file order.</summary>
	public IReadOnlyList<ReferencePluginConstant> PluginConstants { get; }

	/// <summary>
	/// Gets the problems of the inputs, such as a missing <c>Objects.h</c> or a line of a plugin script that a compile
	/// skips.
	/// </summary>
	/// <remarks>
	/// Most are the warnings and errors that a compile reports about these inputs, with the compiler's own wording, such
	/// as a missing <c>Objects.h</c> or an unreadable plugin folder. A line of the constants file that the service skips,
	/// such as an enemy damage line, is a warning of the service, which no compile reports and which has a code of its
	/// own, such as <see cref="DiagnosticIds.EnemyDamageLineSkipped"/>, and a constant of a plugin that the constants file also
	/// defines is not compared, so the compile's note about it is missing.
	/// </remarks>
	public IReadOnlyList<CompilerDiagnostic> Diagnostics { get; }

	/// <summary>Reads the environment of a project's options, preferring the files an overlay holds.</summary>
	/// <remarks>
	/// <c>Objects.h</c> is read from the engine folder and the plugin scripts from the plugin folder, as a compile
	/// reads them. A missing, blank or unreadable input leaves its part empty, with its diagnostic. A dialect without the NG
	/// layer reads neither, and no name is a constant, but it reads the constants file that ships beside the application when
	/// the options name none, so an NG command in its documents is marked as outside the dialect.
	/// </remarks>
	/// <exception cref="ArgumentOutOfRangeException"><see cref="IrisScriptCompilerOptions.Dialect"/> is not a defined dialect.</exception>
	public static IrisScriptEnvironment Load(IrisScriptCompilerOptions options, VirtualFileSystem? overlay = null)
	{
		ArgumentNullException.ThrowIfNull(options);

		// The project environment reads each input once as a compile reads it, and takes its stamp first, so a file that changes while
		// it is read makes the next request read it again.
		var project = ProjectEnvironment.Load(options, overlay);
		var profile = DialectProfile.For(options.Dialect);
		var log = new CompilerLog(conciseLogging: true);
		var diagnostics = new DiagnosticSink(log);

		// The diagnostics come in the order the inputs are read, and the service's own reading of the constants goes between them.
		project.Replay(EnvironmentStep.ConstantsRead, log, diagnostics);

		var reference = IrisScriptReference.Read(options.Dialect, project.ConstantsFile.FilePath, project.ConstantsFile.Lines, diagnostics);

		project.Replay(EnvironmentStep.Commands, log, diagnostics);
		project.Replay(EnvironmentStep.EngineCheck, log, diagnostics);
		project.Replay(EnvironmentStep.ObjectsH, log, diagnostics);
		project.Replay(EnvironmentStep.PluginCheck, log, diagnostics);
		project.Replay(EnvironmentStep.Plugins, log, diagnostics);

		IReadOnlyList<ReferencePluginConstant> pluginConstants = ReadPluginConstants(project.PluginScripts, diagnostics);

		return new IrisScriptEnvironment(
			project,
			reference,
			project.Commands,
			ToSlots(project.ObjectsH.SlotConstants),
			ToSlots(project.ObjectsH.StaticConstants),
			pluginConstants,
			[.. diagnostics.Recorded],
			knowsNames: profile.Supports(DialectFeature.NgCommands)
		);
	}

	/// <summary>
	/// Tells whether the environment still holds what the options and the overlay give: the same dialect, the same three
	/// paths, and each input unchanged on disk or in the overlay.
	/// </summary>
	/// <remarks>
	/// A file on disk counts as unchanged while its size and last write time are, and a file of the overlay while its
	/// text is; a plugin script added or removed counts as a change.
	/// </remarks>
	public bool IsCurrent(IrisScriptCompilerOptions options, VirtualFileSystem? overlay = null)
	{
		ArgumentNullException.ThrowIfNull(options);
		return Project.IsCurrent(options, overlay);
	}

	/// <summary>
	/// Finds what a name of an expression resolves to, without regard to case, a <c>#DEFINE</c> aside.
	/// </summary>
	internal NameKind Classify(string name) => _names.GetValueOrDefault(name, NameKind.Unknown);

	/// <summary>Finds the definition of an NG command by its name with its <c>=</c>, without regard to case.</summary>
	internal NgCommandDefinition? FindNgCommand(string name) => _ngCommands.Definitions.GetValueOrDefault(name);

	/// <summary>Reads the constants of each plugin script that the compiler's discovery found, with their remarks.</summary>
	private static List<ReferencePluginConstant> ReadPluginConstants(IReadOnlyList<PluginScript> scripts, DiagnosticSink diagnostics)
	{
		var constants = new List<ReferencePluginConstant>();

		foreach (PluginScript script in scripts)
		{
			foreach (ReferenceConstant constant in ConstantsReferenceReader.ReadConstants(script.Lines, script.Path, diagnostics))
				constants.Add(new ReferencePluginConstant(script.Name, constant.Name, constant.Value, constant.Description));
		}

		return constants;
	}

	private static ReferenceSlot[] ToSlots(IReadOnlyDictionary<string, int> names) =>
		[.. names.OrderBy(entry => entry.Value).Select(entry => new ReferenceSlot(entry.Value, entry.Key))];

	/// <summary>
	/// Builds the table of names, where an earlier kind wins as the compiler's resolver finds it: a constant, a plugin
	/// constant, a slot, then a static.
	/// </summary>
	private static FrozenDictionary<string, NameKind> BuildNames(
		IrisScriptReference reference,
		IReadOnlyList<ReferenceSlot> moveables,
		IReadOnlyList<ReferenceSlot> statics,
		IReadOnlyList<ReferencePluginConstant> pluginConstants
	)
	{
		var names = new Dictionary<string, NameKind>(StringComparer.OrdinalIgnoreCase);

		foreach (ReferenceConstant constant in reference.Constants)
			names.TryAdd(constant.Name, NameKind.Constant);

		foreach (ReferencePluginConstant constant in pluginConstants)
			names.TryAdd(constant.Name, NameKind.PluginConstant);

		foreach (ReferenceSlot slot in moveables)
			names.TryAdd(slot.Name, NameKind.Slot);

		foreach (ReferenceSlot slot in statics)
			names.TryAdd(slot.Name, NameKind.Static);

		return names.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);
	}
}
