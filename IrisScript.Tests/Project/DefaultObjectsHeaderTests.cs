using IrisScript.Kernel.Diagnostics;
using IrisScript.LanguageService;
using IrisScript.Tests.Support;

namespace IrisScript.Tests.Project;

/// <summary>
/// The default <c>Objects.h</c> of the options, which a run reads when the engine folder holds none: the engine folder's file
/// wins, the default fills in for a missing one, and the environment follows the file that it chose.
/// </summary>
[TestClass]
[TestCategory("IO")]
public sealed class DefaultObjectsHeaderTests
{
	private const string EngineHeader = "enum object_types\r\n{\r\n    ENGINE_SLOT,\r\n};\r\n\r\nenum static_types\r\n{\r\n    ENGINE_STATIC,\r\n};\r\n";
	private const string DefaultHeader = "enum object_types\r\n{\r\n    DEFAULT_SLOT,\r\n};\r\n\r\nenum static_types\r\n{\r\n    DEFAULT_STATIC,\r\n};\r\n";

	[TestMethod]
	public void EngineFolderFile_WinsOverTheDefault()
	{
		using TestWorkspace workspace = TestWorkspace.CreateClean().WithObjectsH(EngineHeader);
		using TestWorkspace shared = TestWorkspace.CreateEmpty().WithTextFile("Objects.h", DefaultHeader);

		IrisScriptCompilerOptions options = workspace.CreateOptions() with { DefaultObjectsHeaderPath = shared.PathOf("Objects.h") };

		IrisScriptEnvironment environment = IrisScriptEnvironment.Load(options);

		Assert.AreSequenceEqual(["ENGINE_SLOT"], environment.Moveables.Select(slot => slot.Name));
		Assert.IsEmpty(environment.Diagnostics.Where(diagnostic => diagnostic.Code == DiagnosticIds.ObjectsHNotFound));
	}

	[TestMethod]
	public void Default_IsReadWhenTheEngineFolderHasNone_WithoutAWarningAndWithSlotNamesResolving()
	{
		using TestWorkspace workspace = TestWorkspace.CreateCompilable(TestScripts.LanguageAndLevel + "Enemy= SKELETON,1,2,3,4\n");
		using TestWorkspace shared = TestWorkspace.CreateEmpty().WithStockObjectsH();

		IrisScriptCompilerOptions options = workspace.CreateOptions() with { DefaultObjectsHeaderPath = shared.PathOf("Objects.h") };

		TestCompileResult result = workspace.Compile(options);

		Assert.IsTrue(result.Success, result.Log);
		Assert.IsEmpty(result.Diagnostics.Where(diagnostic => diagnostic.Code == DiagnosticIds.ObjectsHNotFound), result.Log);
		Assert.IsFalse(File.Exists(workspace.PathOf("Objects.h")), "The compile writes nothing into the project.");

		AnalysisResult analysis = workspace.Analyze(options);

		Assert.IsEmpty(analysis.Diagnostics.Where(diagnostic => diagnostic.Code == DiagnosticIds.ObjectsHNotFound));
	}

	[TestMethod]
	public void CompiledBytes_AreTheSameForTheEngineFolderFileAndTheDefaultWithTheSameContent()
	{
		const string script = TestScripts.LanguageAndLevel + "Enemy= SKELETON,1,2,3,4\n";

		using TestWorkspace inEngineFolder = TestWorkspace.CreateCompilable(script).WithStockObjectsH();
		using TestWorkspace withDefault = TestWorkspace.CreateCompilable(script);
		using TestWorkspace shared = TestWorkspace.CreateEmpty().WithStockObjectsH();

		TestCompileResult first = inEngineFolder.Compile();
		TestCompileResult second = withDefault.Compile(withDefault.CreateOptions() with { DefaultObjectsHeaderPath = shared.PathOf("Objects.h") });

		Assert.IsTrue(first.Success, first.Log);
		Assert.IsTrue(second.Success, second.Log);
		Assert.AreSequenceEqual(inEngineFolder.ReadScriptDat(), withDefault.ReadScriptDat());
	}

