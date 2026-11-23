using IrisScript.Kernel.Infrastructure;
using IrisScript.Kernel.Syntax;
using IrisScript.Tests.Support;

namespace IrisScript.Tests.Kernel.Syntax;

[TestClass]
[TestCategory("Fast")]
public sealed class IncludeRulesTests
{
	[TestMethod]
	[DataRow(1, false)]
	[DataRow(20, false)]
	[DataRow(21, true)]
	[DataRow(500, true)]
	public void IsTooDeep_StopsAfterTwentyIncludesBelowTheScript(int depth, bool expected) => Assert.AreEqual(expected, IncludeLimits.IsTooDeep(depth));

	[TestMethod]
	[DataRow("#INCLUDE \"a b.txt\"", "Quoted", "a b.txt", "")]
	[DataRow("#INCLUDE\"a.txt\"", "Quoted", "a.txt", "")]
	[DataRow("#INCLUDE \"a.txt\" tail", "Quoted", "a.txt", " tail")]
	[DataRow("#INCLUDE junk \"a.txt\"", "Quoted", "a.txt", "")]
	[DataRow("#INCLUDE \"a.txt", "Unclosed", "a.txt", "")]
	[DataRow("#INCLUDE \"\"", "Quoted", "", "")]
	[DataRow("#INCLUDE a.txt", "Bare", "a.txt", "")]
	[DataRow("#INCLUDE a.txt b.txt", "Bare", "a.txt", " b.txt")]
	[DataRow("#INCLUDE", "Bare", "", "")]
	[DataRow("#INCLUDE   ", "Bare", "", "")]
	public void Read_FindsTheNameAndWhatFollowsIt(string line, string form, string name, string trailing)
	{
		var read = IncludeName.Read(line, ScriptDirectives.WordOf(line).Length, line.Length);

		Assert.AreEqual(Enum.Parse<IncludeNameForm>(form), read.Form);
		Assert.AreEqual(name, line[read.Start..read.End]);
		Assert.AreEqual(trailing, line[read.TrailingStart..]);
		Assert.AreEqual(form != "Bare", read.QuoteStart >= 0);
	}

	// The compiler reads the name from the normalized line, and the language service from the line as written, so both ask the kernel for
	// the name as the compiler opens it.
	[TestMethod]
	[DataRow("#INCLUDE \"Levels  A.txt\"", "Levels A.txt")]
	[DataRow("#INCLUDE \"Levels\t\tA.txt\"", "Levels A.txt")]
	[DataRow("#INCLUDE \"a \t  b\"", "a b")]
	[DataRow("#INCLUDE \" A.txt\"", " A.txt")]
	[DataRow("#INCLUDE \"  A.txt \"", " A.txt ")]
	[DataRow("#INCLUDE A.txt", "A.txt")]
	public void TextIn_IsTheNameAsTheNormalizedLineHoldsIt(string line, string expected)
	{
		var raw = IncludeName.Read(line, ScriptDirectives.WordOf(line).Length, line.Length);

		string normalized = ScriptLineText.Normalize(line);
		var compiler = IncludeName.Read(normalized, ScriptDirectives.WordOf(normalized).Length, normalized.Length);

		Assert.AreEqual(expected, raw.TextIn(line));
		Assert.AreEqual(expected, compiler.TextIn(normalized));
	}

	[TestMethod]
	[DataRow("lib\\a.inc", "a.inc")]
	[DataRow("C:a.inc", "a.inc")]
	[DataRow("lib/a.inc", "lib/a.inc")]
	[DataRow("a.inc", "a.inc")]
	public void BareName_IsTheNameAfterTheLastBackslashOrColon(string name, string expected) => Assert.AreEqual(expected, IncludeLocator.BareName(name));

	[TestMethod]
	public void Locate_FindsTheFileBesideTheIncludingFile_ThenInTheScriptFolder()
	{
		string root = Path.Combine(TestWorkspace.TempRoot, "locate-" + Guid.NewGuid().ToString("N"));
		string scriptFolder = Path.Combine(root, "script");
		string subFolder = Path.Combine(scriptFolder, "sub");

		var overlay = new VirtualFileSystem(
			new Dictionary<string, string>
			{
				[Path.Combine(subFolder, "near.inc")] = string.Empty,
				[Path.Combine(scriptFolder, "far.inc")] = string.Empty,
			}
		);

		var paths = new PathResolver();

		IncludeLocator.IncludeCandidates near = IncludeLocator.Locate("near.inc", subFolder, scriptFolder, paths, overlay);

		Assert.IsTrue(near.BesideExists);
		Assert.AreEqual(Path.Combine(subFolder, "near.inc"), near.Beside);
		Assert.IsFalse(near.InScriptFolderExists);

		IncludeLocator.IncludeCandidates far = IncludeLocator.Locate("far.inc", subFolder, scriptFolder, paths, overlay);

		Assert.IsFalse(far.BesideExists);
		Assert.IsTrue(far.InScriptFolderExists);
		Assert.AreEqual(Path.Combine(scriptFolder, "far.inc"), far.InScriptFolder);

		// A folder in the name stays part of it beside the file, and the script folder looks for the name after the last backslash.
		IncludeLocator.IncludeCandidates folder = IncludeLocator.Locate("sub\\near.inc", scriptFolder, scriptFolder, paths, overlay);

		Assert.IsTrue(folder.BesideExists);
		Assert.IsFalse(folder.InScriptFolderExists);

		IncludeLocator.IncludeCandidates noScriptFolder = IncludeLocator.Locate("far.inc", subFolder, string.Empty, paths, overlay);

		Assert.IsNull(noScriptFolder.InScriptFolder);
		Assert.IsFalse(noScriptFolder.InScriptFolderExists);
	}
}
