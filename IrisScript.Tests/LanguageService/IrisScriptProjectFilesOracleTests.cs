using IrisScript.Kernel.Runtime;
using IrisScript.LanguageService;
using IrisScript.Script;
using IrisScript.Tests.Support;

namespace IrisScript.Tests.LanguageService;

/// <summary>
/// Holds the files that <see cref="IrisScriptProjectFiles"/> finds to the files the compiler reads, on every checked-in fixture
/// workspace: the script and the includes it opens, and the language files its <c>[Language]</c> section lists.
/// </summary>
/// <remarks>
/// The service walks the includes without stopping at an error, and the compiler stops at the first one, so the comparison needs a
/// workspace whose analysis reaches the NG compile, where the compiler has read the whole script and its parse succeeded. Every
/// fixture workspace is one, and the test fails for a workspace that is not.
/// </remarks>
[TestClass]
[TestCategory("IO")]
public sealed class IrisScriptProjectFilesOracleTests
{
	[TestMethod]
	[DynamicData(nameof(FixtureWorkspaces.Names), typeof(FixtureWorkspaces))]
	public void ProjectFiles_OfEachWorkspace_AreTheFilesTheCompilerReads(string workspaceName)
	{
		using TestWorkspace workspace = TestWorkspace.CreateEmpty().CopyTreeFrom(FixtureWorkspaces.DirectoryOf(workspaceName));
		IrisScriptCompilerOptions options = workspace.CreateOptions();

		AnalysisResult analysis = workspace.Analyze(options);

		Assert.IsNotNull(analysis.ScriptModel, $"{workspaceName}: the analysis did not reach the parse.\n{analysis.Log}");

		var unit = new UnitRun();
		string scriptDirectory = unit.Run.PathResolver.ResolveFullPath(options.ScriptDirectory);
		string scriptFile = unit.Run.PathResolver.ResolveFullPath(Path.Combine(options.ScriptDirectory, CompilerFileNames.ScriptTxt));

		ScriptSource? source = unit.CreateScriptParser().ReadSource(scriptFile, scriptDirectory, overlay: null, CancellationToken.None);

		Assert.IsNotNull(source, $"{workspaceName}: the compiler found no script.");
		Assert.IsNull(source.ReadError, $"{workspaceName}: the compiler stopped reading at {source.ReadError?.Message}");

		string[] compilerFiles = [.. source.Files.Select(file => file.FilePath).Distinct(StringComparer.OrdinalIgnoreCase)];

		string[] compilerLanguages =
		[
			.. analysis
				.ScriptModel.Parsed.LanguageFiles.Select(name => unit.Run.PathResolver.ResolveScriptPath(scriptDirectory, name))
				.Distinct(StringComparer.OrdinalIgnoreCase),
		];

		var files = IrisScriptProjectFiles.Read(options);

		string[] serviceFiles =
		[
			.. files
				.Includes.Where(include => include.TargetExists)
				.Select(include => include.TargetPath)
				.Prepend(files.ScriptFile)
				.Distinct(StringComparer.OrdinalIgnoreCase),
		];

		Assert.AreSequenceEqual(
			compilerFiles,
			serviceFiles,
			$"{workspaceName}: the script files, the script first and then each include in reading order."
		);
		Assert.AreSequenceEqual(compilerLanguages, files.LanguageFiles, $"{workspaceName}: the language files, in the order of their File= lines.");

		foreach (string file in compilerFiles)
			Assert.AreEqual(IrisScriptDocumentKind.Script, files.KindOf(file), $"{workspaceName}: {file}");

		foreach (string file in compilerLanguages)
			Assert.AreEqual(IrisScriptDocumentKind.Language, files.KindOf(file), $"{workspaceName}: {file}");
	}

	// The comparison says nothing about a project whose files it never meets, so the fixtures must hold includes and several languages.
	[TestMethod]
	public void Fixtures_HoldIncludesAndSeveralLanguages()
	{
		int includes = 0;
		int multiLanguage = 0;

		foreach (string name in FixtureWorkspaces.Names().Select(row => (string)row[0]))
		{
			var options = IrisScriptCompilerOptions.CreateDefaults(IrisScriptDialect.Trng, FixtureWorkspaces.DirectoryOf(name), mainLanguage: "English");
			var files = IrisScriptProjectFiles.Read(options);

			includes += files.Includes.Count;
			multiLanguage += files.LanguageFiles.Count > 1 ? 1 : 0;
		}

		Assert.IsGreaterThan(5, includes, "The fixtures hold too few #INCLUDE lines to prove anything.");
		Assert.IsGreaterThan(1, multiLanguage, "The fixtures hold too few projects of several languages to prove anything.");
	}
}
