using System.Runtime.Versioning;
using IrisScript.LanguageService;
using IrisScript.Tests.Support;
using static IrisScript.Tests.LanguageService.LanguageServiceFixtures;

namespace IrisScript.Tests.LanguageService;

/// <summary>
/// Pins that the environment, its cache, the links and the project files never throw where the compiler tolerates the
/// input: an unreadable or vanishing folder, a blank path and a name that no path can hold.
/// </summary>
[TestClass]
[TestCategory("IO")]
public sealed class IrisScriptRobustnessTests
{
	private const string Nul = "a\0b";

	// The test denies the folder listing with a Windows access rule, which no other system has.
	[TestMethod]
	[OSCondition(OperatingSystems.Windows)]
	[SupportedOSPlatform("windows")]
	public void UnreadablePluginSubfolder_IsStampedAndWarnedAbout_NotThrown()
	{
		using TestWorkspace workspace = TestWorkspace
			.Create()
			.WithObjectsH()
			.WithPluginFile(Path.Combine("NG_Center", "Plugin_Locked", "Plugin_Locked.script"), PluginScript)
			.WithPluginFile(Path.Combine("NG_Center", "Plugin_Open", "Plugin_Open.script"), PluginScript);

		IrisScriptCompilerOptions options = workspace.CreateOptions();
		var cache = new IrisScriptEnvironmentCache();

		(IrisScriptEnvironment environment, IrisScriptEnvironment again, bool current) = workspace.WithListingDenied(
			Path.Combine("NG_Center", "Plugin_Locked"),
			() =>
			{
				IrisScriptEnvironment first = cache.GetEnvironment(options);
				return (first, cache.GetEnvironment(options), first.IsCurrent(options));
			}
		);

		Assert.AreSequenceEqual(["PTEST_ONE", "PTEST_TWO"], environment.PluginConstants.Select(constant => constant.Name));
		Assert.IsTrue(environment.Diagnostics.Any(diagnostic => diagnostic.IsWarning && diagnostic.Message.Contains("Plugin_Locked")));
		Assert.AreSame(environment, again, "An unreadable folder is a stable state, so the cache keeps the environment.");
		Assert.IsTrue(current);

		// The folder is readable again, which the stamp sees.
		Assert.IsFalse(environment.IsCurrent(options));
	}

	[TestMethod]
	public void PluginSubfolderThatVanishes_ChangesTheStampWithoutAnException()
	{
		using TestWorkspace workspace = TestWorkspace
			.Create()
			.WithObjectsH()
			.WithPluginFile(Path.Combine("NG_Center", "Plugin_Gone", "Plugin_Gone.script"), PluginScript);

		IrisScriptCompilerOptions options = workspace.CreateOptions();
		var environment = IrisScriptEnvironment.Load(options);

		Directory.Delete(workspace.PathOf(Path.Combine("NG_Center", "Plugin_Gone")), recursive: true);

		Assert.IsFalse(environment.IsCurrent(options));
		Assert.IsEmpty(new IrisScriptEnvironmentCache().GetEnvironment(options).PluginConstants);
	}

	[TestMethod]
	public void BlankPaths_GiveDiagnosticsInPlaceOfAnException()
	{
		using TestWorkspace workspace = TestWorkspace.Create().WithObjectsH();

		IrisScriptCompilerOptions options = workspace.CreateOptions() with { ConstantsFilePath = string.Empty, EngineDirectory = " ", PluginDirectory = string.Empty };

		var environment = IrisScriptEnvironment.Load(options);

		Assert.AreSequenceEqual(
			["Constants file path is not set", "Engine folder path is not set", "Plugin folder path is not set"],
			environment.Diagnostics.Where(diagnostic => diagnostic.IsError).Select(diagnostic => diagnostic.Message)
		);

		Assert.IsEmpty(environment.Moveables);
		Assert.IsEmpty(environment.Reference.Constants);
		Assert.IsTrue(environment.IsCurrent(options));
		Assert.IsFalse(environment.IsCurrent(workspace.CreateOptions()));

		var cache = new IrisScriptEnvironmentCache();

		Assert.AreSame(cache.GetEnvironment(options), cache.GetEnvironment(options));
	}

