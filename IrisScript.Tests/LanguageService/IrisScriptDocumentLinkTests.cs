using IrisScript.LanguageService;
using IrisScript.Tests.Support;

namespace IrisScript.Tests.LanguageService;

/// <summary>Pins the file each <c>#INCLUDE</c> link opens, by the compiler's include rules (PD-16, PD-37).</summary>
[TestClass]
[TestCategory("IO")]
public sealed class IrisScriptDocumentLinkTests
{
	private static readonly IrisScriptLanguageService s_service = new();

	[TestMethod]
	public void QuotedNameWithASpace_LinksTheFileBesideTheIncludingFile()
	{
		using TestWorkspace workspace = TestWorkspace.CreateEmpty().WithTextFile(Path.Combine("script", "My Levels.txt"), "[Level]\r\n");

		IrisScriptDocumentLink link = Links(workspace, "#INCLUDE \"My Levels.txt\"").Single();

		Assert.AreEqual(Path.Combine(workspace.ScriptDirectory, "My Levels.txt"), link.TargetPath);
		Assert.IsTrue(link.TargetExists);
		Assert.AreEqual(new ScriptRange(new(0, 10), new(0, 23)), link.Range);
	}

	[TestMethod]
	public void IncludeFromASubfolder_IsReadBesideTheIncludingFile()
	{
		using TestWorkspace workspace = TestWorkspace
			.CreateEmpty()
			.WithTextFile(Path.Combine("script", "levels", "Main.txt"), "#INCLUDE Inner.txt\r\n")
			.WithTextFile(Path.Combine("script", "levels", "Inner.txt"), "[Level]\r\n");

		var document = IrisScriptDocument.Parse("#INCLUDE Inner.txt");
		string documentPath = Path.Combine(workspace.ScriptDirectory, "levels", "Main.txt");

		IrisScriptDocumentLink link = s_service.GetDocumentLinks(document, documentPath, workspace.ScriptDirectory).Single();

		Assert.AreEqual(Path.Combine(workspace.ScriptDirectory, "levels", "Inner.txt"), link.TargetPath);
		Assert.IsTrue(link.TargetExists);
	}

	// The compiler drops the folder before the last backslash and looks in the script folder when the written path is absent (PD-16).
	[TestMethod]
	public void NameWithAFolderTheDiskLacks_FallsBackToTheScriptFolder()
	{
		using TestWorkspace workspace = TestWorkspace.CreateEmpty().WithTextFile(Path.Combine("script", "Levels.txt"), "[Level]\r\n");

		IrisScriptDocumentLink link = Links(workspace, "#INCLUDE \"missing\\Levels.txt\"").Single();

		Assert.AreEqual(Path.Combine(workspace.ScriptDirectory, "Levels.txt"), link.TargetPath);
		Assert.IsTrue(link.TargetExists);
	}

	[TestMethod]
	public void MissingFile_LinksThePathBesideTheIncludingFile_AsAbsent()
	{
		using TestWorkspace workspace = TestWorkspace.CreateEmpty().WithScript("[Level]\r\n");

		IrisScriptDocumentLink link = Links(workspace, "#INCLUDE Nowhere.txt").Single();

		Assert.AreEqual(Path.Combine(workspace.ScriptDirectory, "Nowhere.txt"), link.TargetPath);
		Assert.IsFalse(link.TargetExists);
	}

	[TestMethod]
	public void FileOfTheOverlay_CountsAsExisting()
	{
		using TestWorkspace workspace = TestWorkspace.CreateEmpty().WithScript("[Level]\r\n");

		string unsaved = Path.Combine(workspace.ScriptDirectory, "Unsaved.txt");
		var overlay = new VirtualFileSystem(new Dictionary<string, string> { [unsaved] = "[Level]\r\n" });

		IrisScriptDocumentLink link = s_service
			.GetDocumentLinks(IrisScriptDocument.Parse("#INCLUDE Unsaved.txt"), workspace.ScriptFile, workspace.ScriptDirectory, overlay)
			.Single();

		Assert.AreEqual(unsaved, link.TargetPath);
		Assert.IsTrue(link.TargetExists);
	}

	[TestMethod]
	public void Tr4Dialect_GivesNoLink()
	{
		using TestWorkspace workspace = TestWorkspace.CreateEmpty().WithScript("[Level]\r\n");

		var service = new IrisScriptLanguageService(IrisScriptDialect.Tr4);

		Assert.IsEmpty(service.GetDocumentLinks(IrisScriptDocument.Parse("#INCLUDE Script.txt"), workspace.ScriptFile, workspace.ScriptDirectory));
	}

	private static IReadOnlyList<IrisScriptDocumentLink> Links(TestWorkspace workspace, string text) =>
		s_service.GetDocumentLinks(IrisScriptDocument.Parse(text), workspace.ScriptFile, workspace.ScriptDirectory);
}
