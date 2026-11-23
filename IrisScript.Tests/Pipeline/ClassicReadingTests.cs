using IrisScript.Tests.Support;

namespace IrisScript.Tests.Pipeline;

/// <summary>
/// Pins that TR4 and TR5 read every line as TRNG does: the lines that script.exe reads another way, and the values that fail.
/// </summary>
[TestClass]
public sealed class ClassicReadingTests
{
	private const string Tr4 = nameof(IrisScriptDialect.Tr4);
	private const string Tr5 = nameof(IrisScriptDialect.Tr5);

	private const string Extensions = "\r\n[PSXExtensions]\r\nLevel= .PSX\r\nCut= .CUT\r\nFMV= .FMV\r\n\r\n[PCExtensions]\r\nLevel= .TR4\r\nCut= .TR4\r\nFMV= .BIK\r\n";

	// The level section starts at line 7 when the options hold one line, so its Name= is line 8, and TR4 has a LoadCamera= at line 9.
	private static string Script(IrisScriptDialect dialect, string options = "", string level = "", string levelLine = "Level= DATA\\ONE, 110\r\n") =>
		"[Language]\r\nFile= 0, ENGLISH.TXT\r\n\r\n[Options]\r\n"
		+ options
		+ "\r\n[Level]\r\nName= First\r\n"
		+ (dialect == IrisScriptDialect.Tr4 ? "LoadCamera= 1,2,3,4,5,6,7\r\n" : string.Empty)
		+ level
		+ levelLine
		+ Extensions;

	// A TR5 script has no LoadCamera= line, so its lines stand one earlier.
	private static int LineOf(IrisScriptDialect dialect, int tr4Line) => dialect == IrisScriptDialect.Tr4 ? tr4Line : tr4Line - 1;

	private static (CompileResult Result, byte[] ScriptDat) Compile(IrisScriptDialect dialect, string script)
	{
		using var workspace = ClassicWorkspace.CreateFor(dialect, script, ("ENGLISH.TXT", ClassicWorkspace.EnglishFor(dialect, "First", "Second")));

		CompileResult result = workspace.Compile();
		byte[] scriptDat = result.Success ? workspace.ReadOutput("Script.dat") : [];

		return (result, scriptDat);
	}

	private static CompilerDiagnostic Single(CompileResult result, DiagnosticSeverity severity, string code)
	{
		CompilerDiagnostic[] found = [.. result.Diagnostics.Where(diagnostic => diagnostic.Severity == severity && diagnostic.Code == code)];

		Assert.HasCount(1, found, DiagnosticAssert.Describe(result.Diagnostics));

		return found[0];
	}

	// The header of Script.dat holds the flags of [Options] in its first four bytes and InputTimeOut= in the next four.
	private static int ReadInt(byte[] scriptDat, int offset) => BitConverter.ToInt32(scriptDat, offset);

	// The level header is 0x81, the name index, the flags word, the section index and the CD slot, and the flags follow the name index.
	private static bool HasLevelFlag(byte[] scriptDat, int flag)
	{
		int header = scriptDat.AsSpan().LastIndexOf(new byte[] { 0x81, 0x00 });

		Assert.IsGreaterThanOrEqualTo(0, header, "The level header is missing.");

		return (BitConverter.ToUInt16(scriptDat, header + 2) & flag) != 0;
	}

	[TestMethod]
	[TestCategory("IO")]
	[DataRow(Tr4)]
	[DataRow(Tr5)]
	public void Compile_SwitchWithAnExtraArgument_Fails(string name)
	{
		IrisScriptDialect dialect = Enum.Parse<IrisScriptDialect>(name);
		(CompileResult result, _) = Compile(dialect, Script(dialect, level: "Horizon= ENABLED, 5\r\n"));

		CompilerDiagnostic error = Single(result, DiagnosticSeverity.Error, DiagnosticIds.ArgumentCountWrong);

		Assert.IsFalse(result.Success);
		Assert.AreEqual(LineOf(dialect, 9), error.LineNumber);
		Assert.AreEqual("Wrong number of arguments for 'Horizon=': expected 1, got 2", error.Message);
	}

