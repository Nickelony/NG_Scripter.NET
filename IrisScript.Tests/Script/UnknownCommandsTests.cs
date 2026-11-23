using IrisScript.Kernel.Diagnostics;
using IrisScript.Kernel.Runtime;
using IrisScript.Kernel.Syntax;
using IrisScript.Script;
using IrisScript.Tests.Support;

namespace IrisScript.Tests.Script;

/// <summary>Holds the unknown-command error to the catalog of the dialect and the section that holds the line.</summary>
[TestClass]
[TestCategory("Fast")]
public sealed class UnknownCommandsTests
{
	// An NG command that the NG layer takes in [Level] and [Title], one it takes in [Options] alone, and one it takes in [Title] alone.
	private const string LevelNgCommand = "Customize=";
	private const string OptionsNgCommand = "Settings=";
	private const string TitleNgCommand = "DefaultWindowsFont=";

	private static readonly ScriptSectionType[] s_sectionsOfACommand =
	[
		ScriptSectionType.Options,
		ScriptSectionType.Title,
		ScriptSectionType.Level,
		ScriptSectionType.Language,
		ScriptSectionType.PcExtensions,
		ScriptSectionType.PsxExtensions,
	];

	private static CompilerDiagnostic ReportOf(DialectProfile profile, ScriptSectionType section, string command)
	{
		var run = new CompilationRun(conciseLogging: true) { Dialect = profile };

		bool hasNg = profile.Supports(DialectFeature.NgCommands);
		// The sections of the levels offer the NG commands to a typo, and the other sections offer their classic commands alone.
		bool takesNg = hasNg && section is ScriptSectionType.Options or ScriptSectionType.Title or ScriptSectionType.Level;
		string[] ngNames = takesNg ? [.. UnitRun.NgCommandNames] : [];

		UnknownCommands.Report(
			run.Gate,
			run.Diagnostics,
			section,
			command,
			new SourceLocation(3, File: "Script.txt"),
			candidates: [.. ClassicCommandCatalog.NamesOf(section, profile.Classic), .. ngNames],
			takesNgCommand: hasNg ? null : UnitRun.CommandCatalog.Takes
		);

		return run.Diagnostics.Recorded.Single();
	}

	[TestMethod]
	[DataRow(IrisScriptDialect.Trng)]
	[DataRow(IrisScriptDialect.Tr4)]
	[DataRow(IrisScriptDialect.Tr5)]
	public void OptionsTypo_NamesTheCommandThatTheCatalogHasInTheSection(IrisScriptDialect dialect)
	{
		CompilerDiagnostic error = ReportOf(DialectProfile.For(dialect), ScriptSectionType.Options, "PlayAnyLevl=");

		Assert.AreEqual(DiagnosticIds.UnknownCommand, error.Code);
		Assert.AreEqual(ScriptCommandMessages.UnknownCommand("[Options]", "PlayAnyLevl=", "PlayAnyLevel="), error.Message);
	}

	[TestMethod]
	public void LevelTypo_InTr5_NamesTheCommandOfTheTr5Delta()
	{
		CompilerDiagnostic error = ReportOf(DialectProfile.Tr5, ScriptSectionType.Level, "LoseItem=");

		Assert.AreEqual(DiagnosticIds.UnknownCommand, error.Code);
		Assert.AreEqual(ScriptCommandMessages.UnknownCommand("[Level]", "LoseItem=", "TakeItem="), error.Message);
	}

	// The delta of TR5 names TakeItem= for LoseItem=, and the commands of [Options] hold no TakeItem=.
	[TestMethod]
	public void OptionsLoseItem_InTr5_DoesNotSuggestACommandOfLevel() =>
		Assert.AreEqual(
			ScriptCommandMessages.UnknownCommand("[Options]", "LoseItem=", null),
			ReportOf(DialectProfile.Tr5, ScriptSectionType.Options, "LoseItem=").Message
		);

