using IrisScript.Tests.Support;

namespace IrisScript.Tests.Pipeline;

/// <summary>Covers the TR4 dialect of a compile: what it needs, what it writes and what it leaves out.</summary>
[TestClass]
public sealed class Tr4CompileTests
{
	private const string TemplateScript =
		"[PSXExtensions]\r\nLevel= .PSX\r\nCut= .CUT\r\nFMV= .FMV\r\n\r\n[PCExtensions]\r\nLevel= .TR4\r\nCut= .TR4\r\nFMV= .BIK\r\n\r\n"
		+ "[Language]\r\nFile= 0, ENGLISH.TXT\r\n\r\n[Options]\r\nTitle= ENABLED\r\nPlayAnyLevel= ENABLED\r\n\r\n"
		+ "[Title]\r\nLoadCamera= 1, 2, 3, 4, 5, 6, 7\r\nLevel= DATA\\TITLE, 104\r\n\r\n[Level]\r\nName= First\r\nLoadCamera= 1, 2, 3, 4, 5, 6, 7\r\nLevel= DATA\\FIRST, 110\r\n";

	[TestMethod]
	[TestCategory("IO")]
	public void Compile_Tr4WithoutNgFiles_WritesTheScriptDatAndEveryLanguage()
	{
		using var workspace = ClassicWorkspace.Create(TemplateScript, ("ENGLISH.TXT", "[Strings]\r\nFirst\r\n"));

		CompileResult result = workspace.Compile();

		DiagnosticAssert.NoDiagnostics(result.Diagnostics);
		Assert.IsTrue(result.Success);
		Assert.AreSequenceEqual(["ENGLISH.dat", "Script.dat"], workspace.OutputNames());
	}

	[TestMethod]
	[TestCategory("IO")]
	public void Compile_Tr4_WritesNoNgHeaderAfterTheClassicPayload()
	{
		using var workspace = ClassicWorkspace.Create(TemplateScript, ("ENGLISH.TXT", "[Strings]\r\nFirst\r\n"));

		workspace.Compile();

		byte[] scriptDat = workspace.ReadOutput("Script.dat");

		// The classic payload ends with the null-terminated name of the language file.
		Assert.AreSequenceEqual("ENGLISH.DAT\0"u8.ToArray(), scriptDat[^12..]);
	}

	[TestMethod]
	[TestCategory("IO")]
	public void Analyze_Tr4_ReachesTheCompositionWithoutAConstantsFile()
	{
		using var workspace = ClassicWorkspace.Create(TemplateScript, ("ENGLISH.TXT", "[Strings]\r\nFirst\r\n"));

		AnalysisResult result = workspace.Analyze();

		Assert.IsTrue(result.Success);
		Assert.IsTrue(result.ReachedComposition);
	}
}
