using IrisScript.Kernel.Infrastructure;
using IrisScript.Kernel.Runtime;

namespace IrisScript;

/// <summary>
/// The options of a compiler run: its dialect, its folders, its constants file, its main language and its random seed.
/// </summary>
/// <remarks>
/// A blank path, a missing required path or a path of the wrong kind fails the run, and a missing plugin
/// folder only warns. <see cref="CreateDefaults(IrisScriptDialect, string, string?, MainLanguageSelector?)"/> builds the options of any
/// dialect for an engine folder, and a dialect without the NG layer needs the engine and script folders alone.
/// </remarks>
public sealed record IrisScriptCompilerOptions
{
	/// <summary>Gets the game folder, which receives <c>Script.dat</c> and the language <c>.dat</c> files.</summary>
	/// <remarks>
	/// A TRNG compile publishes the main language's <c>.dat</c> here and no other language's, and it also reads
	/// <c>Objects.h</c>, <c>pix/</c> and the plugin DLLs from it. A classic compile publishes the <c>.dat</c> of every language,
	/// reads nothing from the folder, and needs it to exist.
	/// </remarks>
	public required string EngineDirectory { get; init; }

	/// <summary>
	/// Gets the path of the <c>Objects.h</c> that a TRNG run reads when <see cref="EngineDirectory"/> holds none, or
	/// <see langword="null"/> for no fallback.
	/// </summary>
	/// <remarks>
	/// An <c>Objects.h</c> in the engine folder always wins, because a project or a plugin may extend the stock header, so this
	/// file is read only while the engine folder lacks one. A host that ships the stock header, such as an IDE whose projects
	/// start without it, passes its path here instead of copying the header into the project. The run reports every finding about
	/// the file it read with that file's path, and reports a missing header only when neither file exists, naming both paths.
	/// A blank path counts as <see langword="null"/>. A dialect without the NG layer reads no <c>Objects.h</c> and ignores it.
	/// </remarks>
	public string? DefaultObjectsHeaderPath { get; init; }

	/// <summary>Gets the path to the <c>scripter_constants.txt</c> file that defines NG command signatures.</summary>
	/// <remarks>
	/// A TRNG run needs it and fails with a blank path, so take it from <see cref="CreateDefaults(IrisScriptDialect, string, string?, MainLanguageSelector?)"/>.
	/// A classic run never reads it.
	/// </remarks>
	public string ConstantsFilePath { get; init; } = string.Empty;

	/// <summary>
	/// Gets the script folder, which holds <c>Script.txt</c>, the language files and <c>#INCLUDE</c> targets.
	/// </summary>
	/// <remarks>
	/// A compile publishes its outputs to <see cref="EngineDirectory"/>, not to this folder.
	/// </remarks>
	public required string ScriptDirectory { get; init; }

	/// <summary>
	/// Gets the plugin folder, whose <c>Plugin*.script</c> files, and those of its immediate subfolders,
	/// the compile reads.
	/// </summary>
	/// <remarks>
	/// A script at the top level wins over a subfolder copy of its name.
	/// <see cref="ResolvePluginDirectory"/> gives the default. A TRNG run fails with a blank path, and a classic run never
	/// reads it.
	/// </remarks>
	public string PluginDirectory { get; init; } = string.Empty;

	/// <summary>Gets the dialect the run compiles, which decides the commands, the files and the outputs it takes.</summary>
	/// <remarks>
	/// <see cref="IrisScriptDialect.Tr4"/> compiles what <c>script.exe</c> compiles, to the bytes it writes, and
	/// rejects the NG commands, <c>Plugin=</c>, <c>ImportFile=</c>, the directives and <c>[ExtraNG]</c>.
	/// <see cref="IrisScriptDialect.Tr5"/> takes the same classic commands with those of TR5.
	/// </remarks>
	public IrisScriptDialect Dialect { get; init; } = IrisScriptDialect.Trng;

