using IrisScript.Tests.Support;

namespace IrisScript.Tests.Kernel.Runtime;

/// <summary>
/// Covers the options surface: fail-fast validation, equality, the nullable seed and the guessed-path notes.
/// </summary>
/// <remarks>
/// The notes are those of
/// <see cref="IrisScriptCompilerOptions.CreateDefaults(IrisScriptDialect, string, string?, MainLanguageSelector?, out IReadOnlyList{CompilerDiagnostic})"/>.
/// </remarks>
[TestClass]
public sealed class IrisScriptCompilerOptionsTests
{
	private static IrisScriptCompilerOptions CreateOptionsFor(string root, string? constantsPath = null)
	{
		return new()
		{
			EngineDirectory = root,
			ScriptDirectory = Path.Combine(root, "script"),
			PluginDirectory = root,
			ConstantsFilePath = constantsPath ?? Path.Combine(root, "scripter_constants.txt"),
		};
	}

	private static IrisScriptCompiler CompilerAt(double timerSeconds) => new() { ConciseLogging = true, TimerSeconds = () => timerSeconds };

	[TestMethod]
	[TestCategory("Fast")]
	public void Validate_MissingRequiredPaths_ReportsErrors()
	{
		string missingRoot = Path.Combine(TestWorkspace.TempRoot, "trng-missing-" + Guid.NewGuid().ToString("N"));
		IrisScriptCompilerOptions options = CreateOptionsFor(missingRoot);
		IReadOnlyList<CompilerDiagnostic> diagnostics = options.Validate();

		// A missing plugin folder is a warning, because the run then discovers no plugins.
		Assert.AreSequenceEqual(
			new (bool IsError, int? Line, string Message)[]
			{
				(true, null, $"Engine folder was not found: {missingRoot}"),
				(true, null, $"Script folder was not found: {options.ScriptDirectory}"),
				(false, null, $"Plugin folder was not found: {missingRoot}"),
				(true, null, $"Constants file was not found: {options.ConstantsFilePath}"),
			},

			diagnostics.Select(diagnostic => (diagnostic.IsError, diagnostic.LineNumber, diagnostic.Message)).ToArray()
		);
	}

	[TestMethod]
	[TestCategory("Fast")]
	public void Validate_Tr4WithoutConstantsFileOrPluginFolder_ChecksTheEngineAndScriptFoldersAlone()
	{
		string missingRoot = Path.Combine(TestWorkspace.TempRoot, "tr4-missing-" + Guid.NewGuid().ToString("N"));
		var options = IrisScriptCompilerOptions.CreateDefaults(IrisScriptDialect.Tr4, missingRoot, Path.Combine(missingRoot, "script"));

		Assert.AreSequenceEqual(
			new (bool IsError, int? Line, string Message)[]
			{
				(true, null, $"Engine folder was not found: {missingRoot}"),
				(true, null, $"Script folder was not found: {options.ScriptDirectory}"),
			},

			options.Validate().Select(diagnostic => (diagnostic.IsError, diagnostic.LineNumber, diagnostic.Message)).ToArray()
		);
	}

	[TestMethod]
	[TestCategory("Fast")]
	public void Validate_TrngWithoutConstantsFileOrPluginFolder_ReportsBothPaths()
	{
		Directory.CreateDirectory(TestWorkspace.TempRoot);

		var options = new IrisScriptCompilerOptions { EngineDirectory = TestWorkspace.TempRoot, ScriptDirectory = TestWorkspace.TempRoot };

		Assert.AreSequenceEqual(
			new (bool IsError, int? Line, string Message)[]
			{
				(true, null, "Plugin folder path is not set"),
				(true, null, "Constants file path is not set"),
			},

			options.Validate().Select(diagnostic => (diagnostic.IsError, diagnostic.LineNumber, diagnostic.Message)).ToArray()
		);
	}

	[TestMethod]
	[TestCategory("Fast")]
	[DataRow(IrisScriptDialect.Tr4)]
	[DataRow(IrisScriptDialect.Tr5)]
	public void CreateDefaults_AClassicDialect_TakesTheFoldersGivenAndNoNgPath(IrisScriptDialect dialect)
	{
		var options = IrisScriptCompilerOptions.CreateDefaults(dialect, @"C:\Project\Engine", @"C:\Project\Script");

		Assert.AreEqual(dialect, options.Dialect);
		Assert.AreEqual(@"C:\Project\Script", options.ScriptDirectory);
		Assert.AreEqual(@"C:\Project\Engine", options.EngineDirectory);
		Assert.AreEqual(string.Empty, options.ConstantsFilePath);
		Assert.AreEqual(string.Empty, options.PluginDirectory);
	}