	[TestMethod]
	[TestCategory("IO")]
	[DataRow(Tr4)]
	[DataRow(Tr5)]
	public void Compile_SwitchWithAnotherWord_Fails(string name)
	{
		IrisScriptDialect dialect = Enum.Parse<IrisScriptDialect>(name);
		(CompileResult result, _) = Compile(dialect, Script(dialect, level: "Horizon= YES\r\n"));

		CompilerDiagnostic error = Single(result, DiagnosticSeverity.Error, DiagnosticIds.SwitchValueInvalid);

		Assert.IsFalse(result.Success);
		Assert.AreEqual(LineOf(dialect, 9), error.LineNumber);
		Assert.AreEqual("Argument 1 of Horizon= is invalid: YES is neither ENABLED nor DISABLED", error.Message);
	}

	[TestMethod]
	[TestCategory("IO")]
	[DataRow(Tr4)]
	[DataRow(Tr5)]
	public void Compile_DisabledFlagBesideAnEnabledOne_Fails(string name)
	{
		IrisScriptDialect dialect = Enum.Parse<IrisScriptDialect>(name);
		(CompileResult result, _) = Compile(dialect, Script(dialect, level: "Horizon= ENABLED\r\nLightning= ENABLED\r\nHorizon= DISABLED\r\n"));

		CompilerDiagnostic error = Single(result, DiagnosticSeverity.Error, DiagnosticIds.SettingValueDiffers);

		Assert.IsFalse(result.Success);
		Assert.AreEqual(LineOf(dialect, 11), error.LineNumber);
	}

	[TestMethod]
	[TestCategory("IO")]
	[DataRow(Tr4)]
	[DataRow(Tr5)]
	public void Compile_RepeatedTaggedSettingWithAnotherValue_Fails(string name)
	{
		IrisScriptDialect dialect = Enum.Parse<IrisScriptDialect>(name);
		(CompileResult result, _) = Compile(dialect, Script(dialect, level: "Fog= 1,2,3\r\nFog= 4,5,6\r\n"));

		CompilerDiagnostic error = Single(result, DiagnosticSeverity.Error, DiagnosticIds.SettingValueDiffers);

		Assert.IsFalse(result.Success);
		Assert.AreEqual(LineOf(dialect, 10), error.LineNumber);
	}

	[TestMethod]
	[TestCategory("IO")]
	[DataRow(Tr4)]
	[DataRow(Tr5)]
	public void Compile_RepeatedOptionWithAnotherValue_Fails(string name)
	{
		IrisScriptDialect dialect = Enum.Parse<IrisScriptDialect>(name);
		(CompileResult result, _) = Compile(dialect, Script(dialect, options: "InputTimeOut= 100\r\nInputTimeOut= 200\r\nLoadSave= ENABLED\r\nLoadSave= DISABLED\r\n"));

		CompilerDiagnostic error = Single(result, DiagnosticSeverity.Error, DiagnosticIds.SettingValueDiffers);

		Assert.IsFalse(result.Success);
		Assert.AreEqual(6, error.LineNumber);
	}

	[TestMethod]
	[TestCategory("IO")]
	[DataRow(Tr4)]
	[DataRow(Tr5)]
	public void Compile_OptionWithAnExtraArgument_Fails(string name)
	{
		IrisScriptDialect dialect = Enum.Parse<IrisScriptDialect>(name);
		(CompileResult result, _) = Compile(dialect, Script(dialect, options: "InputTimeOut= 100, 5\r\nPlayAnyLevel= ENABLED, 5\r\n"));

		// The first line that fails ends the reading of the options.
		CompilerDiagnostic error = Single(result, DiagnosticSeverity.Error, DiagnosticIds.ArgumentCountWrong);

		Assert.IsFalse(result.Success);
		Assert.AreEqual(5, error.LineNumber);
		Assert.AreEqual("Wrong number of arguments for 'InputTimeOut=': expected 1, got 2", error.Message);
	}

