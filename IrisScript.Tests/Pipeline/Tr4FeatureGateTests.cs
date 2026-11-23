using IrisScript.Tests.Support;

namespace IrisScript.Tests.Pipeline;

/// <summary>Covers the features that a TR4 compile rejects, because <c>script.exe</c> has none of them.</summary>
[TestClass]
public sealed class Tr4FeatureGateTests
{
	private const string English = "[Strings]\r\nFirst\r\n";

	private static string Script(string options = "", string level = "") =>
		"[Language]\r\nFile= 0, ENGLISH.TXT\r\n\r\n[Options]\r\n" + options + "\r\n[Level]\r\nName= First\r\nLoadCamera= 1,2,3,4,5,6,7\r\n" + level + "Level= DATA\\ONE, 110\r\n";

	private static CompilerDiagnostic CompileSingleError(string script, string language = English)
	{
		using var workspace = ClassicWorkspace.Create(script, ("ENGLISH.TXT", language));

		CompileResult result = workspace.Compile();

		CompilerDiagnostic[] errors = [.. result.Diagnostics.Where(diagnostic => diagnostic.IsError)];

		Assert.IsFalse(result.Success);
		Assert.HasCount(1, errors, DiagnosticAssert.Describe(result.Diagnostics));

		return errors[0];
	}

	[TestMethod]
	[TestCategory("IO")]
	public void Compile_Tr4NgCommandInALevel_ReportsItAsUnavailable()
	{
		CompilerDiagnostic error = CompileSingleError(Script(level: "Animation= 1,2,3,4,5,6,7\r\n"));

		Assert.AreEqual(DiagnosticIds.ScriptFeatureNotInDialect, error.Code);
		Assert.AreEqual(9, error.LineNumber);
		Assert.AreEqual("The command Animation= is not available in TR4; it is a TRNG command", error.Message);
	}

	[TestMethod]
	[TestCategory("IO")]
	public void Compile_Tr4NgCommandInTheOptions_ReportsItAsUnavailable()
	{
		CompilerDiagnostic error = CompileSingleError(Script(options: "Settings= 1\r\n"));

		Assert.AreEqual(DiagnosticIds.ScriptFeatureNotInDialect, error.Code);
		Assert.AreEqual(5, error.LineNumber);
		Assert.AreEqual("The command Settings= is not available in TR4; it is a TRNG command", error.Message);
	}

	[TestMethod]
	[TestCategory("IO")]
	public void Compile_Tr4PluginLine_ReportsItAsUnavailable()
	{
		CompilerDiagnostic error = CompileSingleError(Script(options: "Plugin= 1, Demo\r\n"));

		Assert.AreEqual(DiagnosticIds.ScriptFeatureNotInDialect, error.Code);
		Assert.AreEqual(5, error.LineNumber);
		Assert.AreEqual("The command Plugin= is not available in TR4, which takes the classic commands alone; remove it", error.Message);
	}

	[TestMethod]
	[TestCategory("IO")]
	public void Compile_Tr4ImportFileLine_ReportsItAsUnavailable()
	{
		CompilerDiagnostic error = CompileSingleError(Script(options: "ImportFile= 1, data.bin, 0\r\n"));

		Assert.AreEqual(DiagnosticIds.ScriptFeatureNotInDialect, error.Code);
		Assert.AreEqual(5, error.LineNumber);
		Assert.AreEqual("The command ImportFile= is not available in TR4, which takes the classic commands alone; remove it", error.Message);
	}

	[TestMethod]
	[TestCategory("IO")]
	[DataRow("#DEFINE MY_VALUE 5", "#DEFINE")]
	[DataRow("#FIRST_ID 100", "#FIRST_ID")]
	[DataRow("#INCLUDE \"Other.txt\"", "#INCLUDE")]
	public void Compile_Tr4Directive_ReportsItAsUnavailable(string line, string directive)
	{
		CompilerDiagnostic error = CompileSingleError(line + "\r\n" + Script());

		Assert.AreEqual(DiagnosticIds.ScriptFeatureNotInDialect, error.Code);
		Assert.AreEqual(1, error.LineNumber);
		Assert.AreEqual($"The directive {directive} is not available in TR4, which takes the classic commands alone; remove it", error.Message);
	}

	[TestMethod]
	[TestCategory("IO")]
	public void Compile_Tr4ExtraNgSection_ReportsItAsUnavailable()
	{
		CompilerDiagnostic error = CompileSingleError(Script(), English + "[ExtraNG]\r\n1: Extra\r\n");

		Assert.AreEqual(DiagnosticIds.LanguageFeatureNotInDialect, error.Code);
		Assert.AreEqual(3, error.LineNumber);
		Assert.AreEqual("The section [ExtraNG] is not available in TR4, which takes the classic commands alone; remove it", error.Message);
	}

	[TestMethod]
	[TestCategory("IO")]
	public void Compile_Tr4MnemonicConstantInAClassicArgument_FailsAsAnUnknownName()
	{
		CompilerDiagnostic error = CompileSingleError(Script(level: "Fog= SOME_CONSTANT, 2, 3\r\n"));

		Assert.AreEqual(DiagnosticIds.ArgumentInvalid, error.Code);
		Assert.AreEqual(9, error.LineNumber);
		Assert.AreEqual("Argument 1 of Fog= is invalid: SOME_CONSTANT is neither a number nor a known name", error.Message);
	}
}
