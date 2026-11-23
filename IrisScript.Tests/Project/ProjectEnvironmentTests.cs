using System.Text;
using IrisScript.Project;
using IrisScript.Tests.Support;

namespace IrisScript.Tests.Project;

/// <summary>
/// Holds an analysis that takes a project environment to the analysis that loads its own: the same success, diagnostics and log,
/// whatever the inputs hold, so reading them once changes no result.
/// </summary>
[TestClass]
[TestCategory("IO")]
public sealed class ProjectEnvironmentTests
{
	private static readonly string[] s_scenarios =
	[
		"clean",
		"objects-missing",
		"objects-empty",
		"objects-without-statics",
		"objects-assigned-and-repeated",
		"objects-utf8-without-mark",
		"objects-utf16",
		"plugins-missing",
		"plugins-duplicate-in-a-subfolder",
		"plugins-bad-lines",
		"constants-extra-section",
		"constants-without-commands",
		"constants-with-mark",
		"constants-missing",
	];

	public static IEnumerable<object[]> Scenarios() => s_scenarios.Select(name => new object[] { name });

	[TestMethod]
	[DynamicData(nameof(Scenarios))]
	public void Analysis_WithALoadedEnvironment_ReportsWhatAPlainAnalysisReports(string scenario)
	{
		using var workspace = TestWorkspace.CreateCompilable();
		IrisScriptCompilerOptions options = Prepare(workspace, scenario);

		(AnalysisResult plain, IReadOnlyList<string> plainEntries) = Analyze(options, environment: null, useEnvironment: false);

		var environment = ProjectEnvironment.Load(options);

		// A second use of one environment must report the same again, so the analysis is run twice with it.
		for (int run = 0; run < 2; run++)
		{
			(AnalysisResult loaded, IReadOnlyList<string> loadedEntries) = Analyze(options, environment, useEnvironment: true);

			Assert.AreEqual(plain.Success, loaded.Success, scenario);
			Assert.AreEqual(plain.ReachedComposition, loaded.ReachedComposition, scenario);
			Assert.AreSequenceEqual(Describe(plain), Describe(loaded), scenario);
			Assert.AreEqual(plain.Log, loaded.Log, scenario);
			Assert.AreSequenceEqual(plainEntries, loadedEntries, scenario);
		}
	}

	[TestMethod]
	public void Scenarios_ReportSomethingInEachStep_SoTheComparisonHasWhatToCompare()
	{
		string[] codes = [];

		foreach (string scenario in s_scenarios)
		{
			using var workspace = TestWorkspace.CreateCompilable();
			(AnalysisResult result, _) = Analyze(Prepare(workspace, scenario), environment: null, useEnvironment: false);

			codes = [.. codes, .. result.Diagnostics.Select(diagnostic => diagnostic.Code)];
		}

		foreach (string code in new[] { DiagnosticIds.ObjectsHNotFound, DiagnosticIds.ObjectsHEnumMissing, DiagnosticIds.ObjectsHItemAssignsValue })
			Assert.Contains(code, codes);
	}

	[TestMethod]
	public void Analysis_WithAStaleEnvironment_LoadsItsOwn()
	{
		using TestWorkspace workspace = TestWorkspace.CreateCompilable().WithObjectsH(TestWorkspace.CleanObjectsHContent);
		IrisScriptCompilerOptions options = workspace.CreateOptions();

		var environment = ProjectEnvironment.Load(options);

		Assert.IsTrue(environment.IsCurrent(options));

		workspace.WithObjectsH("enum object_types\r\n{\r\n    A = 1,\r\n};\r\n");

		Assert.IsFalse(environment.IsCurrent(options));

		(AnalysisResult fresh, _) = Analyze(options, environment: null, useEnvironment: false);
		(AnalysisResult stale, _) = Analyze(options, environment, useEnvironment: true);

		Assert.AreSequenceEqual(Describe(fresh), Describe(stale));
		Assert.Contains(DiagnosticIds.ObjectsHEnumMissing, stale.Diagnostics.Select(diagnostic => diagnostic.Code));
	}