	[TestMethod]
	[TestCategory("IO")]
	[DataRow(Tr4)]
	[DataRow(Tr5)]
	public void Compile_ExtensionWithAnExtraArgument_Fails(string name)
	{
		IrisScriptDialect dialect = Enum.Parse<IrisScriptDialect>(name);
		string script = "[PCExtensions]\r\nLevel= .TR4, X\r\nCut= .TR4\r\nFMV= .BIK\r\n\r\n" + Script(dialect);

		(CompileResult result, _) = Compile(dialect, script);

		CompilerDiagnostic error = Single(result, DiagnosticSeverity.Error, DiagnosticIds.ArgumentCountWrong);

		Assert.IsFalse(result.Success);
		Assert.AreEqual(2, error.LineNumber);
	}

	[TestMethod]
	[TestCategory("IO")]
	[DataRow(Tr4)]
	[DataRow(Tr5)]
	public void Compile_RepeatedExtensionWithAnotherValue_Fails(string name)
	{
		IrisScriptDialect dialect = Enum.Parse<IrisScriptDialect>(name);
		string script = "[PCExtensions]\r\nLevel= .TR4\r\nLevel= .TR5\r\nCut= .TR4\r\nFMV= .BIK\r\n\r\n" + Script(dialect);

		(CompileResult result, _) = Compile(dialect, script);

		CompilerDiagnostic error = Single(result, DiagnosticSeverity.Error, DiagnosticIds.SettingValueDiffers);

		Assert.IsFalse(result.Success);
		Assert.AreEqual(3, error.LineNumber);
	}

	[TestMethod]
	[TestCategory("IO")]
	[DataRow(Tr4)]
	[DataRow(Tr5)]
	public void Compile_FlagBelowLevel_TakesEffect(string name)
	{
		IrisScriptDialect dialect = Enum.Parse<IrisScriptDialect>(name);
		(CompileResult result, byte[] scriptDat) = Compile(dialect, Script(dialect, levelLine: "Level= DATA\\ONE, 110\r\nHorizon= ENABLED\r\n"));

		DiagnosticAssert.NoDiagnostics(result.Diagnostics);
		Assert.IsTrue(result.Success);

		// Horizon is the 0x0004 bit of the level flags.
		Assert.IsTrue(HasLevelFlag(scriptDat, 0x0004));
	}

	[TestMethod]
	[TestCategory("IO")]
	[DataRow(Tr4)]
	[DataRow(Tr5)]
	public void Compile_FlagAboveTheLastFmv_TakesEffect(string name)
	{
		IrisScriptDialect dialect = Enum.Parse<IrisScriptDialect>(name);
		(CompileResult result, byte[] scriptDat) = Compile(dialect, Script(dialect, level: "Horizon= ENABLED\r\nFMV= 1, 0\r\nLightning= ENABLED\r\n"));

		DiagnosticAssert.NoDiagnostics(result.Diagnostics);
		Assert.IsTrue(HasLevelFlag(scriptDat, 0x0004));
		Assert.IsTrue(HasLevelFlag(scriptDat, 0x0040));
	}

	[TestMethod]
	[TestCategory("IO")]
	[DataRow(Tr4)]
	[DataRow(Tr5)]
	public void Compile_FmvBelowLevel_SortsWithTheOtherTags(string name)
	{
		IrisScriptDialect dialect = Enum.Parse<IrisScriptDialect>(name);
		(CompileResult below, byte[] belowDat) = Compile(dialect, Script(dialect, levelLine: "Level= DATA\\ONE, 110\r\nFMV= 2, 1\r\n"));
		(CompileResult above, byte[] aboveDat) = Compile(dialect, Script(dialect, level: "FMV= 2, 1\r\n"));

		DiagnosticAssert.NoDiagnostics(below.Diagnostics);
		Assert.IsTrue(above.Success);
		Assert.AreSequenceEqual(aboveDat, belowDat);
	}