	/// <summary>
	/// Gets the main language, whose <c>.dat</c> alone is published, as an index, a file name or a base name.
	/// </summary>
	/// <remarks>
	/// Every language is still compiled and checked, and a <see langword="null"/> selector,
	/// which blank text converts to, picks the first listed language with a warning. A run of a dialect that publishes every
	/// language, which are TR4 and TR5, ignores it, and <see cref="CreateDefaults(IrisScriptDialect, string, string?, MainLanguageSelector?)"/>
	/// rejects a selector for such a dialect.
	/// </remarks>
	public MainLanguageSelector? MainLanguage { get; init; }

	/// <summary>
	/// When set, to any value including 0, seeds the random padding of the NG security block once, so a full
	/// compilation writes the same bytes every time.
	/// </summary>
	/// <remarks>
	/// <see langword="null"/> means timer entropy. A run of a dialect without the NG layer, TR4 or TR5, has no security block and ignores it.
	/// </remarks>
	public double? DeterministicSeed { get; init; }

	/// <summary>
	/// Resolves the script folder as the engine folder's <c>script</c> folder, or its parent's
	/// when only that one exists.
	/// </summary>
	/// <remarks>
	/// The engine path may be relative or full, with or without a trailing separator, and the returned path
	/// may not exist on disk.
	/// </remarks>
	public static string ResolveScriptDirectory(string engineDirectoryPath)
	{
		ArgumentNullException.ThrowIfNull(engineDirectoryPath);

		// The parent is taken from the full path, because the parent of "." is empty and the parent of "C:\TRLE\" is "C:\TRLE" itself.
		engineDirectoryPath = Path.TrimEndingDirectorySeparator(PathResolver.Uncached.ResolveFullPath(engineDirectoryPath));

		string scriptPath = PathResolver.Uncached.ResolveFullPath(Path.Combine(engineDirectoryPath, "script"));

		if (!Directory.Exists(scriptPath))
		{
			string? parentDir = Path.GetDirectoryName(engineDirectoryPath);

			if (parentDir is not null)
			{
				string parentScriptPath = PathResolver.Uncached.ResolveFullPath(Path.Combine(parentDir, "script"));

				if (Directory.Exists(parentScriptPath))
					scriptPath = parentScriptPath;
			}
		}

		return scriptPath;
	}

	/// <summary>
	/// Resolves the plugin folder of an engine folder as a full path: its <c>NG_Center</c> folder when it exists,
	/// else the engine folder.
	/// </summary>
	/// <remarks>
	/// NG Center keeps the installed plugin scripts in its own folder, and a TombIDE project passes its <c>Plugins</c>
	/// folder instead.
	/// </remarks>
	public static string ResolvePluginDirectory(string engineDirectoryPath)
	{
		ArgumentNullException.ThrowIfNull(engineDirectoryPath);

		string ngCenterPath = PathResolver.Uncached.ResolveFullPath(Path.Combine(engineDirectoryPath, "NG_Center"));
		return Directory.Exists(ngCenterPath) ? ngCenterPath : PathResolver.Uncached.ResolveFullPath(engineDirectoryPath);
	}

	/// <summary>Creates the standard-layout options of a dialect for an engine folder.</summary>
	/// <param name="dialect">The dialect the run compiles.</param>
	/// <param name="engineDirectoryPath">The game folder that receives the outputs, which is not blank.</param>
	/// <param name="scriptDirectoryPath">The script folder, or <see langword="null"/> to resolve it with <see cref="ResolveScriptDirectory"/>.</param>
	/// <param name="mainLanguage">
	/// The main language, which a dialect that publishes one language only takes. A dialect that publishes every language takes
	/// <see langword="null"/>.
	/// </param>
	/// <remarks>
	/// A dialect with the NG layer also gets the <c>scripter_constants.txt</c> beside the application and the folder that
	/// <see cref="ResolvePluginDirectory"/> gives. A dialect without it needs the engine and script folders alone, so its options
	/// hold no constants file and no plugin folder.
	/// </remarks>
	/// <exception cref="ArgumentNullException"><paramref name="engineDirectoryPath"/> is <see langword="null"/>.</exception>
	/// <exception cref="ArgumentException">
	/// <paramref name="engineDirectoryPath"/> is blank, which would resolve the script folder against the current folder, or
	/// <paramref name="mainLanguage"/> is set for a dialect that publishes every language, where it would have no effect.
	/// </exception>
	/// <exception cref="ArgumentOutOfRangeException"><paramref name="dialect"/> is not a defined dialect.</exception>
	public static IrisScriptCompilerOptions CreateDefaults(
		IrisScriptDialect dialect,
		string engineDirectoryPath,
		string? scriptDirectoryPath = null,
		MainLanguageSelector? mainLanguage = null
	) => CreateDefaults(dialect, engineDirectoryPath, scriptDirectoryPath, mainLanguage, out _);

