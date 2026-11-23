using IrisScript.LanguageService;
using IrisScript.Project;
using IrisScript.Tests.Support;

namespace IrisScript.Tests.LanguageService;

/// <summary>
/// Holds the stamp and the read of an environment to the same lookup, which resolves a path to the casing on disk as a
/// compile does, so a case-sensitive file system never hides an edit from the cache.
/// </summary>
[TestClass]
[TestCategory("IO")]
public sealed class EnvironmentPathsTests
{
	// The options write the engine folder in capitals and the file in another case than the options name it, and the
	// resolution gives the casing of the disk on a file system of either kind.
	[TestMethod]
	public void ObjectsH_ResolvesToTheCasingOnDisk()
	{
		using TestWorkspace workspace = TestWorkspace.Create().WithTextFile("objects.h", UnitRun.ObjectsHText);

		IrisScriptCompilerOptions options = workspace.CreateOptions() with { EngineDirectory = workspace.RootPath.ToUpperInvariant() };

		Assert.AreEqual(workspace.PathOf("objects.h"), EnvironmentPaths.ObjectsH(options), ignoreCase: false);
	}

	[TestMethod]
	public void PluginFolder_ResolvesToTheCasingOnDisk()
	{
		using TestWorkspace workspace = TestWorkspace.Create().WithPluginFile(Path.Combine("Plugins", "Plugin_Test.script"), LanguageServiceFixtures.PluginScript);

		string folder = workspace.PathOf("Plugins");
		IrisScriptCompilerOptions options = workspace.CreateOptions() with { PluginDirectory = folder.ToUpperInvariant() };

		Assert.AreEqual(folder, EnvironmentPaths.PluginFolder(options), ignoreCase: false);
	}

	[TestMethod]
	public void BlankPaths_StayEmpty_AndAPathThatDoesNotNormalizeIsKeptAsWritten()
	{
		Assert.AreEqual(string.Empty, EnvironmentPaths.Resolve("  "));
		Assert.AreEqual("bad\0path", EnvironmentPaths.Resolve("bad\0path"));
	}

	// An edit of a file the options name in another case must reach the cache, which the stamp sees only when it looks where the
	// read looks.
	[TestMethod]
	public void EditedObjectsH_ThroughAMiscasedEngineFolder_GivesANewEnvironment()
	{
		using TestWorkspace workspace = TestWorkspace.Create().WithObjectsH();

		var cache = new IrisScriptEnvironmentCache();
		IrisScriptCompilerOptions options = workspace.CreateOptions() with { EngineDirectory = workspace.RootPath.ToUpperInvariant() };
		IrisScriptEnvironment first = cache.GetEnvironment(options);

		workspace.WithObjectsH(UnitRun.ObjectsHText);

		Assert.IsFalse(first.IsCurrent(options));
		Assert.AreEqual("SLOT_TEST", cache.GetEnvironment(options).Moveables[2].Name);
	}

	[TestMethod]
	public void AddedPluginScript_ThroughAMiscasedPluginFolder_GivesANewEnvironment()
	{
		using TestWorkspace workspace = TestWorkspace.Create().WithObjectsH();

		var cache = new IrisScriptEnvironmentCache();
		string folder = workspace.PathOf("Plugins");

		Directory.CreateDirectory(folder);

		IrisScriptCompilerOptions options = workspace.CreateOptions() with { PluginDirectory = folder.ToUpperInvariant() };
		IrisScriptEnvironment first = cache.GetEnvironment(options);

		workspace.WithPluginFile(Path.Combine("Plugins", "Plugin_New.script"), LanguageServiceFixtures.PluginScript);

		Assert.IsFalse(first.IsCurrent(options));
		Assert.AreSequenceEqual(["PTEST_ONE", "PTEST_TWO"], cache.GetEnvironment(options).PluginConstants.Select(constant => constant.Name));
	}

	// A check reuses the paths of the load, and resolves them again when an input reads as missing, so a file that appears under
	// another case than the load saw is found.
	[TestMethod]
	public void ObjectsHThatAppearsAfterTheLoad_IsFoundByTheNextCheck()
	{
		using var workspace = TestWorkspace.Create();

		var cache = new IrisScriptEnvironmentCache();
		IrisScriptCompilerOptions options = workspace.CreateOptions();
		IrisScriptEnvironment first = cache.GetEnvironment(options);

		Assert.IsEmpty(first.Moveables);

		workspace.WithTextFile("objects.h", UnitRun.ObjectsHText);

		Assert.IsFalse(first.IsCurrent(options));
		Assert.AreEqual("SLOT_TEST", cache.GetEnvironment(options).Moveables[2].Name);
	}

