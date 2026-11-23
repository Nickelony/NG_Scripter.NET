using System.Text.RegularExpressions;
using IrisScript.Tests.Repository;

namespace IrisScript.Tests.LanguageService;

/// <summary>
/// Holds the public surface table of <c>docs/LANGUAGE-SERVICE.md</c> to the list of the architecture test.
/// </summary>
[TestClass]
[TestCategory("Repository")]
public sealed partial class LanguageServiceGuideTests
{
	private const string Namespace = "IrisScript.LanguageService.";

	[TestMethod]
	public void PublicSurfaceTable_NamesTheTypesOfTheArchitectureTest()
	{
		string guide = File.ReadAllText(RepositoryPaths.Below("docs", "LANGUAGE-SERVICE.md")).ReplaceLineEndings("\n");

		string[] differences =
		[
			.. ArchitectureTests.Differences(
				subject: "Public types",
				left: TableTypes(guide).Select(type => Namespace + type),
				leftName: "the guide",
				right: LanguageServiceArchitectureTests.s_publicTypes,
				rightName: "LanguageServiceArchitectureTests"
			),
		];

		Assert.IsEmpty(differences, string.Join("\n", differences));
	}

	// The sample holds the table under its heading, a row of another table, and a code span outside the table.
	[TestMethod]
	public void TableTypes_ReadsTheBacktickedNamesOfTheSurfaceTableAlone()
	{
		const string sample =
			"## Public surface\n\nText `Outside`.\n\n| Area | Public types |\n| --- | --- |\n| A | `One`, `Two` |\n\n## Rules\n\n| B | `Three` |\n";

		Assert.AreSequenceEqual(["One", "Two"], TableTypes(sample));
	}

	private static IEnumerable<string> TableTypes(string guide)
	{
		Match section = SurfaceSection().Match(guide);

		if (!section.Success)
			Assert.Fail("docs/LANGUAGE-SERVICE.md holds no '## Public surface' section.");

		return
		[
			.. section
				.Groups["body"]
				.Value.Split('\n')
				.Where(line =>
					line.StartsWith('|')
					&& !line.StartsWith("| Area", StringComparison.Ordinal)
					&& !line.StartsWith("| ---", StringComparison.Ordinal)
				)
				.SelectMany(line => TypeName().Matches(line.Split('|')[2]).Select(match => match.Groups[1].Value)),
		];
	}

	[GeneratedRegex(@"^## Public surface\n(?<body>.*?)(?=^## |\z)", RegexOptions.Multiline | RegexOptions.Singleline)]
	private static partial Regex SurfaceSection();

	[GeneratedRegex("`([A-Za-z]+)`")]
	private static partial Regex TypeName();
}
