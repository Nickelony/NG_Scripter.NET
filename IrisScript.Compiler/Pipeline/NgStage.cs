using System.Collections.Frozen;
using IrisScript.Constants;
using IrisScript.Kernel.Diagnostics;
using IrisScript.Kernel.Infrastructure;
using IrisScript.Kernel.Runtime;
using IrisScript.Model;
using IrisScript.Ng;
using IrisScript.Plugins;
using IrisScript.Project;

namespace IrisScript.Pipeline;

/// <summary>
/// The NG stage of a TRNG compile: it reads the constants file, <c>Objects.h</c> and the plugins, compiles the NG lines
/// and encodes the NG header.
/// </summary>
/// <remarks>
/// It builds the run's constant catalog, plugin registry and evaluator once.
/// </remarks>
internal sealed class NgStage : INgStage
{
	private readonly CompilationRun _run;
	private readonly NgCommandCatalog _commandCatalog;
	private readonly ObjectsHCatalog _objectsH;
	private readonly PluginRegistry _plugins;
	private readonly NgHeaderEncoder _headerEncoder;

	private NgStage(
		CompilationRun run,
		NgCommandCatalog commandCatalog,
		ObjectsHCatalog objectsH,
		PluginRegistry plugins,
		ExpressionEvaluator evaluator,
		double? deterministicSeed
	)
	{
		_run = run;
		_commandCatalog = commandCatalog;
		_objectsH = objectsH;
		_plugins = plugins;

		Evaluator = evaluator;
		CommandNames = commandCatalog.Definitions.Keys.ToFrozenSet(StringComparer.OrdinalIgnoreCase);
		_headerEncoder = new NgHeaderEncoder(logger: run.Logger, diagnostics: run.Diagnostics, deterministicSeed, timerSeconds: run.TimerSeconds);
	}

	public ExpressionEvaluator Evaluator { get; }

	public IReadOnlySet<string> CommandNames { get; }

	/// <summary>
	/// Replays what the project environment recorded about the constants file, <c>Objects.h</c> and the plugins, and builds the
	/// tables and readers of the run: the NG command definitions, the plugins, the constant catalog and the evaluator.
	/// </summary>
	/// <returns>The stage, or <see langword="null"/> after an error.</returns>
	/// <remarks>
	/// The environment read each input once, and the stage replays the steps in the order a compile always reported them: the read
	/// of the constants file, the warning about the language <c>.dat</c> files that NG Center would copy, the parse of the NG
	/// command definitions, <c>Objects.h</c>, the plugins and the constant catalog.
	/// </remarks>
	internal static NgStage? TryCreate(AnalysisContext context, ProjectEnvironment environment)
	{
		CompilationRun run = context.Run;

		environment.Replay(EnvironmentStep.ConstantsRead, run.Logger, run.Diagnostics);

		if (!environment.ConstantsLoaded)
			return null;

		WarnAboutLanguageDatFiles(context);

		// The stage replays the parse of the definition table so the Constants format has no dependency on the NG format.
		environment.Replay(EnvironmentStep.Commands, run.Logger, run.Diagnostics);

		NgCommandCatalog commandCatalog = environment.Commands;

		if (commandCatalog.Definitions.Count == 0)
		{
			run.Diagnostics.Error(
				DiagnosticIds.NgCommandDefinitionsMissing,
				$"No NG command definitions were found in: {environment.ConstantsFile.FilePath}",
				SourceLocation.InFile(environment.ConstantsFile.FilePath)
			);

			return null;
		}

		environment.Replay(EnvironmentStep.ObjectsH, run.Logger, run.Diagnostics);
		environment.Replay(EnvironmentStep.Plugins, run.Logger, run.Diagnostics);

		var plugins = new PluginRegistry(
			scripts: environment.PluginScripts,
			engineDirectory: context.Paths.EngineDirectory,
			paths: run.PathResolver,
			logger: run.Logger,
			diagnostics: run.Diagnostics
		);

		ConstantCatalog catalog = environment.ReplayConstantCatalog(run.Logger, run.Diagnostics);
		var evaluator = new ExpressionEvaluator(new ConstantResolver(run.Defines, catalog, plugins).Resolve);

		return new NgStage(run, commandCatalog, environment.ObjectsH, plugins, evaluator, context.Options.DeterministicSeed);
	}

	public void DeclarePlugins(IEnumerable<NgLine> pluginLines)
	{
		foreach (NgLine pluginLine in pluginLines)
			_plugins.Declare(pluginLine);
	}

	public NgScriptModel Compile(ParsedScript parsed, LanguageData firstLanguage, CancellationToken token)
	{
		var compiler = new NgScriptCompiler(
			_run,
			commandCatalog: _commandCatalog,
			evaluator: Evaluator,
			objectsH: _objectsH,
			plugins: _plugins,
			firstLanguage
		);

		return compiler.Compile(parsed, token);
	}

	public NgHeaderEncodingResult? EncodeHeader(ScriptModel scriptModel) => _headerEncoder.Encode(scriptModel);

	/// <summary>
	/// Warns about the language <c>.dat</c> files VB6 leaves in the script folder, where this compiler writes none.
	/// </summary>
	/// <remarks>
	/// NG Center's language switch copies the selected one to an engine folder lacking it (Principale.frm:2654-2690),
	/// so a stale one can reach the game.
	/// </remarks>
	private static void WarnAboutLanguageDatFiles(AnalysisContext context)
	{
		string scriptDirectory = context.Paths.ScriptDirectory;

		if (!Directory.Exists(scriptDirectory))
			return;

		string[] names;

		try
		{
			names =
			[
				.. Directory
					.EnumerateFiles(scriptDirectory)
					.Select(Path.GetFileName)
					.OfType<string>()
					.Where(name => Path.GetExtension(name).IgnoreCaseEquals(".dat") && !name.IgnoreCaseEquals(CompilerFileNames.ScriptDat))
					.Order(StringComparer.OrdinalIgnoreCase),
			];
		}
		catch (Exception ex) when (ex.IsFileAccessFault())
		{
			context.Run.Diagnostics.Warning(
				DiagnosticIds.ScriptFolderUnlistable,
				$"Could not list the script folder, so it is not checked for language .dat files: {ex.Reason()}",
				exception: ex
			);

			return;
		}

		if (names.Length > 0)
		{
			context.Run.Diagnostics.Warning(
				DiagnosticIds.StaleLanguageDatFiles,
				$"The script folder holds {string.Join(", ", names)}, which NG Center's language switch copies into the engine folder, so a stale language can reach the game; delete them"
			);
		}
	}
}
