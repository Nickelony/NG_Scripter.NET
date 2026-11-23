using IrisScript.LanguageService;
using IrisScript.Tests.Support;

namespace IrisScript.Tests.LanguageService;

/// <summary>Pins the include graph and the language files of a project, and the analysis of one buffer of it.</summary>
[TestClass]
[TestCategory("IO")]
public sealed class IrisScriptProjectFilesTests
{
	private const string Script = "[Language]\nFile= 0, English.txt\nFile= 1, French.txt\n#INCLUDE \"levels.txt\"\n#INCLUDE missing.txt\n";

	[TestMethod]
	public void IncludeGraph_FollowsEachIncludeOnce_AndMarksAMissingOne()
	{
		using TestWorkspace workspace = CreateProject();

		var files = IrisScriptProjectFiles.Read(workspace.CreateOptions());

		Assert.AreSequenceEqual(
			[
				("Script.txt", "levels.txt", true),
				("levels.txt", "inner.txt", true),
				("inner.txt", "levels.txt", true),
				("Script.txt", "missing.txt", false),
			],
			files.Includes.Select(include => (Path.GetFileName(include.IncludingFile), Path.GetFileName(include.TargetPath), include.TargetExists))
		);

		Assert.AreSequenceEqual(
			[Path.Combine(workspace.ScriptDirectory, "English.txt"), Path.Combine(workspace.ScriptDirectory, "French.txt")],
			files.LanguageFiles
		);
	}

	[TestMethod]
	public void KindOf_TellsTheGrammarOfEachFileOfTheProject()
	{
		using TestWorkspace workspace = CreateProject();

		var files = IrisScriptProjectFiles.Read(workspace.CreateOptions());

		Assert.AreEqual(IrisScriptDocumentKind.Script, files.KindOf(workspace.ScriptFile));
		Assert.AreEqual(IrisScriptDocumentKind.Script, files.KindOf(Path.Combine(workspace.ScriptDirectory, "inner.txt")));
		Assert.AreEqual(IrisScriptDocumentKind.Language, files.KindOf(Path.Combine(workspace.ScriptDirectory, "French.txt")));
		Assert.IsNull(files.KindOf(Path.Combine(workspace.ScriptDirectory, "unrelated.txt")));
	}

	// An editor analyzes the unsaved buffer of an include on its own, against the environment it keeps for the project.
	[TestMethod]
	public void UnsavedIncludeBuffer_IsReadAndAnalyzedOnItsOwn()
	{
		using TestWorkspace workspace = CreateProject();

		string levels = Path.Combine(workspace.ScriptDirectory, "levels.txt");
		const string buffer = "[Level]\nName= Edited\n#INCLUDE \"added.txt\"\nSnow= MY_SNOW\n#DEFINE MY_SNOW 2\n";

		var overlay = new VirtualFileSystem(new Dictionary<string, string> { [levels] = buffer });
		IrisScriptCompilerOptions options = workspace.CreateOptions();

		var files = IrisScriptProjectFiles.Read(options, overlay);
		IrisScriptEnvironment environment = new IrisScriptEnvironmentCache().GetEnvironment(options, overlay);

		var service = new IrisScriptLanguageService();
		var document = IrisScriptDocument.Parse(buffer, files.KindOf(levels) ?? IrisScriptDocumentKind.Script);

		Assert.AreSequenceEqual(
			["added.txt"],
			files.Includes.Where(include => include.IncludingFile == levels).Select(include => Path.GetFileName(include.TargetPath))
		);
		Assert.AreEqual(
			Path.Combine(workspace.ScriptDirectory, "added.txt"),
			service.GetDocumentLinks(document, levels, workspace.ScriptDirectory, overlay).Single().TargetPath
		);
		Assert.Contains(
			IrisScriptTokenType.Define,
			service.GetSemanticTokens(document, environment).Where(token => token.Line == 3).Select(token => token.Type)
		);
	}

