using IrisScript.Constants;
using IrisScript.Kernel.Diagnostics;
using IrisScript.Kernel.Infrastructure;
using IrisScript.Kernel.Runtime;
using IrisScript.Ng;
using IrisScript.Plugins;

namespace IrisScript.Project;

/// <summary>
/// Reads the constants file, <c>Objects.h</c> and the plugin scripts of a project once, with what the dialect profile takes,
/// into a <see cref="ProjectEnvironment"/>.
/// </summary>
/// <remarks>
/// This is the one reading of these inputs: a compile loads its environment here when it is given none, and the language
/// service loads its own here and keeps it. Each step writes to a journal of its own, so a compile replays the steps in its own
/// order, and an editor replays them in its order, without a second read. The loader never stops at a finding: a path that is
/// missing, blank or unreadable leaves its part empty and its diagnostic in the journal, and the compile that replays the
/// journal fails there as it always did, because its option checks ran first.
/// </remarks>
internal static class ProjectEnvironmentLoader
{
	/// <summary>Reads the environment of a project's options.</summary>
	/// <param name="options">The options of the project.</param>
	/// <param name="overlay">The unsaved files of an editor, or <see langword="null"/> for the disk alone.</param>
	/// <param name="paths">The resolver of the compile that loads the environment, or <see langword="null"/> for one that keeps nothing.</param>
	/// <param name="takeStamp">
	/// <see langword="true"/> to record the state of the inputs first, so <see cref="ProjectEnvironment.IsCurrent"/> can tell a
	/// later request whether to read them again; a compile that keeps its environment for its own run skips it.
	/// </param>
	/// <exception cref="ArgumentOutOfRangeException"><see cref="IrisScriptCompilerOptions.Dialect"/> is not a defined dialect.</exception>
	internal static ProjectEnvironment Load(IrisScriptCompilerOptions options, VirtualFileSystem? overlay, PathResolver? paths, bool takeStamp)
	{
		// The stamp comes first, so a file that changes while it is read makes the next request read it again.
		EnvironmentStamp? stamp = takeStamp ? EnvironmentStamp.Take(options, overlay) : null;
		EnvironmentInputs inputs = stamp?.Inputs ?? EnvironmentInputs.Resolve(options, paths, overlay);
		var profile = DialectProfile.For(options.Dialect);

		var journals = new Dictionary<EnvironmentStep, FindingJournal>();

		ConstantsFile constantsFile = ReadConstants(options, inputs, overlay, journals, out bool constantsLoaded);

		FindingJournal commandsJournal = Journal(journals, EnvironmentStep.Commands);
		var commands = NgCommandCatalog.Parse(constantsFile.Lines, constantsFile.FilePath, commandsJournal.Diagnostics);

		ObjectsHCatalog objectsH = LoadObjectsH(profile, options, inputs, overlay, journals);
		IReadOnlyList<PluginScript> pluginScripts = LoadPlugins(profile, options, inputs, overlay, journals);

		return new ProjectEnvironment(options, stamp, journals, constantsFile, constantsLoaded, commands, objectsH, pluginScripts);
	}

	/// <summary>
	/// Reads the constants file that the options name, or the one that ships beside the application when a dialect without the NG
	/// layer names none.
	/// </summary>
	/// <remarks>
	/// A path that fails its check reports the finding and reads nothing. A compile never meets one, because its option checks
	/// stop it first, so the one journal serves both the compile and the editor.
	/// </remarks>
	private static ConstantsFile ReadConstants(
		IrisScriptCompilerOptions options,
		EnvironmentInputs inputs,
		VirtualFileSystem? overlay,
		Dictionary<EnvironmentStep, FindingJournal> journals,
		out bool loaded
	)
	{
		ConstantsFileReader.ConstantsFileRead read = ConstantsFileReader.Read(
			EnvironmentPaths.EffectiveConstantsFilePath(options),
			inputs.ConstantsFile,
			overlay,
			Journal(journals, EnvironmentStep.ConstantsRead).Diagnostics
		);

		loaded = read.Loaded;
		return read.File;
	}

	private static ObjectsHCatalog LoadObjectsH(
		DialectProfile profile,
		IrisScriptCompilerOptions options,
		EnvironmentInputs inputs,
		VirtualFileSystem? overlay,
		Dictionary<EnvironmentStep, FindingJournal> journals
	)
	{
		FindingJournal journal = Journal(journals, EnvironmentStep.ObjectsH);
		var objectsH = new ObjectsHCatalog(journal.Log, journal.Diagnostics);

		if (profile.Supports(DialectFeature.NgCommands) && CheckFolder(IrisScriptCompilerOptions.CheckEngineFolder(options.EngineDirectory, overlay), journals, EnvironmentStep.EngineCheck))
			objectsH.Load(inputs.ObjectsH, overlay, inputs.DefaultObjectsH);

		return objectsH;
	}

	private static IReadOnlyList<PluginScript> LoadPlugins(
		DialectProfile profile,
		IrisScriptCompilerOptions options,
		EnvironmentInputs inputs,
		VirtualFileSystem? overlay,
		Dictionary<EnvironmentStep, FindingJournal> journals
	)
	{
		FindingJournal journal = Journal(journals, EnvironmentStep.Plugins);

		if (profile.Supports(DialectFeature.Plugins) && CheckFolder(IrisScriptCompilerOptions.CheckPluginFolder(options.PluginDirectory, overlay), journals, EnvironmentStep.PluginCheck))
			return PluginDiscovery.Discover(inputs.PluginFolder, overlay, journal.Log, journal.Diagnostics);

		return [];
	}

	/// <summary>Records a finding of the compiler's folder check, and tells whether the folder is named at all.</summary>
	/// <remarks>
	/// Unlike a compile, which stops at an option error, the loader reads the inputs of a folder that does not exist anyway,
	/// because an editor environment lacks both the folder and what it holds, so each reports in the compiler's own words. Only a
	/// blank path names nothing to read.
	/// </remarks>
	private static bool CheckFolder(CompilerDiagnostic? finding, Dictionary<EnvironmentStep, FindingJournal> journals, EnvironmentStep step)
	{
		if (finding is null)
			return true;

		Journal(journals, step).Diagnostics.Report(finding);
		return finding.Code != DiagnosticIds.OptionPathNotSet;
	}

	private static FindingJournal Journal(Dictionary<EnvironmentStep, FindingJournal> journals, EnvironmentStep step)
	{
		if (!journals.TryGetValue(step, out FindingJournal? journal))
		{
			journal = new FindingJournal();
			journals.Add(step, journal);
		}

		return journal;
	}
}