	[TestMethod]
	[TestCategory("IO")]
	[DataRow(Tr4)]
	[DataRow(Tr5)]
	public void Compile_ValueOutsideAQuantityField_Fails(string name)
	{
		IrisScriptDialect dialect = Enum.Parse<IrisScriptDialect>(name);
		(CompileResult security, _) = Compile(dialect, Script(dialect, options: "Security= 300\r\n"));
		(CompileResult layer, _) = Compile(dialect, Script(dialect, level: "Layer1= 256,0,0,0\r\n"));

		CompilerDiagnostic securityError = Single(security, DiagnosticSeverity.Error, DiagnosticIds.ValueOutOfByteRange);
		CompilerDiagnostic colorError = Single(layer, DiagnosticSeverity.Error, DiagnosticIds.ArgumentOutOfRange);

		Assert.IsFalse(security.Success);
		Assert.IsFalse(layer.Success);
		Assert.AreEqual("The value of 'Security=' must be between 0 and 255: 300", securityError.Message);
		Assert.AreEqual(LineOf(dialect, 9), colorError.LineNumber);
	}

	[TestMethod]
	[TestCategory("IO")]
	[DataRow(Tr4, "FMV= 128, 0\r\n", DiagnosticIds.FmvIndexOutOfRange)]
	[DataRow(Tr4, "FMV= 1, 2\r\n", DiagnosticIds.FmvTriggerInvalid)]
	[DataRow(Tr4, "Cut= 32\r\n", DiagnosticIds.ArgumentOutOfRange)]
	[DataRow(Tr4, "ResetHUB= 256\r\n", DiagnosticIds.ArgumentOutOfRange)]
	[DataRow(Tr4, "Mirror= 256, 0\r\n", DiagnosticIds.ArgumentOutOfRange)]
	[DataRow(Tr4, "Fog= 256, 0, 0\r\n", DiagnosticIds.ArgumentOutOfRange)]
	[DataRow(Tr5, "FMV= 128, 0\r\n", DiagnosticIds.FmvIndexOutOfRange)]
	[DataRow(Tr5, "ResetHUB= 256\r\n", DiagnosticIds.ArgumentOutOfRange)]
	public void Compile_ValueOutOfRange_Fails(string name, string line, string code)
	{
		IrisScriptDialect dialect = Enum.Parse<IrisScriptDialect>(name);
		(CompileResult result, _) = Compile(dialect, Script(dialect, level: line));

		CompilerDiagnostic error = Single(result, DiagnosticSeverity.Error, code);

		Assert.IsFalse(result.Success);
		Assert.AreEqual(LineOf(dialect, 9), error.LineNumber);
	}

	[TestMethod]
	[TestCategory("IO")]
	[DataRow(Tr4)]
	[DataRow(Tr5)]
	public void Compile_CdTrackBeyondTheByte_Fails(string name)
	{
		IrisScriptDialect dialect = Enum.Parse<IrisScriptDialect>(name);
		(CompileResult result, _) = Compile(dialect, Script(dialect, levelLine: "Level= DATA\\ONE, 300\r\n"));

		CompilerDiagnostic error = Single(result, DiagnosticSeverity.Error, DiagnosticIds.ArgumentOutOfRange);

		Assert.IsFalse(result.Success);
		Assert.AreEqual("Argument 2 of Level= is out of range: 300 lies outside 0 to 255, the values a CD track holds", error.Message);
	}