	/// <summary>
	/// Creates the standard-layout options of a dialect for an engine folder and reports where the layout conventions had to guess.
	/// </summary>
	/// <remarks>
	/// <paramref name="notes"/> holds a non-fatal diagnostic for each guess, such as a script folder that the call resolved and that does
	/// not exist, or the constants file of a dialect with the NG layer that does not exist beside the application.
	/// </remarks>
	/// <exception cref="ArgumentNullException"><paramref name="engineDirectoryPath"/> is <see langword="null"/>.</exception>
	/// <exception cref="ArgumentException">
	/// <paramref name="engineDirectoryPath"/> is blank, which would resolve the script folder against the current folder, or
	/// <paramref name="mainLanguage"/> is set for a dialect that publishes every language, where it would have no effect.
	/// </exception>
	/// <exception cref="ArgumentOutOfRangeException"><paramref name="dialect"/> is not a defined dialect.</exception>
	public static IrisScriptCompilerOptions CreateDefaults(
		IrisScriptDialect dialect,
		string engineDirectoryPath,
		string? scriptDirectoryPath,
		MainLanguageSelector? mainLanguage,
		out IReadOnlyList<CompilerDiagnostic> notes
	)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(engineDirectoryPath);

		var profile = DialectProfile.For(dialect);

		if (mainLanguage is not null && !profile.Classic.PublishesMainLanguageOnly)
		{
			throw new ArgumentException(
				$"A {profile.Name} compile publishes every language, so it takes no main language; pass null.",
				nameof(mainLanguage)
			);
		}

		var collectedNotes = new List<CompilerDiagnostic>();

		string scriptPath = scriptDirectoryPath ?? ResolveScriptDirectory(engineDirectoryPath);

		if (scriptDirectoryPath is null && !Directory.Exists(scriptPath))
		{
			collectedNotes.Add(
				new CompilerDiagnostic
				{
					Severity = DiagnosticSeverity.Warning,
					Code = DiagnosticIds.ScriptFolderGuessed,
					Message = $"Script folder was guessed because neither 'script' candidate exists: {scriptPath}",
				}
			);
		}

		var options = new IrisScriptCompilerOptions
		{
			Dialect = dialect,
			EngineDirectory = engineDirectoryPath,
			ScriptDirectory = scriptPath,
			MainLanguage = mainLanguage,
		};

		if (profile.Supports(DialectFeature.Plugins))
			options = options with { PluginDirectory = ResolvePluginDirectory(engineDirectoryPath) };

		if (profile.Supports(DialectFeature.NgCommands))
		{
			string constantsPath = DefaultConstantsFilePath;

			if (!File.Exists(constantsPath))
			{
				collectedNotes.Add(
					new CompilerDiagnostic
					{
						Severity = DiagnosticSeverity.Warning,
						Code = DiagnosticIds.DefaultConstantsFileMissing,
						Message = $"Default constants file does not exist next to the application: {constantsPath}",
					}
				);
			}

			options = options with { ConstantsFilePath = constantsPath };
		}

		notes = collectedNotes;

