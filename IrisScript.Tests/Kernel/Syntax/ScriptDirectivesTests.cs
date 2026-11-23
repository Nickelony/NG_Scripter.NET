using IrisScript.Kernel.Syntax;

namespace IrisScript.Tests.Kernel.Syntax;

[TestClass]
[TestCategory("Fast")]
public sealed class ScriptDirectivesTests
{
	[TestMethod]
	public void Names_ListTheThreeDirectivesOfTheCompiler()
	{
		Assert.AreSequenceEqual(new[] { "#DEFINE", "#FIRST_ID", "#INCLUDE" }, ScriptDirectives.Names);

		foreach (ScriptDirective directive in Enum.GetValues<ScriptDirective>().Where(directive => directive != ScriptDirective.None))
			Assert.Contains(ScriptDirectives.NameOf(directive), ScriptDirectives.Names);

		Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => ScriptDirectives.NameOf(ScriptDirective.None));
	}

	[TestMethod]
	[DataRow("#DEFINE A 1", "Define")]
	[DataRow("#define A 1", "Define")]
	[DataRow("#DEFINE", "Define")]
	[DataRow("#Include \"a.txt\"", "Include")]
	[DataRow("#INCLUDE\"a.txt\"", "Include")]
	[DataRow("#INCLUDE\ta.txt", "Include")]
	[DataRow("#FIRST_ID 5", "FirstId")]
	[DataRow("#INCLUDEX \"a.txt\"", "None")]
	[DataRow("#DEFINES A 1", "None")]
	[DataRow("#UNKNOWN", "None")]
	[DataRow("Name= #INCLUDE", "None")]
	[DataRow("", "None")]
	public void Read_NamesTheDirectiveOfTheFirstWord(string line, string expected)
	{
		Assert.AreEqual(Enum.Parse<ScriptDirective>(expected), ScriptDirectives.Read(line));
		Assert.AreEqual(Enum.Parse<ScriptDirective>(expected) != ScriptDirective.None, ScriptDirectives.Is(line, Enum.Parse<ScriptDirective>(expected)));
	}

	[TestMethod]
	[DataRow("#INCLUDEX \"a.txt\"", "#INCLUDE")]
	[DataRow("#define_x", "#DEFINE")]
	[DataRow("#First_Idx", "#FIRST_ID")]
	[DataRow("#INCLUDE a", "#INCLUDE")]
	[DataRow("#OTHER", null)]
	[DataRow("Name=", null)]
	public void NameStartedBy_FindsTheDirectiveAWordOnlyStartsLike(string line, string? expected) =>
		Assert.AreEqual(expected, ScriptDirectives.NameStartedBy(line));
}
