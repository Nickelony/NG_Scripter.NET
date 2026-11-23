using IrisScript.LanguageService;
using IrisScript.Tests.Support;

namespace IrisScript.Tests.LanguageService;

[TestClass]
[TestCategory("IO")]
public sealed class IrisScriptEnvironmentCacheTests
{
	[TestMethod]
	public void UnchangedInputs_GiveTheSameEnvironment()
	{
		using TestWorkspace workspace = TestWorkspace.Create().WithObjectsH();

		var cache = new IrisScriptEnvironmentCache();
		IrisScriptCompilerOptions options = workspace.CreateOptions();

		Assert.AreSame(cache.GetEnvironment(options), cache.GetEnvironment(options));
	}

	[TestMethod]
	public void ChangedObjectsH_GivesANewEnvironment()
	{
		using TestWorkspace workspace = TestWorkspace.Create().WithObjectsH();

		var cache = new IrisScriptEnvironmentCache();
		IrisScriptCompilerOptions options = workspace.CreateOptions();
		IrisScriptEnvironment first = cache.GetEnvironment(options);

		workspace.WithObjectsH(UnitRun.ObjectsHText);
		IrisScriptEnvironment second = cache.GetEnvironment(options);

		Assert.AreNotSame(first, second);
		Assert.AreEqual("SLOT_TEST", second.Moveables[2].Name);
	}

	[TestMethod]
	public void ChangedOverlayText_GivesANewEnvironment_AndTheSameTextTheSameOne()
	{
		using TestWorkspace workspace = TestWorkspace.Create().WithObjectsH();

		var cache = new IrisScriptEnvironmentCache();
		IrisScriptCompilerOptions options = workspace.CreateOptions();
		string objectsH = workspace.PathOf("Objects.h");

		IrisScriptEnvironment edited = cache.GetEnvironment(options, Overlay(objectsH, UnitRun.ObjectsHText));

		Assert.AreSame(edited, cache.GetEnvironment(options, Overlay(objectsH, UnitRun.ObjectsHText)));
		Assert.AreNotSame(edited, cache.GetEnvironment(options));
	}

	[TestMethod]
	public void AddedPluginScript_GivesANewEnvironmentWithItsConstants()
	{
		using TestWorkspace workspace = TestWorkspace.Create().WithObjectsH();

		var cache = new IrisScriptEnvironmentCache();
		IrisScriptCompilerOptions options = workspace.CreateOptions();
		IrisScriptEnvironment first = cache.GetEnvironment(options);

		workspace.WithPluginFile(Path.Combine("Plugin_New", "Plugin_New.script"), LanguageServiceFixtures.PluginScript);
		IrisScriptEnvironment second = cache.GetEnvironment(options);

		Assert.AreNotSame(first, second);
		Assert.IsEmpty(first.PluginConstants);
		Assert.AreSequenceEqual(["PTEST_ONE", "PTEST_TWO"], second.PluginConstants.Select(constant => constant.Name));
	}

	[TestMethod]
	public void OtherEngineFolder_IsNotCurrent()
	{
		using TestWorkspace workspace = TestWorkspace.Create().WithObjectsH();
		using TestWorkspace other = TestWorkspace.Create().WithObjectsH();

		var environment = IrisScriptEnvironment.Load(workspace.CreateOptions());

		Assert.IsTrue(environment.IsCurrent(workspace.CreateOptions()));
		Assert.IsFalse(environment.IsCurrent(other.CreateOptions()));
	}

	private static VirtualFileSystem Overlay(string path, string text) => new(new Dictionary<string, string> { [path] = text });
}
