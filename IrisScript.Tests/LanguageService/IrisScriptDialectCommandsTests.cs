using IrisScript.LanguageService;
using IrisScript.Tests.Support;
using static IrisScript.Tests.LanguageService.LanguageServiceFixtures;

namespace IrisScript.Tests.LanguageService;

/// <summary>Holds the commands that the language service offers and marks to the compiler's table of the dialect.</summary>
[TestClass]
[TestCategory("Fast")]
public sealed class IrisScriptDialectCommandsTests
{
	private static readonly IrisScriptEnvironment s_environment = CreateEnvironment();

	private static IrisScriptEnvironment ClassicEnvironment(IrisScriptDialect dialect)
	{
		string root = Path.Combine(TestWorkspace.TempRoot, "classic-env-" + Guid.NewGuid().ToString("N"));

		return IrisScriptEnvironment.Load(IrisScriptCompilerOptions.CreateDefaults(dialect, root, Path.Combine(root, "script")));
	}

	private static IReadOnlyList<ReferenceCommand> CommandsOf(IrisScriptDialect dialect) =>
		new IrisScriptLanguageService(dialect).GetCommands(ClassicEnvironment(dialect).Reference);

	private static IReadOnlyList<string> Tokens(IrisScriptDialect dialect, string text)
	{
		var service = new IrisScriptLanguageService(dialect);
		var document = IrisScriptDocument.Parse(text);

		return Describe(document, service.GetSemanticTokens(document, ClassicEnvironment(dialect)));
	}

	[TestMethod]
	public void GetCommands_Tr4HasWeather_AndTrngHasNot()
	{
		Assert.IsTrue(CommandsOf(IrisScriptDialect.Tr4).Any(command => command.Name == "Weather"));
		Assert.IsFalse(CommandsOf(IrisScriptDialect.Trng).Any(command => command.Name == "Weather"));
	}

	[TestMethod]
	public void GetCommands_Tr5HasItsDeltaAndNotLoadCamera()
	{
		string[] names = [.. CommandsOf(IrisScriptDialect.Tr5).Select(command => command.Name)];

		Assert.IsTrue(names.Contains("Office") && names.Contains("GiveItem") && names.Contains("TakeItem"));
		Assert.IsFalse(names.Contains("LoadCamera"));
	}

	[TestMethod]
	public void GetCommands_NgCommandsAndDirectives_NeedTheirFeatures()
	{
		IReadOnlyList<ReferenceCommand> tr5 = CommandsOf(IrisScriptDialect.Tr5);

		Assert.IsTrue(tr5.All(command => command.Kind == ReferenceCommandKind.Classic));
	}

	[TestMethod]
	public void Tr4Document_MarksWeatherAsAClassicCommand_AndItsSwitchWordAsAConstant()
	{
		Assert.AreSequenceEqual(
			["Section 0:0 '[Level]'", "ClassicCommand 1:0 'Weather'", "Constant 1:9 'ENABLED'"],
			Tokens(IrisScriptDialect.Tr4, "[Level]\r\nWeather= ENABLED\r\n")
		);
	}

	[TestMethod]
	public void TrngDocument_MarksWeatherAsUnknown()
	{
		var service = new IrisScriptLanguageService(IrisScriptDialect.Trng);
		var document = IrisScriptDocument.Parse("[Level]\r\nWeather= ENABLED\r\n");

		Assert.AreSequenceEqual(
			["Section 0:0 '[Level]'", "UnknownCommand 1:0 'Weather'", "Constant 1:9 'ENABLED'"],
			Describe(document, service.GetSemanticTokens(document, s_environment))
		);
	}

	[TestMethod]
	public void Tr5Document_MarksItsOwnCommandsAsClassic_AndTheOthersByTheTable()
	{
		Assert.AreSequenceEqual(
			[
				"Section 0:0 '[Level]'",
				"ClassicCommand 1:0 'Office'",
				"Constant 1:8 'ENABLED'",
				"ClassicCommand 2:0 'GiveItem'",
				"Number 2:10 '5'",
				"UnknownCommand 3:0 'LoadCamera'",
				"Number 3:12 '1'",
			],
			Tokens(IrisScriptDialect.Tr5, "[Level]\r\nOffice= ENABLED\r\nGiveItem= 5\r\nLoadCamera= 1\r\n")
		);
	}

	[TestMethod]
	public void Tr4Environment_ReportsNoOptionErrors_AndStillKnowsTheNgCommandsByName()
	{
		IrisScriptEnvironment environment = ClassicEnvironment(IrisScriptDialect.Tr4);

		Assert.IsEmpty(environment.Diagnostics.Where(diagnostic => diagnostic.IsError).ToArray(), DiagnosticAssert.Describe(environment.Diagnostics));

		var service = new IrisScriptLanguageService(IrisScriptDialect.Tr4);
		var document = IrisScriptDocument.Parse("[Level]\r\nCustomize= 1\r\n");

		Assert.AreEqual("NgCommand+NotInDialect 1:0 'Customize'", Describe(document, service.GetSemanticTokens(document, environment))[1]);
	}

	[TestMethod]
	public void Environment_OfAnotherDialect_IsNotCurrentForTheOptionsOfThisOne()
	{
		IrisScriptEnvironment environment = ClassicEnvironment(IrisScriptDialect.Tr4);
		var tr5 = IrisScriptCompilerOptions.CreateDefaults(IrisScriptDialect.Tr5, @"C:\Project\Engine", @"C:\Project\Script");

		Assert.IsFalse(environment.IsCurrent(tr5));
	}
}