	[TestMethod]
	public void Analysis_OverTheOverlay_TakesTheEnvironmentOfTheOverlay()
	{
		using TestWorkspace workspace = TestWorkspace.CreateCompilable().WithObjectsH(TestWorkspace.CleanObjectsHContent);
		IrisScriptCompilerOptions options = workspace.CreateOptions();

		var overlay = new VirtualFileSystem(new Dictionary<string, string> { [workspace.PathOf("Objects.h")] = "enum object_types\r\n{\r\n    A = 1,\r\n};\r\n" });

		var environment = ProjectEnvironment.Load(options, overlay);

		Assert.IsTrue(environment.IsCurrent(options, overlay));
		Assert.IsFalse(environment.IsCurrent(options), "The disk holds another Objects.h than the overlay.");

		AnalysisResult viaOverlay = new IrisScriptCompiler { ConciseLogging = false }.Analyze(options, overlay, environment);
		AnalysisResult plain = new IrisScriptCompiler { ConciseLogging = false }.Analyze(options, overlay);

		Assert.AreSequenceEqual(Describe(plain), Describe(viaOverlay));
		Assert.AreEqual(plain.Log, viaOverlay.Log);
	}

	[TestMethod]
	public void IsCurrent_NeedsTheSameDialectAndPaths()
	{
		using var workspace = TestWorkspace.CreateCompilable();
		IrisScriptCompilerOptions options = workspace.CreateOptions();

		var environment = ProjectEnvironment.Load(options);

		Assert.IsTrue(environment.IsCurrent(options with { ScriptDirectory = "elsewhere", DeterministicSeed = 5.0 }), "The script folder and the seed are no input.");
		Assert.IsFalse(environment.IsCurrent(options with { EngineDirectory = Path.Combine(workspace.RootPath, "other") }));
		Assert.IsFalse(environment.IsCurrent(options with { PluginDirectory = Path.Combine(workspace.RootPath, "other") }));
		Assert.IsFalse(environment.IsCurrent(options with { ConstantsFilePath = Path.Combine(workspace.RootPath, "other.txt") }));
		Assert.IsFalse(environment.IsCurrent(options with { Dialect = IrisScriptDialect.Tr4 }));
	}

	[TestMethod]
	public void EnvironmentOfACompile_IsNeverCurrent_ForItWasLoadedWithoutAStamp()
	{
		using var workspace = TestWorkspace.CreateCompilable();
		IrisScriptCompilerOptions options = workspace.CreateOptions();

		ProjectEnvironment environment = ProjectEnvironmentLoader.Load(options, overlay: null, paths: null, takeStamp: false);

		Assert.IsNull(environment.Stamp);
		Assert.IsFalse(environment.IsCurrent(options));
	}

	[TestMethod]
	public void Load_OfADialectWithoutNg_ReadsTheShippedConstantsAndNoObjectsHOrPlugin()
	{
		using TestWorkspace workspace = TestWorkspace.CreateEmpty().WithObjectsH();
		var options = IrisScriptCompilerOptions.CreateDefaults(IrisScriptDialect.Tr4, workspace.RootPath, workspace.ScriptDirectory);

		ProjectEnvironment environment = ProjectEnvironmentLoader.Load(options, overlay: null, paths: null, takeStamp: true);

		Assert.IsTrue(environment.ConstantsLoaded, "The editor still tells the NG commands apart in a TR4 document.");
		Assert.IsGreaterThan(0, environment.Commands.Definitions.Count);
		Assert.IsEmpty(environment.ObjectsH.SlotConstants);
		Assert.IsEmpty(environment.PluginScripts);
	}