	[TestMethod]
	public void DiagnosticsOfTheDefault_NameTheDefaultFile()
	{
		using TestWorkspace workspace = TestWorkspace.CreateCompilable();
		using TestWorkspace shared = TestWorkspace.CreateEmpty().WithObjectsH();

		string defaultPath = shared.PathOf("Objects.h");
		IrisScriptCompilerOptions options = workspace.CreateOptions() with { DefaultObjectsHeaderPath = defaultPath };

		TestCompileResult result = workspace.Compile(options);

		CompilerDiagnostic[] assigned = [.. result.Diagnostics.Where(diagnostic => diagnostic.Code == DiagnosticIds.ObjectsHItemAssignsValue)];

		Assert.HasCount(2, assigned, result.Log);
		Assert.IsEmpty(assigned.Where(diagnostic => diagnostic.SourceFile != defaultPath));
	}

	[TestMethod]
	public void NeitherFile_GivesTheWarningThatNamesTheEngineFolderPath()
	{
		using TestWorkspace workspace = TestWorkspace.CreateCompilable();

		TestCompileResult result = workspace.Compile();

		CompilerDiagnostic warning = result.Diagnostics.Single(diagnostic => diagnostic.Code == DiagnosticIds.ObjectsHNotFound);

		Assert.AreEqual($"Objects.h was not found: {workspace.PathOf("Objects.h")}", warning.Message);
		Assert.AreEqual(workspace.PathOf("Objects.h"), warning.SourceFile);
	}

	[TestMethod]
	public void DefaultThatDoesNotExist_GivesTheWarningThatNamesBothPaths()
	{
		using TestWorkspace workspace = TestWorkspace.CreateCompilable();

		string missing = workspace.PathOf(Path.Combine("shared", "Objects.h"));
		TestCompileResult result = workspace.Compile(workspace.CreateOptions() with { DefaultObjectsHeaderPath = missing });

		CompilerDiagnostic warning = result.Diagnostics.Single(diagnostic => diagnostic.Code == DiagnosticIds.ObjectsHNotFound);

		Assert.AreEqual($"Objects.h was not found: {workspace.PathOf("Objects.h")}; the default Objects.h was not found either: {missing}", warning.Message);
		Assert.AreEqual(workspace.PathOf("Objects.h"), warning.SourceFile);
	}

	[TestMethod]
	public void EnvironmentRereads_WhenAnEngineFolderFileAppearsAfterTheDefaultWasUsed()
	{
		using TestWorkspace workspace = TestWorkspace.Create();
		using TestWorkspace shared = TestWorkspace.CreateEmpty().WithTextFile("Objects.h", DefaultHeader);

		var cache = new IrisScriptEnvironmentCache();
		IrisScriptCompilerOptions options = workspace.CreateOptions() with { DefaultObjectsHeaderPath = shared.PathOf("Objects.h") };

		IrisScriptEnvironment first = cache.GetEnvironment(options);

		Assert.AreSequenceEqual(["DEFAULT_SLOT"], first.Moveables.Select(slot => slot.Name));
		Assert.AreSame(first, cache.GetEnvironment(options), "An unchanged default is read once.");

		workspace.WithObjectsH(EngineHeader);

		IrisScriptEnvironment second = cache.GetEnvironment(options);

		Assert.AreNotSame(first, second);
		Assert.AreSequenceEqual(["ENGINE_SLOT"], second.Moveables.Select(slot => slot.Name));
	}

	[TestMethod]
	public void EnvironmentRereads_WhenTheEngineFolderFileDisappearsOrTheDefaultAppears()
	{
		using TestWorkspace workspace = TestWorkspace.Create().WithObjectsH(EngineHeader);
		using TestWorkspace shared = TestWorkspace.CreateEmpty();

		var cache = new IrisScriptEnvironmentCache();
		IrisScriptCompilerOptions options = workspace.CreateOptions() with { DefaultObjectsHeaderPath = shared.PathOf("Objects.h") };

		IrisScriptEnvironment engine = cache.GetEnvironment(options);

		File.Delete(workspace.PathOf("Objects.h"));

		IrisScriptEnvironment none = cache.GetEnvironment(options);

		Assert.AreNotSame(engine, none);
		Assert.IsEmpty(none.Moveables);

		shared.WithTextFile("Objects.h", DefaultHeader);

		IrisScriptEnvironment fallback = cache.GetEnvironment(options);

		Assert.AreNotSame(none, fallback);
		Assert.AreSequenceEqual(["DEFAULT_SLOT"], fallback.Moveables.Select(slot => slot.Name));
	}

