using IrisScript.Kernel.Diagnostics;
using IrisScript.Kernel.Runtime;
using IrisScript.Kernel.Syntax;
using IrisScript.Model;
using IrisScript.Ng;
using IrisScript.Project;
using IrisScript.Script;

namespace IrisScript.Pipeline;

/// <summary>
/// Validates, parses, NG-compiles and composes the outputs of a compilation, without writing a file.
/// </summary>
/// <remarks>
/// The NG stage builds the run's constant catalog, plugin registry and evaluator once; <see cref="IrisScriptCompiler"/> owns
/// the run lifecycle and publication.
/// </remarks>
internal static class ScriptAnalyzer
{
	/// <summary>Runs the analysis phase and returns a self-contained result.</summary>
	/// <returns>
	/// The success flag, the diagnostics and the log, and the composed outputs when no error was reported.
	/// </returns>
	/// <remarks>
	/// The script model is set once the NG lines compile, even when the languages then fail to parse. The language data
	/// and the main language file are set once the languages parse.
	/// </remarks>
	internal static AnalysisResult Analyze(
		CompilationRun run,
		IrisScriptCompilerOptions options,
		VirtualFileSystem? overlay,
		ProjectEnvironment? environment,
		CancellationToken token
	)
	{
		// A canceled call throws whatever its options hold, so a caller never mistakes a cancellation for an invalid script folder.
		token.ThrowIfCancellationRequested();

		AnalysisPaths? paths = ValidatePrerequisites(run, options, overlay);

		if (paths is null)
			return CreateFailResult(run);

		var context = new AnalysisContext(run, options, paths, overlay, token);

		INgStage? ng = run.Dialect.Supports(DialectFeature.NgCommands) ? NgStage.TryCreate(context, ChooseEnvironment(context, environment)) : NoNgStage.Instance;

		if (ng is null)
			return CreateFailResult(run);

		ParsedScript? parsed = ParseScriptFile(context, ng, takesNgCommand: TakesNgCommandOf(context, environment));

		if (parsed is null)
			return CreateFailResult(run);

		// NG string arguments resolve against the first language, so it is parsed, once and through the overlay, before the NG lines compile,
		// whatever section the [Language] section follows, as VB6 does (Module1.bas:5655).
		var languages = new LanguageSet(context);

		string firstLanguageFile = parsed.LanguageFiles[0];

		LanguageData? firstLanguageData = languages.ParseLanguageFile(firstLanguageFile, parsed.LanguageFileLocations[0]);

		if (firstLanguageData is null)
			return CreateFailResult(run);

		var scriptModel = new ScriptModel(parsed, ng.Compile(parsed, firstLanguageData, token));

		LanguageSet.ParseResult? languageResult = languages.Parse(scriptModel, firstLanguageFile, firstLanguageData);

		if (languageResult is null)
			return CreateFailResult(run) with { ScriptModel = scriptModel };

		// The outputs compose here rather than in the compile, so an analysis reports every error a compile finds; the classic sections compile
		// with the evaluator that read the rest of the script.
		token.ThrowIfCancellationRequested();

		var composer = new OutputComposer(run, ng, engineDirectory: paths.EngineDirectory, overlay);

		CompiledOutputs? outputs = composer.Compose(scriptModel, languageResult.AllLanguageData, languageResult.MainLanguageFile);

		// The last check, so a request canceled while the outputs compose returns canceled; nothing after it can be canceled.
		token.ThrowIfCancellationRequested();

		bool hasErrors = run.Diagnostics.HasErrors();

		run.Logger.Log(hasErrors ? "******** ANALYSIS FAILED ********" : "******** ANALYSIS COMPLETED ********");

		return BuildAnalysisResult(run, success: !hasErrors, scriptModel, languageResult) with
		{
			Outputs = hasErrors ? null : outputs,
		};
	}

	/// <summary>
	/// Gives a dialect without the NG layer the means to tell an NG command of another dialect from a mistyped name, or gives
	/// <see langword="null"/> to a dialect that has the layer.
	/// </summary>
	/// <remarks>
	/// The environment loads when the first unknown command asks, so a script that holds none reads no constants file, and a missing or
	/// unreadable file leaves every name unknown.
	/// </remarks>
	private static Func<string, ScriptSectionType, bool>? TakesNgCommandOf(AnalysisContext context, ProjectEnvironment? given)
	{
		if (context.Run.Dialect.Supports(DialectFeature.NgCommands))
			return null;

		var commands = new Lazy<NgCommandCatalog>(() => ChooseEnvironment(context, given).Commands);

		return (command, section) => commands.Value.Takes(command, section);
	}

