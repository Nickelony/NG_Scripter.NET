using IrisScript.Kernel.Syntax;
using IrisScript.Model;
using IrisScript.Ng;
using IrisScript.Tests.Support;

namespace IrisScript.Tests.Ng;

/// <summary>Holds the sections in which the NG layer takes a command to the rules of the NG parser.</summary>
[TestClass]
[TestCategory("Fast")]
public sealed class NgCommandSectionTests
{
	private static readonly string[] s_sectionFaults =
	[
		DiagnosticIds.TriggerGroupNotCommand,
		DiagnosticIds.CommandOnlyInOptions,
		DiagnosticIds.CommandOnlyInTitle,
		DiagnosticIds.CommandOnlyInLevelOrTitle,
	];

	[TestMethod]
	[DataRow("Customize=", "[Level]", true)]
	[DataRow("customize=", "[Title]", true)]
	[DataRow("Customize=", "[Options]", false)]
	[DataRow("Settings=", "[Options]", true)]
	[DataRow("Settings=", "[Level]", false)]
	[DataRow("Settings=", "[Title]", false)]
	[DataRow("DefaultWindowsFont=", "[Title]", true)]
	[DataRow("DefaultWindowsFont=", "[Level]", false)]
	[DataRow("Customize=", "[Language]", false)]
	[DataRow("Customize=", "[PCExtensions]", false)]
	[DataRow("Customize=", "[PSXExtensions]", false)]
	[DataRow("Zebra=", "[Level]", false)]
	[DataRow("TriggerGroupWord=", "[Level]", false)]
	public void Takes_FollowsTheSectionsTheNgParserAdmits(string command, string header, bool expected) =>
		Assert.AreEqual(expected, UnitRun.CommandCatalog.Takes(command, ScriptSectionHeaders.Find(header)));

	[TestMethod]
	public void EveryShippedDefinition_IsTakenInASection_ExactlyWhereTheNgParserAdmitsIt()
	{
		LanguageData language = UnitRun.Language(["Test Level"]);
		var disagreements = new List<string>();

		foreach ((string header, bool isOptions, bool isTitle) in new[] { ("[Options]", true, false), ("[Title]", false, true), ("[Level]", false, false) })
		{
			var unit = new UnitRun();
			var parser = new NgParser(unit.Run, UnitRun.CommandCatalog, unit.Evaluator, unit.ObjectsH, unit.Plugins, language);
			ScriptSectionType section = ScriptSectionHeaders.Find(header);

			foreach (string name in UnitRun.CommandCatalog.Definitions.Keys)
			{
				int before = unit.Diagnostics.Count;
				var line = new ScriptCommandLine(name, SourceText: name, name, Arguments: [], Location: unit.At(1));

				parser.Parse(line, isOptions, isTitle);

				bool parserAdmits = !unit.Diagnostics.Skip(before).Any(diagnostic => s_sectionFaults.Contains(diagnostic.Code));

				if (parserAdmits != UnitRun.CommandCatalog.Takes(name, section))
					disagreements.Add($"{name} in {header}: the parser admits {parserAdmits}");
			}
		}

		Assert.AreEqual(0, disagreements.Count, string.Join("; ", disagreements));
	}
}
