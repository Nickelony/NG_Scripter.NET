namespace IrisScript.Tests.Repository;

/// <summary>Holds each row of a table in the live pages on one line, because a Markdown row cannot span lines.</summary>
[TestClass]
[TestCategory("Repository")]
public sealed class PageTableGuardTests
{
	[TestMethod]
	public void TheTablesOfTheLivePages_HoldEachRowOnOneLine()
	{
		string[] broken =
		[
			.. RepositoryPaths
				.LivePages()
				.SelectMany(page => FindBrokenTableRows(File.ReadAllText(page)).Select(finding => $"{RepositoryPaths.Relative(page)}: {finding}")),
		];

		Assert.IsEmpty(
			broken,

			"A table row cannot span lines, so a wrapped row splits a table, and the layers table would lose its categories:\n"
				+ string.Join("\n", broken)
		);
	}

	// The root pages come from the live-set bullet of STYLEGUIDE.md, so a parse that finds none would leave the guard blind.
	[TestMethod]
	public void LivePages_HoldTheRootPagesThatTheStyleGuideNames()
	{
		string[] relative = [.. RepositoryPaths.LivePages().Select(RepositoryPaths.Relative)];

		foreach (string page in new[] { "README.md", "CONTRIBUTING.md", "CONVENTIONS.md", "REVIEW_FINDINGS.md", "STYLEGUIDE.md" })
			Assert.Contains(page, relative);
	}

	// The sample wraps a row inside its cell, and the table after it is whole.
	[TestMethod]
	public void FindBrokenTableRows_ReportsARowThatWrapsInsideItsCellAndTheLineThatContinuesIt()
	{
		const string sample = """
			| A | B |
			| --- | --- |
			| one | two |
			| three | four,
			and five |

			| C |
			| --- |
			| six |
			""";

		Assert.AreSequenceEqual(
			[
				"Line 4 holds 2 pipes where the header of its table holds 3: | three | four,",
				"Line 5 continues the table row above it: and five |",
			],

			FindBrokenTableRows(sample)
		);
	}

	// The sample escapes a pipe inside a cell, ends a table with a line of spaces, and holds a fenced block that looks like a
	// wrapped table.
	[TestMethod]
	public void FindBrokenTableRows_IgnoresAnEscapedPipeALineOfSpacesAfterATableAndAFencedBlock()
	{
		string sample = string.Join(
			'\n',
			"| A | B |",
			"| --- | --- |",
			"| one \\| two | three |",
			"   ",
			"Text after the table.",
			"",
			"```text",
			"| C | D |",
			"| wrapped",
			"```"
		);

		Assert.IsEmpty(FindBrokenTableRows(sample));
	}

	// A table is a run of lines that start with a pipe, and its first line is the header. A blank line or a fenced block ends it.
	private static IEnumerable<string> FindBrokenTableRows(string page)
	{
		string[] lines = page.ReplaceLineEndings("\n").Split('\n');
		int headerPipes = 0;
		bool inFence = false;

		for (int i = 0; i < lines.Length; i++)
		{
			string line = lines[i];

			if (line.TrimStart().StartsWith("```", StringComparison.Ordinal) || line.TrimStart().StartsWith("~~~", StringComparison.Ordinal))
			{
				inFence = !inFence;
				headerPipes = 0;
			}
			else if (inFence || string.IsNullOrWhiteSpace(line))
			{
				headerPipes = 0;
			}
			else if (line.TrimStart().StartsWith('|'))
			{
				int pipes = CountUnescapedPipes(line);

				if (headerPipes == 0)
					headerPipes = pipes;
				else if (pipes != headerPipes)
					yield return $"Line {i + 1} holds {pipes} pipes where the header of its table holds {headerPipes}: {line}";
			}
			else if (headerPipes > 0)
			{
				yield return $"Line {i + 1} continues the table row above it: {line}";
			}
		}
	}

	// A backslash makes the next character literal, so an escaped pipe does not split a cell.
	private static int CountUnescapedPipes(string line)
	{
		int pipes = 0;

		for (int i = 0; i < line.Length; i++)
		{
			if (line[i] == '\\')
				i++;
			else if (line[i] == '|')
				pipes++;
		}

		return pipes;
	}
}