		return options;
	}

	/// <summary>Tells whether a dialect has the NG layer, which a host asks to choose the options and the switches that the dialect takes.</summary>
	/// <exception cref="ArgumentOutOfRangeException"><paramref name="dialect"/> is not a defined dialect.</exception>
	public static bool HasNgLayer(IrisScriptDialect dialect) => DialectProfile.For(dialect).Supports(DialectFeature.NgCommands);

	/// <summary>Gets the path of the <c>scripter_constants.txt</c> that ships beside the application.</summary>
	internal static string DefaultConstantsFilePath => Path.Combine(AppContext.BaseDirectory, CompilerFileNames.ScripterConstants);

	/// <summary>Validates the option values and returns every problem found, in path order.</summary>
	/// <remarks>
	/// A blank or missing required path is fatal, and so is a path of the wrong kind. A missing plugin folder warns,
	/// and each run checks first, so a host calls this only to check ahead. A classic run checks the engine folder and the
	/// script folder alone.
	/// </remarks>
	/// <exception cref="ArgumentOutOfRangeException"><see cref="Dialect"/> is not a defined dialect.</exception>
	public IReadOnlyList<CompilerDiagnostic> Validate() => Validate(overlay: null);

	/// <summary>
	/// Validates the option values against the disk and the overlay of the run, if any, whose files and folders count
	/// as existing.
	/// </summary>
	/// <returns>The diagnostics describing the option problems, in path order.</returns>
	internal IReadOnlyList<CompilerDiagnostic> Validate(VirtualFileSystem? overlay)
	{
		List<CompilerDiagnostic?> findings = [CheckEngineFolder(EngineDirectory, overlay), CheckScriptFolder(ScriptDirectory, overlay)];

		var profile = DialectProfile.For(Dialect);

		if (profile.Supports(DialectFeature.Plugins))
			findings.Add(CheckPluginFolder(PluginDirectory, overlay));

		if (profile.Supports(DialectFeature.NgCommands))
			findings.Add(CheckConstantsFile(ConstantsFilePath, overlay));

		return [.. findings.OfType<CompilerDiagnostic>()];
	}

	/// <summary>Checks an engine folder path, which must name an existing folder.</summary>
	/// <returns>The finding, or <see langword="null"/> when the path is fine.</returns>
	internal static CompilerDiagnostic? CheckEngineFolder(string path, VirtualFileSystem? overlay) =>
		CheckPath(path, overlay, description: "Engine folder", mustExist: true, isFolder: true);

	/// <summary>Checks a script folder path, which must name an existing folder.</summary>
	/// <returns>The finding, or <see langword="null"/> when the path is fine.</returns>
	internal static CompilerDiagnostic? CheckScriptFolder(string path, VirtualFileSystem? overlay) =>
		CheckPath(path, overlay, description: "Script folder", mustExist: true, isFolder: true);

	/// <summary>Checks a plugin folder path, which may be missing, with a warning.</summary>
	/// <returns>The finding, or <see langword="null"/> when the path is fine.</returns>
	internal static CompilerDiagnostic? CheckPluginFolder(string path, VirtualFileSystem? overlay) =>
		CheckPath(path, overlay, description: "Plugin folder", mustExist: false, isFolder: true);

	/// <summary>Checks a constants file path, which must name an existing file.</summary>
	/// <returns>The finding, or <see langword="null"/> when the path is fine.</returns>
	internal static CompilerDiagnostic? CheckConstantsFile(string path, VirtualFileSystem? overlay) =>
		CheckPath(path, overlay, description: "Constants file", mustExist: true, isFolder: false);

	private static CompilerDiagnostic? CheckPath(string path, VirtualFileSystem? overlay, string description, bool mustExist, bool isFolder)
	{
		if (string.IsNullOrWhiteSpace(path))
		{
			return new CompilerDiagnostic
			{
				Severity = DiagnosticSeverity.Error,
				Code = DiagnosticIds.OptionPathNotSet,
				Message = $"{description} path is not set",
			};
		}

		bool isFile = VirtualFileSystem.FileExists(path, overlay);
		bool isDirectory = VirtualFileSystem.DirectoryExists(path, overlay);

		if (isFolder ? isDirectory : isFile)
			return null;

		// A path of the wrong kind fails whether or not the option may be missing, because the run cannot read it.
		if (isFile || isDirectory)
		{
			string found = isFolder ? "a file" : "a folder";
			string expected = isFolder ? "a folder" : "a file";

			return new CompilerDiagnostic
			{
				Severity = DiagnosticSeverity.Error,
				Code = DiagnosticIds.OptionPathWrongKind,
				Message = $"{description} is {found}, not {expected}: {path}",
			};
		}

		return new CompilerDiagnostic
		{
			Severity = mustExist ? DiagnosticSeverity.Error : DiagnosticSeverity.Warning,
			Code = DiagnosticIds.OptionPathNotFound,
			Message = $"{description} was not found: {path}",
		};
	}
}
