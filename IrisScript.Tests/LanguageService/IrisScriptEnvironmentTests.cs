using IrisScript.LanguageService;
using IrisScript.Tests.Support;
using static IrisScript.Tests.LanguageService.LanguageServiceFixtures;

namespace IrisScript.Tests.LanguageService;

[TestClass]
[TestCategory("Fast")]
public sealed class IrisScriptEnvironmentTests
{
	[TestMethod]
	public void PluginConstants_AreReadByTheCompilersDiscoveryWithTheirRemarks()
	{
		IrisScriptEnvironment environment = CreateEnvironment();

		Assert.AreSequenceEqual(
			[
				new ReferencePluginConstant("Plugin_Test", "PTEST_ONE", 5, "First line\nSecond line"),
				new ReferencePluginConstant("Plugin_Test", "PTEST_TWO", 16, description: null),
			],
			environment.PluginConstants
		);
	}

	[TestMethod]
	public void ObjectsH_GivesItsSlotsAndStaticsInPositionOrder()
	{
		IrisScriptEnvironment environment = CreateEnvironment();

		Assert.AreSequenceEqual(
			[
				new ReferenceSlot(0, "LARA"),
				new ReferenceSlot(1, "PISTOLS_ANIM"),
				new ReferenceSlot(2, "SLOT_TEST"),
				new ReferenceSlot(3, "NUMBER_OBJECTS"),
			],
			environment.Moveables
		);

		Assert.AreSequenceEqual([new ReferenceSlot(0, "PLANT0"), new ReferenceSlot(1, "STATIC_TEST")], environment.Statics);
		DiagnosticAssert.NoDiagnostics(environment.Diagnostics);
	}

	[TestMethod]
	public void MissingObjectsH_LeavesTheSlotsEmptyWithTheCompilersWarning()
	{
		IrisScriptEnvironment environment = CreateEnvironment(objectsH: null);

		Assert.IsEmpty(environment.Moveables);
		Assert.StartsWith("Objects.h was not found: ", environment.Diagnostics.Single().Message);
		Assert.IsTrue(environment.Diagnostics.Single().IsWarning);
	}

	[TestMethod]
	public void ConstantsFileOfTheOverlay_IsReadInPlaceOfTheOneOnDisk()
	{
		string root = Path.Combine(TestWorkspace.TempRoot, "service-" + Guid.NewGuid().ToString("N"));
		IrisScriptCompilerOptions options = OptionsFor(root) with { ConstantsFilePath = Path.Combine(root, "scripter_constants.txt") };

		var overlay = new VirtualFileSystem(
			new Dictionary<string, string>
			{
				[options.ConstantsFilePath] = "<START_CONSTANTS>\r\nMY_CONSTANT:7 ;Mine\r\n<END>\r\n",
				[Path.Combine(root, "Objects.h")] = UnitRun.ObjectsHText,
			}
		);

		var environment = IrisScriptEnvironment.Load(options, overlay);

		Assert.AreSequenceEqual([new ReferenceConstant("MY_CONSTANT", 7, "Mine")], environment.Reference.Constants);
	}

	// The environment words no option problem of its own: each finding is the one the compiler's option checks give, with its code,
	// and the full list is pinned in the order the environment reports it.
	[TestMethod]
	public void OptionProblems_AreTheFindingsOfTheCompilersOwnChecks()
	{
		string root = Path.Combine(TestWorkspace.TempRoot, "service-" + Guid.NewGuid().ToString("N"));

		IrisScriptCompilerOptions options = OptionsFor(root) with
		{
			EngineDirectory = string.Empty,
			PluginDirectory = Path.Combine(root, "no-such-plugins"),
			ConstantsFilePath = Path.Combine(root, "no-such-constants.txt"),
		};

		string[] expected =
		[
			$"{DiagnosticSeverity.Error} {DiagnosticIds.OptionPathNotFound} Constants file was not found: {options.ConstantsFilePath}",
			$"{DiagnosticSeverity.Error} {DiagnosticIds.OptionPathNotSet} Engine folder path is not set",
			$"{DiagnosticSeverity.Warning} {DiagnosticIds.OptionPathNotFound} Plugin folder was not found: {options.PluginDirectory}",
		];

		Assert.AreSequenceEqual(expected, Describe(IrisScriptEnvironment.Load(options)));
	}

	[TestMethod]
	public void BlankPluginFolder_IsTheCompilersError_AndReadsNoPluginScript()
	{
		using TestWorkspace workspace = TestWorkspace.Create().WithObjectsH(TestWorkspace.CleanObjectsHContent);

		IrisScriptCompilerOptions options = workspace.CreateOptions() with { PluginDirectory = " " };

		string[] expected = [$"{DiagnosticSeverity.Error} {DiagnosticIds.OptionPathNotSet} Plugin folder path is not set"];

		Assert.AreSequenceEqual(expected, Describe(IrisScriptEnvironment.Load(options)));
	}

	// A compile stops at an option error, where the service reads what the folder should hold anyway, so a folder that is missing
	// or is a file reports its own finding and then the missing Objects.h.
	[TestMethod]
	public void MissingEngineFolder_GivesTheCompilersErrorAndTheMissingObjectsH()
	{
		using var workspace = TestWorkspace.Create();

		IrisScriptCompilerOptions options = workspace.CreateOptions() with { EngineDirectory = workspace.PathOf("no-such-engine"), PluginDirectory = workspace.RootPath };

		string[] expected =
		[
			$"{DiagnosticSeverity.Error} {DiagnosticIds.OptionPathNotFound} Engine folder was not found: {options.EngineDirectory}",
			$"{DiagnosticSeverity.Warning} {DiagnosticIds.ObjectsHNotFound} Objects.h was not found: {Path.Combine(options.EngineDirectory, "Objects.h")}",
		];

		Assert.AreSequenceEqual(expected, Describe(IrisScriptEnvironment.Load(options)));
	}

	[TestMethod]
	public void EngineFolderThatIsAFile_GivesTheCompilersErrorAndTheMissingObjectsH()
	{
		using TestWorkspace workspace = TestWorkspace.Create().WithTextFile("engine.txt", "not a folder");

		IrisScriptCompilerOptions options = workspace.CreateOptions() with { EngineDirectory = workspace.PathOf("engine.txt"), PluginDirectory = workspace.RootPath };

		string[] expected =
		[
			$"{DiagnosticSeverity.Error} {DiagnosticIds.OptionPathWrongKind} Engine folder is a file, not a folder: {options.EngineDirectory}",
			$"{DiagnosticSeverity.Warning} {DiagnosticIds.ObjectsHNotFound} Objects.h was not found: {Path.Combine(options.EngineDirectory, "Objects.h")}",
		];

		Assert.AreSequenceEqual(expected, Describe(IrisScriptEnvironment.Load(options)));
	}

	private static string[] Describe(IrisScriptEnvironment environment) =>
		[.. environment.Diagnostics.Select(diagnostic => $"{diagnostic.Severity} {diagnostic.Code} {diagnostic.Message}")];
}
