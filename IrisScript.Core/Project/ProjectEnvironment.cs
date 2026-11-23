using IrisScript.Constants;
using IrisScript.Kernel.Diagnostics;
using IrisScript.Ng;
using IrisScript.Plugins;
using IrisScript.Project;

namespace IrisScript;

/// <summary>
/// Holds what a project gives the compiler and the language service besides its scripts: the constants file, the NG command
/// definitions it holds, <c>Objects.h</c> and the plugin scripts, read once as a compile reads them.
/// </summary>
/// <remarks>
/// The dialect of the options decides what the environment reads: the constants file and <c>Objects.h</c> for a dialect with the
/// NG layer, the plugin folder for one with plugins, and the constants file that ships beside the application for a dialect
/// without NG, so an editor tells the NG commands apart. A host that analyzes a project over and over loads the environment
/// once and hands it to each analysis, which then reads none of these inputs again and reports what a plain analysis reports.
/// An analysis loads its own environment when <see cref="IsCurrent"/> fails. An instance never changes, so any thread may read it.
/// </remarks>
public sealed class ProjectEnvironment
{
	private readonly IrisScriptCompilerOptions _options;
	private readonly IReadOnlyDictionary<EnvironmentStep, FindingJournal> _journals;
	private readonly Lazy<CatalogBuild> _catalog;

	internal ProjectEnvironment(
		IrisScriptCompilerOptions options,
		EnvironmentStamp? stamp,
		IReadOnlyDictionary<EnvironmentStep, FindingJournal> journals,
		ConstantsFile constantsFile,
		bool constantsLoaded,
		NgCommandCatalog commands,
		ObjectsHCatalog objectsH,
		IReadOnlyList<PluginScript> pluginScripts
	)
	{
		_options = options;
		Stamp = stamp;
		_journals = journals;

		ConstantsFile = constantsFile;
		ConstantsLoaded = constantsLoaded;
		Commands = commands;
		ObjectsH = objectsH;
		PluginScripts = pluginScripts;

		_catalog = new Lazy<CatalogBuild>(BuildCatalog);
	}

	/// <summary>Gets the stamp that the loading took, or <see langword="null"/> for an environment that a compile loaded for itself.</summary>
	internal EnvironmentStamp? Stamp { get; }

	/// <summary>Gets the constants file of the options, with no lines when it could not be read.</summary>
	internal ConstantsFile ConstantsFile { get; }

	/// <summary>Gets a value indicating whether the lines of <see cref="ConstantsFile"/> were read.</summary>
	internal bool ConstantsLoaded { get; }

	/// <summary>Gets the NG command definitions of the constants file.</summary>
	internal NgCommandCatalog Commands { get; }

	/// <summary>Gets the slot and static names of <c>Objects.h</c>, which are none when the dialect or the options give no file.</summary>
	internal ObjectsHCatalog ObjectsH { get; }

	/// <summary>Gets the plugin scripts that discovery found, in plugin order.</summary>
	internal IReadOnlyList<PluginScript> PluginScripts { get; }

	/// <summary>Reads the environment of a project's options, preferring the files an overlay holds.</summary>
	/// <param name="options">The options of the project.</param>
	/// <param name="overlay">The unsaved files of an editor, or <see langword="null"/> for the disk alone.</param>
	/// <returns>The environment, whose diagnostics a host reads through the language service.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="options"/> is <see langword="null"/>.</exception>
	/// <exception cref="ArgumentOutOfRangeException"><see cref="IrisScriptCompilerOptions.Dialect"/> is not a defined dialect.</exception>
	/// <remarks>
	/// A missing, blank or unreadable input leaves its part empty, and the analysis that takes the environment reports the
	/// finding as a plain analysis does. The stamp of the inputs comes first, so a file that changes while it is read makes
	/// <see cref="IsCurrent"/> fail.
	/// </remarks>
	public static ProjectEnvironment Load(IrisScriptCompilerOptions options, VirtualFileSystem? overlay = null)
	{
		ArgumentNullException.ThrowIfNull(options);
		return ProjectEnvironmentLoader.Load(options, overlay, paths: null, takeStamp: true);
	}

	/// <summary>
	/// Tells whether the environment still holds what the options and the overlay give: the same dialect and four paths, and
	/// each input unchanged on disk or in the overlay.
	/// </summary>
	/// <exception cref="ArgumentNullException"><paramref name="options"/> is <see langword="null"/>.</exception>
	/// <remarks>
	/// A file on disk counts as unchanged while its size and last write time are, and a file of the overlay while its text is;
	/// a plugin script added or removed counts as a change. An environment that a compile loaded for its own run was never
	/// stamped, so it is never current.
	/// </remarks>
	public bool IsCurrent(IrisScriptCompilerOptions options, VirtualFileSystem? overlay = null)
	{
		ArgumentNullException.ThrowIfNull(options);

		return Stamp is not null
			&& options.Dialect == _options.Dialect
			&& EnvironmentPaths.Same(options.ConstantsFilePath, _options.ConstantsFilePath)
			&& EnvironmentPaths.Same(options.EngineDirectory, _options.EngineDirectory)
			&& EnvironmentPaths.Same(options.PluginDirectory, _options.PluginDirectory)
			&& EnvironmentPaths.Same(options.DefaultObjectsHeaderPath ?? string.Empty, _options.DefaultObjectsHeaderPath ?? string.Empty)
			&& EnvironmentStamp.Take(options, overlay, Stamp.Inputs).Equals(Stamp);
	}

	/// <summary>Writes the log lines and the diagnostics that a step recorded to a log and a sink, in the order it recorded them.</summary>
	internal void Replay(EnvironmentStep step, CompilerLog log, DiagnosticSink diagnostics)
	{
		if (_journals.TryGetValue(step, out FindingJournal? journal))
			journal.ReplayTo(log, diagnostics);
	}

	/// <summary>Writes the diagnostics that a step recorded to a sink, and none of its log lines.</summary>
	internal void ReplayDiagnostics(EnvironmentStep step, DiagnosticSink diagnostics)
	{
		if (_journals.TryGetValue(step, out FindingJournal? journal))
			journal.ReplayDiagnosticsTo(diagnostics);
	}

	/// <summary>
	/// Gets the constant catalog of a compile, which the first compile builds from the constants file, <c>Objects.h</c> and the
	/// plugin scripts, and writes what the build reported to a log and a sink.
	/// </summary>
	internal ConstantCatalog ReplayConstantCatalog(CompilerLog log, DiagnosticSink diagnostics)
	{
		CatalogBuild build = _catalog.Value;

		build.Journal.ReplayTo(log, diagnostics);

		return build.Catalog;
	}

	private CatalogBuild BuildCatalog()
	{
		var journal = new FindingJournal();
		return new CatalogBuild(new ConstantCatalog(ConstantsFile, ObjectsH, PluginScripts, journal.Log, journal.Diagnostics), journal);
	}

	private sealed record CatalogBuild(ConstantCatalog Catalog, FindingJournal Journal);
}