	// No dialect has a command that is not its own in any of these sections, so a name that no table lists is a name the section does not know.
	[TestMethod]
	[DataRow(IrisScriptDialect.Trng)]
	[DataRow(IrisScriptDialect.Tr4)]
	[DataRow(IrisScriptDialect.Tr5)]
	public void UnknownNameInAnySection_IsAnUnknownCommandOfThatSection(IrisScriptDialect dialect)
	{
		foreach (ScriptSectionType section in s_sectionsOfACommand)
		{
			CompilerDiagnostic error = ReportOf(DialectProfile.For(dialect), section, "Zebra=");

			Assert.AreEqual(DiagnosticIds.UnknownCommand, error.Code, $"{dialect} {section}");
			Assert.AreEqual(ScriptCommandMessages.UnknownCommand(ScriptSectionHeaders.Of(section), "Zebra=", null), error.Message, $"{dialect} {section}");
		}
	}

	// Plugin= is a command of [Options] alone, and no dialect has it in [Language] or an extension section.
	[TestMethod]
	[DataRow(IrisScriptDialect.Trng)]
	[DataRow(IrisScriptDialect.Tr4)]
	[DataRow(IrisScriptDialect.Tr5)]
	public void PluginInTheLanguageOrAnExtensionSection_IsAnUnknownCommandOfThatSection(IrisScriptDialect dialect)
	{
		foreach (ScriptSectionType section in new[] { ScriptSectionType.Language, ScriptSectionType.PcExtensions, ScriptSectionType.PsxExtensions })
		{
			CompilerDiagnostic error = ReportOf(DialectProfile.For(dialect), section, "Plugin=");

			Assert.AreEqual(DiagnosticIds.UnknownCommand, error.Code, $"{dialect} {section}");
			Assert.AreEqual(ScriptCommandMessages.UnknownCommand(ScriptSectionHeaders.Of(section), "Plugin=", null), error.Message, $"{dialect} {section}");
		}
	}

	[TestMethod]
	[DataRow("Language", "Fil=", "File=")]
	[DataRow("PCExtensions", "FMW=", "FMV=")]
	[DataRow("PSXExtensions", "Lvel=", "Level=")]
	public void TypoInTheLanguageOrAnExtensionSection_NamesTheCommandOfTheSection(string header, string typo, string expected)
	{
		ScriptSectionType section = ScriptSectionHeaders.Find($"[{header}]");

		foreach (IrisScriptDialect dialect in Enum.GetValues<IrisScriptDialect>())
		{
			CompilerDiagnostic error = ReportOf(DialectProfile.For(dialect), section, typo);

			Assert.AreEqual(DiagnosticIds.UnknownCommand, error.Code, dialect.ToString());
			Assert.AreEqual(ScriptCommandMessages.UnknownCommand(ScriptSectionHeaders.Of(section), typo, expected), error.Message, dialect.ToString());
		}
	}

	// A real cross-dialect case: the command stands in the catalog of another dialect, in the very section of the line.
	[TestMethod]
	[DataRow("[Level]")]
	[DataRow("[Title]")]
	public void LevelCommandOfTr5_InTr4_IsNamedAsTheirs(string header)
	{
		CompilerDiagnostic error = ReportOf(DialectProfile.Tr4, ScriptSectionHeaders.Find(header), "GiveItem=");

		Assert.AreEqual(DiagnosticIds.ScriptFeatureNotInDialect, error.Code);
		Assert.AreEqual(ScriptCommandMessages.NotInDialect("GiveItem=", "TR4", ["TR5"]), error.Message);
	}

	[TestMethod]
	public void LevelCommandOfTr4_InTr5_IsNamedAsTheirs()
	{
		CompilerDiagnostic error = ReportOf(DialectProfile.Tr5, ScriptSectionType.Level, "LoadCamera=");

		Assert.AreEqual(DiagnosticIds.ScriptFeatureNotInDialect, error.Code);
		Assert.AreEqual(ScriptCommandMessages.NotInDialect("LoadCamera=", "TR5", ["TR4", "TRNG"]), error.Message);
	}