	[TestMethod]
	public void PathWithANulCharacter_ReadsAsAMissingFile()
	{
		using TestWorkspace workspace = TestWorkspace.Create().WithObjectsH();

		IrisScriptCompilerOptions options = workspace.CreateOptions() with
		{
			ConstantsFilePath = Path.Combine(workspace.RootPath, Nul),
			EngineDirectory = Path.Combine(workspace.RootPath, Nul),
			PluginDirectory = Path.Combine(workspace.RootPath, Nul),
		};

		var cache = new IrisScriptEnvironmentCache();
		IrisScriptEnvironment environment = cache.GetEnvironment(options);

		Assert.IsEmpty(environment.Reference.Constants);
		Assert.IsEmpty(environment.Moveables);
		Assert.IsEmpty(environment.PluginConstants);
		Assert.AreSame(environment, cache.GetEnvironment(options));
	}

	// The overlay and the options compare paths without regard to case, so the stamp does too.
	[TestMethod]
	public void OptionsThatDifferOnlyInTheCaseOfAPath_AreCurrent()
	{
		string root = Path.Combine(TestWorkspace.TempRoot, "service-" + Guid.NewGuid().ToString("N"));

		var overlay = new VirtualFileSystem(
			new Dictionary<string, string>
			{
				[Path.Combine(root, "Objects.h")] = UnitRun.ObjectsHText,
				[Path.Combine(root, "Plugins", "Plugin_Test.script")] = PluginScript,
			}
		);

		var environment = IrisScriptEnvironment.Load(OptionsFor(root), overlay);

		Assert.IsTrue(environment.IsCurrent(OptionsFor(root.ToUpperInvariant()), overlay));
		Assert.IsTrue(environment.IsCurrent(OptionsFor(root.ToLowerInvariant()), overlay));
	}

	[TestMethod]
	public void SameSizeEditOfAnOverlayFile_IsAChange()
	{
		string root = Path.Combine(TestWorkspace.TempRoot, "service-" + Guid.NewGuid().ToString("N"));
		string objectsH = Path.Combine(root, "Objects.h");

		var environment = IrisScriptEnvironment.Load(OptionsFor(root), Overlay(objectsH, UnitRun.ObjectsHText));

		string sameSize = UnitRun.ObjectsHText.Replace("SLOT_TEST", "SLOT_TSET", StringComparison.Ordinal);

		Assert.AreEqual(UnitRun.ObjectsHText.Length, sameSize.Length);
		Assert.IsFalse(environment.IsCurrent(OptionsFor(root), Overlay(objectsH, sameSize)));
	}

	[TestMethod]
	public void FileOfTheSameSize_WithAnotherWriteTime_IsAChange()
	{
		using TestWorkspace workspace = TestWorkspace.Create().WithObjectsH();

		IrisScriptCompilerOptions options = workspace.CreateOptions();
		var environment = IrisScriptEnvironment.Load(options);

		File.SetLastWriteTimeUtc(workspace.PathOf("Objects.h"), DateTime.UtcNow.AddMinutes(-5));

		Assert.IsFalse(environment.IsCurrent(options));
	}

	[TestMethod]
	public void IncludeWithANulCharacter_GivesNoLink()
	{
		using TestWorkspace workspace = TestWorkspace.CreateEmpty().WithScript("[Level]\r\n");

		var document = IrisScriptDocument.Parse("#INCLUDE \"" + Nul + ".txt\"\r\n#INCLUDE Fine.txt\r\n");

		IrisScriptDocumentLink link = new IrisScriptLanguageService()
			.GetDocumentLinks(document, workspace.ScriptFile, workspace.ScriptDirectory)
			.Single();

		Assert.AreEqual(Path.Combine(workspace.ScriptDirectory, "Fine.txt"), link.TargetPath);
	}

	[TestMethod]
	public void BlankOrInvalidDocumentPath_GivesNoLink_AndABlankScriptFolderOnlyLooksBesideTheFile()
	{
		using TestWorkspace workspace = TestWorkspace.CreateEmpty().WithScript("[Level]\r\n");

		var service = new IrisScriptLanguageService();
		var document = IrisScriptDocument.Parse("#INCLUDE Script.txt\r\n");

		Assert.IsEmpty(service.GetDocumentLinks(document, string.Empty, workspace.ScriptDirectory));
		Assert.IsEmpty(service.GetDocumentLinks(document, Nul, workspace.ScriptDirectory));

		IrisScriptDocumentLink link = service.GetDocumentLinks(document, workspace.ScriptFile, string.Empty).Single();

		Assert.AreEqual(workspace.ScriptFile, link.TargetPath);
		Assert.IsTrue(link.TargetExists);
	}