	[TestMethod]
	[TestCategory("Fast")]
	public void CreateDefaults_Trng_TakesTheConstantsFileBesideTheApplicationAndAPluginFolder()
	{
		var options = IrisScriptCompilerOptions.CreateDefaults(IrisScriptDialect.Trng, @"C:\Project\Engine", @"C:\Project\Script");

		Assert.AreEqual(IrisScriptDialect.Trng, options.Dialect);
		Assert.AreEqual(@"C:\Project\Script", options.ScriptDirectory);
		Assert.AreEqual(Path.Combine(AppContext.BaseDirectory, "scripter_constants.txt"), options.ConstantsFilePath);
		Assert.IsFalse(string.IsNullOrEmpty(options.PluginDirectory));
	}

	[TestMethod]
	[TestCategory("Fast")]
	public void CreateDefaults_Trng_KeepsTheMainLanguage()
	{
		var options = IrisScriptCompilerOptions.CreateDefaults(IrisScriptDialect.Trng, TestWorkspace.TempRoot, mainLanguage: "French");

		Assert.AreEqual(IrisScriptDialect.Trng, options.Dialect);
		Assert.AreEqual(MainLanguageSelector.FromText("French"), options.MainLanguage);
	}

	// A TR4 or TR5 compile publishes every language, so a main language would change nothing and the console host rejects the switch.
	[TestMethod]
	[TestCategory("Fast")]
	[DataRow(IrisScriptDialect.Tr4)]
	[DataRow(IrisScriptDialect.Tr5)]
	public void CreateDefaults_AClassicDialect_RejectsAMainLanguage(IrisScriptDialect dialect)
	{
		ArgumentException failure = Assert.ThrowsExactly<ArgumentException>(
			() => IrisScriptCompilerOptions.CreateDefaults(dialect, TestWorkspace.TempRoot, mainLanguage: "French")
		);

		Assert.AreEqual("mainLanguage", failure.ParamName);
		Assert.Contains("publishes every language", failure.Message);

		Assert.IsNull(IrisScriptCompilerOptions.CreateDefaults(dialect, TestWorkspace.TempRoot, mainLanguage: null).MainLanguage);
	}

	// A blank folder would resolve the script folder against the current folder and fail only in Validate.
	[TestMethod]
	[TestCategory("Fast")]
	[DataRow("")]
	[DataRow("   ")]
	public void CreateDefaults_ABlankEngineFolder_Throws(string engineDirectory)
	{
		foreach (IrisScriptDialect dialect in Enum.GetValues<IrisScriptDialect>())
		{
			Assert.ThrowsExactly<ArgumentException>(() => IrisScriptCompilerOptions.CreateDefaults(dialect, engineDirectory), dialect.ToString());
			Assert.ThrowsExactly<ArgumentException>(() => IrisScriptCompilerOptions.CreateDefaults(dialect, engineDirectory, null, null, out _), dialect.ToString());
		}

		Assert.ThrowsExactly<ArgumentNullException>(() => IrisScriptCompilerOptions.CreateDefaults(IrisScriptDialect.Trng, null!));
	}