	// The compiler fails a File= line above the first section, and a line of an include above its header takes the section of the
	// line that includes it, so only the include that stands in [Language] adds a language file.
	[TestMethod]
	public void LanguageFiles_AreTheFileLinesOfTheLanguageSection_ThroughTheIncludesThatStandInIt()
	{
		using TestWorkspace workspace = TestWorkspace
			.CreateEmpty()
			.WithScript("File= 7, Above.txt\n#INCLUDE \"a.txt\"\n[Language]\nFile= 0, English.txt\n#INCLUDE \"b.txt\"\n[Level]\n#INCLUDE \"c.txt\"\n")
			.WithTextFile(Path.Combine("script", "a.txt"), "File= 9, Junk.txt\n")
			.WithTextFile(Path.Combine("script", "b.txt"), "File= 1, French.txt\n#INCLUDE \"d.txt\"\n")
			.WithTextFile(Path.Combine("script", "c.txt"), "File= 2, InLevel.txt\n[Language]\nFile= 3, German.txt\n")
			.WithTextFile(Path.Combine("script", "d.txt"), "File= 4, Nested.txt\n");

		var files = IrisScriptProjectFiles.Read(workspace.CreateOptions());

		Assert.AreSequenceEqual(
			["English.txt", "French.txt", "Nested.txt", "German.txt"],
			files.LanguageFiles.Select(path => Path.GetFileName(path))
		);

		Assert.IsNull(files.KindOf(Path.Combine(workspace.ScriptDirectory, "Junk.txt")));
		Assert.IsNull(files.KindOf(Path.Combine(workspace.ScriptDirectory, "Above.txt")));
		Assert.IsNull(files.KindOf(Path.Combine(workspace.ScriptDirectory, "InLevel.txt")));
		Assert.AreEqual(IrisScriptDocumentKind.Language, files.KindOf(Path.Combine(workspace.ScriptDirectory, "Nested.txt")));
	}

	// The compiler reads an include as part of one stream: the [Language] section that an include opens carries on in the including file
	// until its next header, so the File= line after the include is a language file.
	[TestMethod]
	public void FileLineAfterAnIncludeThatOpensLanguage_IsALanguageFile()
	{
		using TestWorkspace workspace = TestWorkspace
			.CreateEmpty()
			.WithScript("[Options]\n#INCLUDE \"lang.txt\"\nFile= 1, French.txt\n[Level]\nFile= 2, Nope.txt\n")
			.WithTextFile(Path.Combine("script", "lang.txt"), "[Language]\nFile= 0, English.txt\n");

		var files = IrisScriptProjectFiles.Read(workspace.CreateOptions());

		Assert.AreSequenceEqual(["English.txt", "French.txt"], files.LanguageFiles.Select(path => Path.GetFileName(path)));
		Assert.AreEqual(IrisScriptDocumentKind.Language, files.KindOf(Path.Combine(workspace.ScriptDirectory, "French.txt")));
		Assert.IsNull(files.KindOf(Path.Combine(workspace.ScriptDirectory, "Nope.txt")));
	}

	// The compiler reads the name from its normalized line, which collapses a run of blanks, so it opens "Levels A.txt" for the name written
	// with two spaces. The link, the include graph and the grammar of the file follow the file the compiler opens.
	[TestMethod]
	[DataRow("#INCLUDE \"Levels  A.txt\"\n")]
	[DataRow("#INCLUDE \"Levels\t A.txt\"\n")]
	public void IncludeNameWithARunOfBlanks_IsTheFileTheCompilerOpens(string includeLine)
	{
		using TestWorkspace workspace = TestWorkspace
			.CreateCompilable(TestScripts.Language + includeLine)
			.WithTextFile(Path.Combine("script", "Levels A.txt"), TestScripts.Level);

		string opened = Path.Combine(workspace.ScriptDirectory, "Levels A.txt");

		TestCompileResult result = workspace.Compile();

		Assert.IsTrue(result.Success, result.Log);

		var files = IrisScriptProjectFiles.Read(workspace.CreateOptions());
		IrisScriptInclude include = files.Includes.Single();

		Assert.AreEqual(opened, include.TargetPath);
		Assert.IsTrue(include.TargetExists);
		Assert.AreEqual(IrisScriptDocumentKind.Script, files.KindOf(opened));

		IrisScriptDocumentLink link = new IrisScriptLanguageService()
			.GetDocumentLinks(IrisScriptDocument.Parse(includeLine), workspace.ScriptFile, workspace.ScriptDirectory)
			.Single();

		Assert.AreEqual(opened, link.TargetPath);
		Assert.IsTrue(link.TargetExists);
	}