	/// <summary>
	/// Takes the project environment that a host loaded when it still holds what the options and the overlay give, and loads one for
	/// this run otherwise.
	/// </summary>
	/// <remarks>
	/// The environment a run loads for itself reads through the run's resolver and takes no stamp, because nothing reuses it.
	/// </remarks>
	private static ProjectEnvironment ChooseEnvironment(AnalysisContext context, ProjectEnvironment? given) =>
		given is not null && given.IsCurrent(context.Options, context.Overlay)
			? given
			: ProjectEnvironmentLoader.Load(context.Options, context.Overlay, context.Run.PathResolver, takeStamp: false);

	/// <summary>
	/// Reports the findings of <see cref="IrisScriptCompilerOptions.Validate()"/> and checks that <c>Script.txt</c> exists,
	/// after resolving the paths segment by segment to their on-disk casing.
	/// </summary>
	/// <returns>The resolved paths, or <see langword="null"/> when a check fails.</returns>
	private static AnalysisPaths? ValidatePrerequisites(CompilationRun run, IrisScriptCompilerOptions options, VirtualFileSystem? overlay)
	{
		bool optionsValid = true;

		foreach (CompilerDiagnostic finding in options.Validate(overlay))
		{
			run.Diagnostics.Report(finding);

			if (finding.IsError)
				optionsValid = false;
		}

		if (!optionsValid)
			return null;

		// Resolve the engine folder segment by segment so mixed-case paths work on case-sensitive file systems.
		string engineDirectory = run.PathResolver.ResolveFullPath(options.EngineDirectory);
		string scriptFile = run.PathResolver.ResolveFullPath(Path.Combine(options.ScriptDirectory, CompilerFileNames.ScriptTxt));

		if (!VirtualFileSystem.FileExists(scriptFile, overlay))
		{
			run.Diagnostics.Error(DiagnosticIds.ScriptTxtMissing, $"Cannot find Script.txt in: {options.ScriptDirectory}");
			return null;
		}

		return new AnalysisPaths(engineDirectory, ScriptDirectory: run.PathResolver.ResolveFullPath(options.ScriptDirectory), scriptFile);
	}

	/// <summary>
	/// Parses <c>Script.txt</c>, or returns <see langword="null"/> when parsing fails or it lists no language file.
	/// </summary>
	/// <remarks>
	/// The registry records each <c>Plugin=</c> line before the parse reads a number, so a plugin constant finds
	/// its plugin wherever the line stands.
	/// </remarks>
	private static ParsedScript? ParseScriptFile(AnalysisContext context, INgStage ng, Func<string, ScriptSectionType, bool>? takesNgCommand)
	{
		var scriptParser = new ScriptParser(
			run: context.Run,
			evaluator: ng.Evaluator,
			ngCommandNames: ng.CommandNames,
			takesNgCommand
		);

		ScriptSource? source = scriptParser.ReadSource(
			scriptPath: context.Paths.ScriptFile,
			scriptDirectory: context.Paths.ScriptDirectory,
			overlay: context.Overlay,
			token: context.Token
		);

		if (source is null)
			return null;

		ng.DeclarePlugins(source.PluginLines);

		ParsedScript? parsed = scriptParser.Parse(source, context.Paths.EngineDirectory, context.Token);

		if (parsed is null)
			return null;

		if (parsed.LanguageFiles.Count == 0)
		{
			context.Run.Diagnostics.Error(DiagnosticIds.LanguageFilesMissing, "No language files were listed in Script.txt", SourceLocation.InFile(context.Paths.ScriptFile));
			return null;
		}

		return parsed;
	}

	/// <summary>Creates a failed analysis result that carries the run's diagnostics and its log text so far.</summary>
	/// <remarks>
	/// A caller adds its own context with a <c>with</c> expression.
	/// </remarks>
	internal static AnalysisResult CreateFailResult(CompilationRun run)
	{
		return new()
		{
			Success = false,
			Diagnostics = [.. run.Diagnostics.Recorded],
			Log = run.Logger.GetText(),
		};
	}

	private static AnalysisResult BuildAnalysisResult(
		CompilationRun run,
		bool success,
		ScriptModel scriptModel,
		LanguageSet.ParseResult languageResult
	)
	{
		return new()
		{
			Success = success,
			ReachedComposition = true,
			Diagnostics = [.. run.Diagnostics.Recorded],
			Log = run.Logger.GetText(),
			MainLanguageFile = run.Dialect.Classic.PublishesMainLanguageOnly ? languageResult.MainLanguageFile : null,
			ScriptModel = scriptModel,
			FirstLanguageData = languageResult.FirstLanguageData,
			AllLanguageData = languageResult.AllLanguageData,
		};
	}
}