	[TestMethod]
	[TestCategory("IO")]
	[DataRow(Tr4, "1+2", 3)]
	[DataRow(Tr4, "$10", 16)]
	[DataRow(Tr4, "7-2", 5)]
	[DataRow(Tr5, "1+2", 3)]
	[DataRow(Tr5, "$10", 16)]
	public void Compile_Expression_IsReadAsTrngReadsIt(string name, string text, int expected)
	{
		IrisScriptDialect dialect = Enum.Parse<IrisScriptDialect>(name);
		(CompileResult result, byte[] scriptDat) = Compile(dialect, Script(dialect, level: $"Cut= {text}\r\n"));

		Assert.IsTrue(result.Success, DiagnosticAssert.Describe(result.Diagnostics));

		// The cut-scene number follows the tag 0x84, and only the 26 bytes of LoadCamera= of TR4 stand between it and the level header.
		int header = scriptDat.AsSpan().LastIndexOf(new byte[] { 0x81, 0x00 });
		int cut = header - (dialect == IrisScriptDialect.Tr4 ? 28 : 2);

		Assert.AreEqual(0x84, scriptDat[cut]);
		Assert.AreEqual(expected, scriptDat[cut + 1]);
	}

	[TestMethod]
	[TestCategory("IO")]
	[DataRow(Tr4, "5x")]
	[DataRow(Tr4, "1 2")]
	[DataRow(Tr4, "1.5")]
	[DataRow(Tr4, "2147483648")]
	[DataRow(Tr5, "5x")]
	[DataRow(Tr5, "1 2")]
	public void Compile_TextThatIsNoExpression_Fails(string name, string text)
	{
		IrisScriptDialect dialect = Enum.Parse<IrisScriptDialect>(name);
		(CompileResult result, _) = Compile(dialect, Script(dialect, level: $"Cut= {text}\r\n"));

		CompilerDiagnostic error = result.Diagnostics.Single(diagnostic => diagnostic.IsError);

		Assert.IsFalse(result.Success);
		Assert.AreEqual(LineOf(dialect, 9), error.LineNumber);
	}

	[TestMethod]
	[TestCategory("IO")]
	public void Compile_ScriptWith255LevelsAndNoTitle_FailsBecauseTheCountWraps()
	{
		string levels = string.Concat(Enumerable.Range(0, 255).Select(index => $"\r\n[Level]\r\nName= First\r\nLoadCamera= 1,2,3,4,5,6,7\r\nLevel= DATA\\L{index}, 110\r\n"));
		string script = "[Language]\r\nFile= 0, ENGLISH.TXT\r\n" + levels;

		(CompileResult result, _) = Compile(IrisScriptDialect.Tr4, script);

		CompilerDiagnostic error = Single(result, DiagnosticSeverity.Error, DiagnosticIds.SectionsTooMany);

		Assert.IsFalse(result.Success);
		Assert.AreEqual("Too many script sections (256); the format supports at most 255", error.Message);
	}

	[TestMethod]
	[TestCategory("IO")]
	public void Compile_ScriptWith254LevelsAndNoTitle_WritesTheLimit()
	{
		string levels = string.Concat(Enumerable.Range(0, 254).Select(index => $"\r\n[Level]\r\nName= First\r\nLoadCamera= 1,2,3,4,5,6,7\r\nLevel= DATA\\L{index}, 110\r\n"));
		string script = "[Language]\r\nFile= 0, ENGLISH.TXT\r\n" + levels;

		(CompileResult result, byte[] scriptDat) = Compile(IrisScriptDialect.Tr4, script);

		Assert.IsTrue(result.Success, DiagnosticAssert.Describe(result.Diagnostics));
		Assert.AreEqual(255, scriptDat[9]);
	}

	[TestMethod]
	[TestCategory("IO")]
	public void Compile_Tr4LevelWithoutLoadCamera_Fails()
	{
		string script = "[Language]\r\nFile= 0, ENGLISH.TXT\r\n\r\n[Level]\r\nName= First\r\nLevel= DATA\\ONE, 110\r\n";

		(CompileResult result, _) = Compile(IrisScriptDialect.Tr4, script);

		CompilerDiagnostic error = Single(result, DiagnosticSeverity.Error, DiagnosticIds.LoadCameraRequiredInSection);

		Assert.IsFalse(result.Success);
		Assert.AreEqual("LoadCamera= command is required in level section 'First'", error.Message);
	}