	[TestMethod]
	[TestCategory("Fast")]
	public void CreateDefaults_ANotDefinedDialect_Throws() =>
		Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => IrisScriptCompilerOptions.CreateDefaults((IrisScriptDialect)99, TestWorkspace.TempRoot));

	[TestMethod]
	[TestCategory("Fast")]
	public void Validate_BlankPath_ReportsErrorWithoutThrowing()
	{
		IrisScriptCompilerOptions options = CreateOptionsFor(TestWorkspace.TempRoot) with { EngineDirectory = "  " };
		IReadOnlyList<CompilerDiagnostic> diagnostics = options.Validate();

		Assert.Contains(
			diagnostic => diagnostic.IsError && diagnostic.Message == "Engine folder path is not set",
			diagnostics,
			"A blank path must be reported as fatal with a dedicated message."
		);
	}

	[TestMethod]
	[TestCategory("IO")]
	public void Validate_ExistingPaths_ReturnsNoDiagnostics()
	{
		using var workspace = TestWorkspace.Create();
		workspace.WithEnglishLanguageFile();

		IrisScriptCompilerOptions options = workspace.CreateOptions();

		Assert.IsEmpty(options.Validate(), "A fully-populated workspace must validate cleanly.");
	}

	[TestMethod]
	[TestCategory("Fast")]
	public void MainLanguage_AcceptsTextAndIndex()
	{
		IrisScriptCompilerOptions options = CreateOptionsFor(TestWorkspace.TempRoot);

		Assert.AreEqual("English", (options with { MainLanguage = "English" }).MainLanguage?.Text);
		Assert.AreEqual(1, (options with { MainLanguage = 1 }).MainLanguage?.Index);
	}

	[TestMethod]
	[TestCategory("Fast")]
	public void Options_BuiltFromTheSameText_AreEqual()
	{
		IrisScriptCompilerOptions options = CreateOptionsFor(TestWorkspace.TempRoot);

		Assert.AreEqual(options with { MainLanguage = "English" }, options with { MainLanguage = "English" });
		Assert.AreEqual(options with { MainLanguage = 1 }, options with { MainLanguage = "1" });
		Assert.AreNotEqual(options with { MainLanguage = "English" }, options with { MainLanguage = "French" });
	}

	[TestMethod]
	[TestCategory("IO")]
	public void ResolveScriptDirectory_EngineWithTrailingSeparator_FindsSiblingScriptFolder()
	{
		// A TRLE layout keeps the script folder beside the engine folder, as in C:\TRLE\Engine and C:\TRLE\script.
		using var workspace = TestWorkspace.CreateEmpty();
		string engine = workspace.PathOf("Engine");
		Directory.CreateDirectory(engine);

		string resolved = IrisScriptCompilerOptions.ResolveScriptDirectory(engine + Path.DirectorySeparatorChar);

		Assert.AreEqual(workspace.ScriptDirectory, resolved);
	}

	[TestMethod]
	[TestCategory("IO")]
	[DataRow(".")]
	[DataRow("sub/..")]
	public void ResolveScriptDirectory_EngineThatEndsInADotSegment_FindsSiblingScriptFolder(string suffix)
	{
		// A TombIDE Engine folder passed as "." has an empty parent until the path is made full.
		using var workspace = TestWorkspace.CreateEmpty();
		string engine = workspace.PathOf("Engine");
		Directory.CreateDirectory(Path.Combine(engine, "sub"));

		string resolved = IrisScriptCompilerOptions.ResolveScriptDirectory(Path.Combine(engine, suffix));

		Assert.AreEqual(workspace.ScriptDirectory, resolved);
	}

	[TestMethod]
	[TestCategory("Fast")]
	public void PublicFactories_NullArgument_Throw()
	{
		Assert.ThrowsExactly<ArgumentNullException>(() => IrisScriptCompilerOptions.ResolveScriptDirectory(null!));
		Assert.ThrowsExactly<ArgumentNullException>(() => IrisScriptCompilerOptions.ResolvePluginDirectory(null!));
	}

	[TestMethod]
	[TestCategory("IO")]
	public void DeterministicSeedOfZero_WritesTheSameScriptDatEveryTime()
	{
		// VB6 reseeds from the timer before every draw of the NG security padding (MioModulo.bas:855-856). The instrumented build that made
		// the goldens pins a seed but reads 0 as none (:850); the test-only option takes 0 as a seed like any other.
		using var first = TestWorkspace.CreateCompilable();
		using var second = TestWorkspace.CreateCompilable();
		using var otherSeed = TestWorkspace.CreateCompilable();

		Assert.IsTrue(first.Compile(first.CreateOptions(deterministicSeed: 0)).Success);
		Assert.IsTrue(second.Compile(second.CreateOptions(deterministicSeed: 0)).Success);
		Assert.IsTrue(otherSeed.Compile(otherSeed.CreateOptions(deterministicSeed: 1)).Success);

		Assert.AreSequenceEqual(first.ReadScriptDat(), second.ReadScriptDat(), "A seed of 0 pins the padding like any other seed.");
		Assert.AreNotSequenceEqual(first.ReadScriptDat(), otherSeed.ReadScriptDat(), "The padding depends on the seed.");
	}

	[TestMethod]
	[TestCategory("IO")]
	public void UnseededCompile_TakesTheSecurityPaddingFromTheTimer()
	{
		// Pristine VB6 seeds the padding from Timer (PD-07). The compiler's timer seam fixes the clock, so the bytes compare without a seed.
		using var first = TestWorkspace.CreateCompilable();
		using var second = TestWorkspace.CreateCompilable();
		using var otherTime = TestWorkspace.CreateCompilable();

		TestCompileResult firstResult = first.Compile(IrisScriptCompilerOptions.CreateDefaults(IrisScriptDialect.Trng, first.RootPath, mainLanguage: "English"), CompilerAt(40000.25));
		TestCompileResult secondResult = second.Compile(IrisScriptCompilerOptions.CreateDefaults(IrisScriptDialect.Trng, second.RootPath, mainLanguage: "English"), CompilerAt(40000.25));
		TestCompileResult otherResult = otherTime.Compile(IrisScriptCompilerOptions.CreateDefaults(IrisScriptDialect.Trng, otherTime.RootPath, mainLanguage: "English"), CompilerAt(61234.5));

		Assert.IsTrue(firstResult.Success, firstResult.Log);
		Assert.IsTrue(secondResult.Success, secondResult.Log);
		Assert.IsTrue(otherResult.Success, otherResult.Log);

		Assert.AreSequenceEqual(first.ReadScriptDat(), second.ReadScriptDat(), "One timer value writes one padding.");
		Assert.AreNotSequenceEqual(first.ReadScriptDat(), otherTime.ReadScriptDat(), "The padding follows the timer.");
	}

	[TestMethod]
	[TestCategory("IO")]
	[DataRow(IrisScriptDialect.Trng)]
	[DataRow(IrisScriptDialect.Tr4)]
	[DataRow(IrisScriptDialect.Tr5)]
	public void CreateDefaults_GuessedWorkspace_ReportsNote(IrisScriptDialect dialect)
	{
		string engineRoot = Path.Combine(TestWorkspace.TempRoot, "trng-guess-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(engineRoot);

		try
		{
			var options = IrisScriptCompilerOptions.CreateDefaults(dialect, engineRoot, scriptDirectoryPath: null, mainLanguage: null, out IReadOnlyList<CompilerDiagnostic>? notes);

			// When neither script candidate exists, CreateDefaults reports the guess.
			DiagnosticAssert.HasWarning(
				notes,
				line: null,
				$"Script folder was guessed because neither 'script' candidate exists: {Path.Combine(engineRoot, "script")}"
			);

			Assert.AreEqual(
				Path.Combine(engineRoot, "script"),
				options.ScriptDirectory,
				"The guessed script folder is the primary candidate (the path may not exist on disk)."
			);
		}
		finally
		{
			Directory.Delete(engineRoot, recursive: true);
		}
	}

	[TestMethod]
	[TestCategory("IO")]
	public void Validate_ConstantsFileThatIsAFolder_ReportsAnError()
	{
		using var workspace = TestWorkspace.Create();
		workspace.WithEnglishLanguageFile();

		IrisScriptCompilerOptions options = workspace.CreateOptions() with { ConstantsFilePath = workspace.ScriptDirectory };

		Assert.AreSequenceEqual(
			new (bool IsError, string Message)[] { (true, $"Constants file is a folder, not a file: {workspace.ScriptDirectory}") },
			options.Validate().Select(diagnostic => (diagnostic.IsError, diagnostic.Message)).ToArray()
		);
	}

	[TestMethod]
	[TestCategory("IO")]
	public void Validate_FolderOptionsThatAreFiles_ReportAnErrorEach()
	{
		using var workspace = TestWorkspace.Create();
		workspace.WithEnglishLanguageFile();

		string file = workspace.CreateOptions().ConstantsFilePath;

		IrisScriptCompilerOptions options = workspace.CreateOptions() with { EngineDirectory = file, ScriptDirectory = file, PluginDirectory = file };

		Assert.AreSequenceEqual(
			new (bool IsError, string Message)[]
			{
				(true, $"Engine folder is a file, not a folder: {file}"),
				(true, $"Script folder is a file, not a folder: {file}"),
				(true, $"Plugin folder is a file, not a folder: {file}"),
			},

			options.Validate().Select(diagnostic => (diagnostic.IsError, diagnostic.Message)).ToArray()
		);
	}
}