	// A blank at the edge of a quoted name is part of it for the compiler, which trims only the whole line, so " A.txt" is no "A.txt".
	[TestMethod]
	public void IncludeNameWithALeadingBlank_IsNotTheFileWithoutIt()
	{
		using TestWorkspace workspace = TestWorkspace
			.CreateCompilable(TestScripts.Language + "#INCLUDE \" A.txt\"\n")
			.WithTextFile(Path.Combine("script", "A.txt"), TestScripts.Level);

		Assert.IsFalse(workspace.Compile().Success);

		IrisScriptDocumentLink link = new IrisScriptLanguageService()
			.GetDocumentLinks(IrisScriptDocument.Parse("#INCLUDE \" A.txt\""), workspace.ScriptFile, workspace.ScriptDirectory)
			.Single();

		Assert.IsFalse(link.TargetExists);
		Assert.AreEqual(" A.txt", Path.GetFileName(link.TargetPath));
	}

	// VB6 reads a file with Line Input, which stops at a Ctrl-Z, so the compiler never reads the lines after it. The walk reads the files as
	// the compiler does, on disk and in the overlay, and finds no include and no language file there.
	[TestMethod]
	public void LinesAfterACtrlZ_AreNotReadByTheWalk_AsTheCompilerDoesNotReadThem()
	{
		using TestWorkspace workspace = TestWorkspace
			.CreateEmpty()
			.WithScript("[Language]\nFile= 0, English.txt\n#INCLUDE \"a.txt\"\n\u001A\n#INCLUDE \"b.txt\"\n")
			.WithTextFile(Path.Combine("script", "a.txt"), "File= 1, French.txt\n\u001A\nFile= 2, Ghost.txt\n")
			.WithTextFile(Path.Combine("script", "b.txt"), "File= 3, Never.txt\n");

		var files = IrisScriptProjectFiles.Read(workspace.CreateOptions());

		Assert.AreSequenceEqual(["a.txt"], files.Includes.Select(include => Path.GetFileName(include.TargetPath)));
		Assert.AreSequenceEqual(["English.txt", "French.txt"], files.LanguageFiles.Select(path => Path.GetFileName(path)));

		string unsaved = Path.Combine(workspace.ScriptDirectory, "a.txt");
		var overlay = new VirtualFileSystem(new Dictionary<string, string> { [unsaved] = "File= 1, Spanish.txt\u001AFile= 2, Ghost.txt\n" });

		Assert.AreSequenceEqual(
			["English.txt", "Spanish.txt"],
			IrisScriptProjectFiles.Read(workspace.CreateOptions(), overlay).LanguageFiles.Select(path => Path.GetFileName(path))
		);
	}

	private static TestWorkspace CreateProject()
	{
		return TestWorkspace
			.Create(Script)
			.WithObjectsH()
			.WithLanguageFile("English.txt", "[Strings]\nA\n")
			.WithLanguageFile("French.txt", "[Strings]\nA\n")
			.WithTextFile(Path.Combine("script", "levels.txt"), "[Level]\nName= A\n#INCLUDE inner.txt\n")
			.WithTextFile(Path.Combine("script", "inner.txt"), "Horizon= ENABLED\n#INCLUDE levels.txt\n");
	}
}