	[TestMethod]
	public void ProjectFiles_NeverStopAtAnIncludeOrALanguageFileNoPathCanHold()
	{
		using TestWorkspace workspace = TestWorkspace
			.CreateEmpty()
			.WithScript("[Language]\nFile= 0, English.txt\nFile= 1, " + Nul + ".txt\n#INCLUDE \"" + Nul + ".txt\"\n#INCLUDE Levels.txt\n")
			.WithTextFile(Path.Combine("script", "Levels.txt"), "[Level]\n");

		var files = IrisScriptProjectFiles.Read(workspace.CreateOptions());

		Assert.AreSequenceEqual([Path.Combine(workspace.ScriptDirectory, "English.txt")], files.LanguageFiles);
		Assert.AreSequenceEqual(["Levels.txt"], files.Includes.Select(include => Path.GetFileName(include.TargetPath)));
	}

	[TestMethod]
	public void BlankScriptFolder_GivesAnEmptyProject_AndKindOfToleratesAnyPath()
	{
		using var workspace = TestWorkspace.Create();

		var files = IrisScriptProjectFiles.Read(workspace.CreateOptions() with { ScriptDirectory = " " });

		Assert.AreEqual(string.Empty, files.ScriptFile);
		Assert.IsEmpty(files.Includes);
		Assert.IsEmpty(files.LanguageFiles);
		Assert.IsNull(files.KindOf(string.Empty));
		Assert.IsNull(files.KindOf(Nul));
	}

	// The compiler reports a constants file that does not exist as the options error, and so does the environment, in the compiler's words.
	[TestMethod]
	public void MissingConstantsFile_IsReportedAsTheCompilerReportsIt()
	{
		using TestWorkspace workspace = TestWorkspace.Create().WithObjectsH();

		string missing = Path.Combine(workspace.RootPath, "nope", "scripter_constants.txt");
		IrisScriptCompilerOptions options = workspace.CreateOptions() with { ConstantsFilePath = missing };

		var environment = IrisScriptEnvironment.Load(options);
		CompilerDiagnostic error = environment.Diagnostics.Single(diagnostic => diagnostic.IsError);

		Assert.AreEqual($"Constants file was not found: {missing}", error.Message);
		Assert.AreEqual(DiagnosticIds.OptionPathNotFound, error.Code);
		Assert.IsTrue(options.Validate().Any(finding => finding.Message == error.Message));

		CompilerDiagnostic folder = IrisScriptEnvironment
			.Load(workspace.CreateOptions() with { ConstantsFilePath = workspace.ScriptDirectory })
			.Diagnostics.Single(diagnostic => diagnostic.IsError);

		Assert.AreEqual($"Constants file is a folder, not a file: {workspace.ScriptDirectory}", folder.Message);
	}

	// A read of the device CON waits for console input, so the load runs on a task that the test gives ten seconds.
	[TestMethod]
	[OSCondition(OperatingSystems.Windows)]
	public void ConstantsPathThatIsADeviceName_IsNotFound_AndNeverBlocks()
	{
		using TestWorkspace workspace = TestWorkspace.Create().WithObjectsH();

		foreach (string device in new[] { "CON", "NUL", "aux" })
		{
			IrisScriptCompilerOptions options = workspace.CreateOptions() with { ConstantsFilePath = device };

			Task<IrisScriptEnvironment> load = Task.Run(() => IrisScriptEnvironment.Load(options));
			Task<IrisScriptReference> reference = Task.Run(() => IrisScriptReference.Load(device, IrisScriptDialect.Trng));

			Assert.IsTrue(Task.WaitAll([load, reference], TimeSpan.FromSeconds(10)), $"Reading {device} blocked.");
			Assert.AreEqual(DiagnosticIds.OptionPathNotFound, load.Result.Diagnostics.Single(diagnostic => diagnostic.IsError).Code);
			Assert.AreEqual(DiagnosticIds.OptionPathNotFound, reference.Result.Diagnostics.Single(diagnostic => diagnostic.IsError).Code);
		}
	}

	private static VirtualFileSystem Overlay(string path, string text) => new(new Dictionary<string, string> { [path] = text });
}