	// The stamp keeps the paths of an earlier stamp while its inputs exist, and resolves them again when one reads as missing. The
	// overlay stands for the disk, so no case-sensitive folder is needed.
	[TestMethod]
	public void Take_ResolvesAgain_WhenAnInputOfTheKnownPathsReadsAsMissing()
	{
		(IrisScriptCompilerOptions options, VirtualFileSystem overlay, EnvironmentInputs fresh) = StampFixture();
		EnvironmentInputs stale = fresh with { ObjectsH = Path.Combine(Path.GetDirectoryName(fresh.ObjectsH)!, "no-such-folder", "objects.h") };

		var stamp = EnvironmentStamp.Take(options, overlay, stale);

		Assert.AreEqual(fresh, stamp.Inputs);
		Assert.AreEqual(EnvironmentStamp.Take(options, overlay), stamp);
	}

	[TestMethod]
	public void Take_KeepsTheKnownPaths_WhileEveryInputExists()
	{
		(IrisScriptCompilerOptions options, VirtualFileSystem overlay, EnvironmentInputs fresh) = StampFixture();
		EnvironmentInputs known = fresh with { ObjectsH = Path.Combine(Path.GetDirectoryName(fresh.ObjectsH)!, "other.h") };

		var stamp = EnvironmentStamp.Take(options, new VirtualFileSystem(OverlayFiles(options, extra: known.ObjectsH)), known);

		Assert.AreEqual(known, stamp.Inputs);
	}

	// A project that ships no Objects.h and reads the default header is the normal state of an IDE project, so a check that the cache
	// runs on each request keeps the paths of the load there, and only the engine file that appears makes the next load resolve again.
	[TestMethod]
	public void Take_KeepsTheKnownPaths_WhileTheEngineHeaderIsMissingAndTheDefaultIsRead()
	{
		string root = Path.Combine(TestWorkspace.TempRoot, "stamp-" + Guid.NewGuid().ToString("N"));
		string defaultHeader = Path.Combine(TestWorkspace.TempRoot, "shared-" + Guid.NewGuid().ToString("N"), "Objects.h");
		string pluginScript = Path.Combine(root, "Plugins", "Plugin_Test.script");

		IrisScriptCompilerOptions options = LanguageServiceFixtures.OptionsFor(root) with { DefaultObjectsHeaderPath = defaultHeader };
		var overlay = new VirtualFileSystem(new Dictionary<string, string> { [defaultHeader] = UnitRun.ObjectsHText, [pluginScript] = LanguageServiceFixtures.PluginScript });

		EnvironmentInputs fresh = EnvironmentInputs.Resolve(options, overlay: overlay);

		Assert.AreEqual(defaultHeader, fresh.ObjectsH);

		// A path that a second resolution would replace shows whether the check resolved again.
		EnvironmentInputs marked = fresh with { EngineObjectsH = Path.Combine(root, "marker", "Objects.h") };

		Assert.AreEqual(marked, EnvironmentStamp.Take(options, overlay, marked).Inputs);
	}

	private static (IrisScriptCompilerOptions Options, VirtualFileSystem Overlay, EnvironmentInputs Fresh) StampFixture()
	{
		string root = Path.Combine(TestWorkspace.TempRoot, "stamp-" + Guid.NewGuid().ToString("N"));
		IrisScriptCompilerOptions options = LanguageServiceFixtures.OptionsFor(root);

		return (options, new VirtualFileSystem(OverlayFiles(options, extra: null)), EnvironmentInputs.Resolve(options));
	}

	private static Dictionary<string, string> OverlayFiles(IrisScriptCompilerOptions options, string? extra)
	{
		var files = new Dictionary<string, string>
		{
			[EnvironmentPaths.ObjectsH(options)] = UnitRun.ObjectsHText,
			[Path.Combine(EnvironmentPaths.PluginFolder(options), "Plugin_Test.script")] = LanguageServiceFixtures.PluginScript,
		};

		if (extra is not null)
			files[extra] = UnitRun.ObjectsHText;

		return files;
	}
}
