using IrisScript.Tests.Support;

namespace IrisScript.Tests.Pipeline;

/// <summary>Covers how TR4 and TR5 read a language file, which is as TRNG reads it.</summary>
[TestClass]
public sealed class ClassicLanguageReadingTests
{
	private const string Script =
		"[Language]\r\nFile= 0, ENGLISH.TXT\r\n\r\n[Level]\r\nName= First\r\nLoadCamera= 1,2,3,4,5,6,7\r\nLevel= DATA\\ONE, 110\r\n";

	private static CompileResult Compile(string english, out byte[] englishDat)
	{
		using var workspace = ClassicWorkspace.Create(Script, ("ENGLISH.TXT", english));

		CompileResult result = workspace.Compile();
		englishDat = result.Success ? workspace.ReadOutput("ENGLISH.dat") : [];

		return result;
	}

	// The language file starts with its three string counts, as words.
	private static int StringCount(byte[] dat) => BitConverter.ToUInt16(dat, 0);

	// Each string is its characters, XOR 0xA5, and a zero byte.
	private static bool HoldsString(byte[] dat, string text) => dat.AsSpan().IndexOf([.. text.Select(character => (byte)(character ^ 0xA5)), (byte)0]) >= 0;

	[TestMethod]
	[TestCategory("IO")]
	public void Compile_ALineOfSpaces_IsAnEmptyString_WithAWarning()
	{
		CompileResult result = Compile("[Strings]\r\nFirst\r\n   \r\nLast\r\n", out byte[] dat);

		CompilerDiagnostic warning = result.Diagnostics.Single(diagnostic => diagnostic.Code == DiagnosticIds.EmptyStringLine);

		Assert.IsTrue(result.Success, DiagnosticAssert.Describe(result.Diagnostics));
		Assert.AreEqual(3, StringCount(dat));
		Assert.AreEqual(DiagnosticIds.EmptyStringLine, warning.Code);
		Assert.AreEqual(3, warning.LineNumber);
	}

	[TestMethod]
	[TestCategory("IO")]
	public void Compile_AColonAfterASpace_KeepsTheLabelInTheString()
	{
		CompileResult result = Compile("[Strings]\r\nFirst\r\nLevel one: kept\r\n", out byte[] dat);

		Assert.IsTrue(result.Success, DiagnosticAssert.Describe(result.Diagnostics));
		Assert.IsTrue(HoldsString(dat, "Level one: kept"));
	}

	[TestMethod]
	[TestCategory("IO")]
	public void Compile_AColonWithoutASpaceBefore_CutsTheTag()
	{
		CompileResult result = Compile("[Strings]\r\nFirst\r\nTag: kept\r\n", out byte[] dat);

		Assert.IsTrue(result.Success, DiagnosticAssert.Describe(result.Diagnostics));
		Assert.IsTrue(HoldsString(dat, "kept"));
		Assert.IsFalse(HoldsString(dat, "Tag: kept"));
	}

	[TestMethod]
	[TestCategory("IO")]
	public void Compile_ALeadingSpace_IsTrimmed()
	{
		CompileResult result = Compile("[Strings]\r\nFirst\r\n   padded\r\n", out byte[] dat);

		Assert.IsTrue(result.Success, DiagnosticAssert.Describe(result.Diagnostics));
		Assert.IsTrue(HoldsString(dat, "padded"));
		Assert.IsFalse(HoldsString(dat, " padded"));
	}

	[TestMethod]
	[TestCategory("IO")]
	public void Compile_TabsBeforeASemicolon_StayInTheString()
	{
		CompileResult result = Compile("[Strings]\r\nFirst\r\nBit\t\t\t; As In 16 Bit\r\n", out byte[] dat);

		Assert.IsTrue(result.Success, DiagnosticAssert.Describe(result.Diagnostics));
		Assert.IsTrue(HoldsString(dat, "Bit\t\t\t"));
	}

	[TestMethod]
	[TestCategory("IO")]
	public void Compile_ARepeatedHeader_Fails()
	{
		CompileResult result = Compile("[Strings]\r\nFirst\r\n[Strings]\r\nSecond\r\n", out _);

		CompilerDiagnostic error = result.Diagnostics.Single(diagnostic => diagnostic.IsError);

		Assert.IsFalse(result.Success);
		Assert.AreEqual(DiagnosticIds.SectionHeaderRepeated, error.Code);
		Assert.AreEqual(3, error.LineNumber);
	}

	[TestMethod]
	[TestCategory("IO")]
	public void Compile_ReferenceThatDiffersInCase_FindsTheFirstString()
	{
		string english = "[Strings]\r\nkey\r\nKEY\r\n";
		string script = "[Language]\r\nFile= 0, ENGLISH.TXT\r\n\r\n[Level]\r\nName= KEY\r\nLoadCamera= 1,2,3,4,5,6,7\r\nLevel= DATA\\ONE, 110\r\n";

		using var workspace = ClassicWorkspace.Create(script, ("ENGLISH.TXT", english));

		Assert.IsTrue(workspace.Compile().Success);

		byte[] scriptDat = workspace.ReadOutput("Script.dat");
		int header = scriptDat.AsSpan().LastIndexOf(new byte[] { 0x81 });

		Assert.AreEqual(0, scriptDat[header + 1]);
	}

	[TestMethod]
	[TestCategory("IO")]
	public void Compile_ExtraNgSection_IsNotAvailable()
	{
		CompileResult result = Compile("[Strings]\r\nFirst\r\n[ExtraNG]\r\n1: Hello\r\n", out _);

		CompilerDiagnostic error = result.Diagnostics.Single(diagnostic => diagnostic.IsError);

		Assert.IsFalse(result.Success);
		Assert.AreEqual(DiagnosticIds.LanguageFeatureNotInDialect, error.Code);
	}
}