	[TestMethod]
	public void EngineFolderFileOfTheOverlay_WinsOverTheDefault_AndTheDefaultIsReadOnceTheBufferIsGone()
	{
		using TestWorkspace workspace = TestWorkspace.Create();
		using TestWorkspace shared = TestWorkspace.CreateEmpty().WithTextFile("Objects.h", DefaultHeader);

		var cache = new IrisScriptEnvironmentCache();
		IrisScriptCompilerOptions options = workspace.CreateOptions() with { DefaultObjectsHeaderPath = shared.PathOf("Objects.h") };
		var overlay = new VirtualFileSystem(new Dictionary<string, string> { [workspace.PathOf("Objects.h")] = EngineHeader });

		IrisScriptEnvironment buffered = cache.GetEnvironment(options, overlay);

		Assert.IsFalse(File.Exists(workspace.PathOf("Objects.h")), "The engine header exists only as an unsaved buffer.");
		Assert.AreSequenceEqual(["ENGINE_SLOT"], buffered.Moveables.Select(slot => slot.Name));

		IrisScriptEnvironment saved = cache.GetEnvironment(options);

		Assert.AreNotSame(buffered, saved);
		Assert.AreSequenceEqual(["DEFAULT_SLOT"], saved.Moveables.Select(slot => slot.Name));
	}

	[TestMethod]
	public void DefaultThatIsTheEnginePath_GivesTheWarningThatNamesItOnce()
	{
		using TestWorkspace workspace = TestWorkspace.CreateCompilable();

		string enginePath = workspace.PathOf("Objects.h");
		TestCompileResult result = workspace.Compile(workspace.CreateOptions() with { DefaultObjectsHeaderPath = enginePath });

		CompilerDiagnostic warning = result.Diagnostics.Single(diagnostic => diagnostic.Code == DiagnosticIds.ObjectsHNotFound);

		Assert.AreEqual($"Objects.h was not found: {enginePath}", warning.Message);
	}

	[TestMethod]
	public void DefaultThatIsTheEnginePathInAnotherCase_GivesTheWarningThatNamesItOnce()
	{
		using TestWorkspace workspace = TestWorkspace.CreateCompilable();

		string enginePath = workspace.PathOf("Objects.h");
		TestCompileResult result = workspace.Compile(workspace.CreateOptions() with { DefaultObjectsHeaderPath = enginePath.ToUpperInvariant() });

		CompilerDiagnostic warning = result.Diagnostics.Single(diagnostic => diagnostic.Code == DiagnosticIds.ObjectsHNotFound);

		Assert.AreEqual($"Objects.h was not found: {enginePath}", warning.Message);
	}

	[TestMethod]
	public void EnvironmentIsNotCurrent_ForAnotherDefaultPath()
	{
		// The engine header exists, so only the comparison of the default paths can tell the two options apart.
		using TestWorkspace workspace = TestWorkspace.Create().WithObjectsH(EngineHeader);
		using TestWorkspace shared = TestWorkspace.CreateEmpty().WithTextFile("Objects.h", DefaultHeader);

		IrisScriptCompilerOptions options = workspace.CreateOptions() with { DefaultObjectsHeaderPath = shared.PathOf("Objects.h") };
		IrisScriptEnvironment environment = IrisScriptEnvironment.Load(options);

		Assert.IsTrue(environment.IsCurrent(options));
		Assert.IsFalse(environment.IsCurrent(options with { DefaultObjectsHeaderPath = null }));
		Assert.IsFalse(environment.IsCurrent(options with { DefaultObjectsHeaderPath = workspace.PathOf("Other.h") }));
	}
}