	private static IrisScriptCompilerOptions Prepare(TestWorkspace workspace, string scenario)
	{
		IrisScriptCompilerOptions options = workspace.CreateOptions();
		string constants = workspace.PathOf("constants.txt");

		switch (scenario)
		{
			case "clean":
				workspace.WithObjectsH(TestWorkspace.CleanObjectsHContent);
				break;

			case "objects-missing":
				break;

			case "objects-empty":
				workspace.WithObjectsH(string.Empty);
				break;

			case "objects-without-statics":
				workspace.WithObjectsH("enum object_types\r\n{\r\n    A,\r\n};\r\n");
				break;

			case "objects-assigned-and-repeated":
				workspace.WithObjectsH("enum object_types\r\n{\r\n    A = 5,\r\n    B,\r\n    B,\r\n};\r\nenum static_types\r\n{\r\n    S,\r\n};\r\n");
				break;

			case "objects-utf8-without-mark":
				workspace.WithTextFile("Objects.h", TestWorkspace.CleanObjectsHContent + "// caf\u00e9\r\n", new UTF8Encoding(false));
				break;

			case "objects-utf16":
				workspace.WithTextFile("Objects.h", TestWorkspace.CleanObjectsHContent, Encoding.Unicode);
				break;

			case "plugins-missing":
				workspace.WithObjectsH(TestWorkspace.CleanObjectsHContent);
				return options with { PluginDirectory = workspace.PathOf("no-plugins") };

			case "plugins-duplicate-in-a-subfolder":
				workspace.WithObjectsH(TestWorkspace.CleanObjectsHContent);
				workspace.WithPluginFile("PluginDup.script", "<START_CONSTANTS>\r\nDUP_ONE:5\r\n<END>\r\n");
				workspace.WithPluginFile(Path.Combine("Plugin_X", "PluginDup.script"), "<START_CONSTANTS>\r\nDUP_ONE:6\r\n<END>\r\n");
				break;

			case "plugins-bad-lines":
				workspace.WithObjectsH(TestWorkspace.CleanObjectsHContent);
				workspace.WithPluginFile("PluginBad.script", "<START_CONSTANTS>\r\nBAD LINE\r\nGOOD:5\r\nGOOD:7\r\n<END>\r\n");
				break;

			case "constants-extra-section":
				workspace.WithObjectsH(TestWorkspace.CleanObjectsHContent);
				File.WriteAllText(constants, File.ReadAllText(options.ConstantsFilePath, Encoding.Latin1) + "\r\n<START_CONSTANTS>\r\nBROKEN LINE\r\nNEWCONST:12\r\nNEWCONST:13\r\n<END>\r\n", Encoding.Latin1);
				return options with { ConstantsFilePath = constants };

			case "constants-without-commands":
				workspace.WithObjectsH(TestWorkspace.CleanObjectsHContent);
				File.WriteAllText(constants, "<START_CONSTANTS>\r\nFOO:1\r\n<END>\r\n", Encoding.Latin1);
				return options with { ConstantsFilePath = constants };

			case "constants-with-mark":
				workspace.WithObjectsH(TestWorkspace.CleanObjectsHContent);
				File.WriteAllText(constants, File.ReadAllText(options.ConstantsFilePath, Encoding.Latin1), new UTF8Encoding(true));
				return options with { ConstantsFilePath = constants };

			case "constants-missing":
				return options with { ConstantsFilePath = constants };

			default:
				Assert.Fail("Unknown scenario " + scenario);
				break;
		}

		return options;
	}

	private static (AnalysisResult Result, IReadOnlyList<string> Entries) Analyze(
		IrisScriptCompilerOptions options,
		ProjectEnvironment? environment,
		bool useEnvironment
	)
	{
		var compiler = new IrisScriptCompiler { ConciseLogging = false };
		var entries = new List<string>();

		compiler.LogEntryProduced += (_, e) => entries.Add(e.Entry.Severity + "|" + e.Entry.FormattedMessage);

		AnalysisResult result = useEnvironment ? compiler.Analyze(options, overlay: null, environment) : compiler.Analyze(options);

		return (result, entries);
	}

	private static IEnumerable<string> Describe(AnalysisResult result) =>
		result.Diagnostics.Select(diagnostic =>
			$"{diagnostic.Severity} {diagnostic.Code} {diagnostic.SourceFile}:{diagnostic.LineNumber}:{diagnostic.Column}:{diagnostic.Length} {diagnostic.Message}"
		);
}