	[TestMethod]
	[TestCategory("IO")]
	public void Compile_Tr5LevelWithoutLoadCamera_Compiles()
	{
		(CompileResult result, _) = Compile(IrisScriptDialect.Tr5, Script(IrisScriptDialect.Tr5));

		Assert.IsTrue(result.Success, DiagnosticAssert.Describe(result.Diagnostics));
	}

	[TestMethod]
	[TestCategory("IO")]
	[DataRow(Tr4)]
	[DataRow(Tr5)]
	public void Compile_CommandWithASpaceBeforeItsEqualsSign_IsReadAsTheCommand(string name)
	{
		IrisScriptDialect dialect = Enum.Parse<IrisScriptDialect>(name);
		(CompileResult result, byte[] scriptDat) = Compile(dialect, Script(dialect, level: "Horizon = ENABLED\r\n"));

		DiagnosticAssert.NoDiagnostics(result.Diagnostics);
		Assert.IsTrue(HasLevelFlag(scriptDat, 0x0004));
	}

	[TestMethod]
	[TestCategory("IO")]
	[DataRow(Tr4)]
	[DataRow(Tr5)]
	public void Compile_LineWithoutAnEqualsSign_Fails(string name)
	{
		IrisScriptDialect dialect = Enum.Parse<IrisScriptDialect>(name);
		(CompileResult result, _) = Compile(dialect, Script(dialect, level: "Horizon ENABLED\r\n"));

		Assert.IsFalse(result.Success);
		Assert.AreEqual(LineOf(dialect, 9), result.Diagnostics.Single(diagnostic => diagnostic.IsError).LineNumber);
	}

	[TestMethod]
	[TestCategory("IO")]
	public void Compile_ScriptWithoutInputTimeOut_WritesTheDefaultOfTheDialect()
	{
		(CompileResult result, byte[] scriptDat) = Compile(IrisScriptDialect.Tr4, Script(IrisScriptDialect.Tr4));

		Assert.IsTrue(result.Success);
		Assert.AreEqual(1800, ReadInt(scriptDat, 4));
	}

	[TestMethod]
	[TestCategory("IO")]
	public void Compile_MisspelledCommand_SuggestsTheNearestCommandOfTheDialect()
	{
		(CompileResult result, _) = Compile(IrisScriptDialect.Tr4, Script(IrisScriptDialect.Tr4, level: "Horizn= ENABLED\r\n"));

		CompilerDiagnostic error = Single(result, DiagnosticSeverity.Error, DiagnosticIds.UnknownCommand);

		Assert.AreEqual(9, error.LineNumber);
		Assert.AreEqual("Unknown command for [Level] section: Horizn=; did you mean Horizon=?", error.Message);
	}

	[TestMethod]
	[TestCategory("IO")]
	public void Compile_NgCommandOfALevel_SaysThatTheNgLayerHasIt()
	{
		(CompileResult result, _) = Compile(IrisScriptDialect.Tr4, Script(IrisScriptDialect.Tr4, level: "Customize= 1\r\n"));

		CompilerDiagnostic error = Single(result, DiagnosticSeverity.Error, DiagnosticIds.ScriptFeatureNotInDialect);

		Assert.AreEqual("The command Customize= is not available in TR4; it is a TRNG command", error.Message);
	}

	[TestMethod]
	[TestCategory("IO")]
	public void Compile_CommandOfAnotherDialect_SaysWhichDialectHasIt()
	{
		(CompileResult result, _) = Compile(IrisScriptDialect.Tr4, Script(IrisScriptDialect.Tr4, level: "GiveItem= 5\r\n"));

		CompilerDiagnostic error = Single(result, DiagnosticSeverity.Error, DiagnosticIds.ScriptFeatureNotInDialect);

		Assert.AreEqual("The command GiveItem= is not available in TR4; it is a TR5 command", error.Message);
	}
}