	// A dialect that has the NG layer words a command that only a classic dialect has as before, and keeps the code of an unknown command.
	[TestMethod]
	public void LevelCommandOfAnotherDialect_InTrng_KeepsTheCodeOfAnUnknownCommand()
	{
		CompilerDiagnostic error = ReportOf(DialectProfile.Trng, ScriptSectionType.Level, "Weather=");

		Assert.AreEqual(DiagnosticIds.UnknownCommand, error.Code);
		Assert.AreEqual(ScriptCommandMessages.NotInDialect("Weather=", "TRNG", ["TR4", "TR5"]), error.Message);
	}

	[TestMethod]
	[DataRow(IrisScriptDialect.Trng)]
	[DataRow(IrisScriptDialect.Tr4)]
	[DataRow(IrisScriptDialect.Tr5)]
	public void LevelCommandOfAnotherSection_IsNoCommandOfAnotherDialectThere(IrisScriptDialect dialect)
	{
		CompilerDiagnostic error = ReportOf(DialectProfile.For(dialect), ScriptSectionType.Options, "Weather=");

		Assert.AreEqual(DiagnosticIds.UnknownCommand, error.Code);
		Assert.AreEqual(ScriptCommandMessages.UnknownCommand("[Options]", "Weather=", null), error.Message);
	}

	// An NG command of a classic dialect is named as one of TRNG in the sections where the NG layer takes it. The same name in another section is
	// a name that no dialect has there.
	[TestMethod]
	[DataRow(IrisScriptDialect.Tr4)]
	[DataRow(IrisScriptDialect.Tr5)]
	public void NgCommand_InAClassicDialect_IsNamedAsTrngsInTheSectionsThatTakeItAlone(IrisScriptDialect dialect)
	{
		var profile = DialectProfile.For(dialect);

		(string Command, ScriptSectionType Section, bool Takes)[] cases =
		[
			(LevelNgCommand, ScriptSectionType.Level, true),
			(LevelNgCommand, ScriptSectionType.Title, true),
			(LevelNgCommand, ScriptSectionType.Options, false),
			(OptionsNgCommand, ScriptSectionType.Options, true),
			(OptionsNgCommand, ScriptSectionType.Level, false),
			(OptionsNgCommand, ScriptSectionType.Title, false),
			(TitleNgCommand, ScriptSectionType.Title, true),
			(TitleNgCommand, ScriptSectionType.Level, false),
			(LevelNgCommand, ScriptSectionType.Language, false),
			(LevelNgCommand, ScriptSectionType.PcExtensions, false),
		];

		foreach ((string command, ScriptSectionType section, bool takes) in cases)
		{
			CompilerDiagnostic error = ReportOf(profile, section, command);
			string context = $"{dialect} {section} {command}";

			if (takes)
			{
				Assert.AreEqual(DiagnosticIds.ScriptFeatureNotInDialect, error.Code, context);
				Assert.AreEqual(ScriptCommandMessages.NotInDialect(command, profile.Name, ["TRNG"]), error.Message, context);
			}
			else
			{
				Assert.AreEqual(DiagnosticIds.UnknownCommand, error.Code, context);
				Assert.AreEqual(ScriptCommandMessages.UnknownCommand(ScriptSectionHeaders.Of(section), command, null), error.Message, context);
			}
		}
	}

	// Without the definitions of the NG layer the name of an NG command is a name like any other.
	[TestMethod]
	public void NgCommand_WhenTheDefinitionsAreMissing_IsAnUnknownCommand()
	{
		var run = new CompilationRun(conciseLogging: true) { Dialect = DialectProfile.Tr4 };

		UnknownCommands.Report(
			run.Gate,
			run.Diagnostics,
			ScriptSectionType.Level,
			LevelNgCommand,
			new SourceLocation(3, File: "Script.txt"),
			candidates: ClassicCommandCatalog.NamesOf(ScriptSectionType.Level, DialectProfile.Tr4.Classic),
			takesNgCommand: (_, _) => false
		);

		CompilerDiagnostic error = run.Diagnostics.Recorded.Single();

		Assert.AreEqual(DiagnosticIds.UnknownCommand, error.Code);
		Assert.AreEqual(ScriptCommandMessages.UnknownCommand("[Level]", LevelNgCommand, null), error.Message);
	}
}
