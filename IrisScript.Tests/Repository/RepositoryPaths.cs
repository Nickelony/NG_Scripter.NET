using System.Text.RegularExpressions;

namespace IrisScript.Tests.Repository;

/// <summary>Locates the repository root that the guards read, and the C# sources and live pages below it.</summary>
internal static class RepositoryPaths
{
	private const string SolutionFile = "IrisScript.slnx";
	private const string StyleGuide = "STYLEGUIDE.md";

	private static readonly Regex s_liveSetBullet = new(@"^- The live set is(?<bullet>.*?)(?=^- |\n\n)", RegexOptions.Multiline | RegexOptions.Singleline);
	private static readonly Regex s_rootPage = new(@"`(?<page>[^`/]+\.md)`");

	/// <summary>Finds the root by walking up for the solution file, and fails when it is absent.</summary>
	internal static string Root()
	{
		DirectoryInfo? directory = new(AppContext.BaseDirectory);

		while (directory is not null)
		{
			if (File.Exists(Path.Combine(directory.FullName, SolutionFile)))
				return directory.FullName;

			directory = directory.Parent;
		}

		Assert.Fail(
			$"The repository root could not be found above '{AppContext.BaseDirectory}', so the repository "
				+ "guards cannot run and this build proves nothing about them. A full checkout is needed."
		);

		return string.Empty;
	}

	internal static string Below(params string[] segments) => Path.Combine([Root(), .. segments]);

	/// <summary>Gets the path from the repository root, written with forward slashes.</summary>
	internal static string Relative(string path) => Path.GetRelativePath(Root(), path).Replace('\\', '/');

	/// <summary>
	/// Lists the Markdown pages of the live set that STYLEGUIDE.md names: the pages at the root, the guides under
	/// <c>docs</c> and the readmes under <c>IrisScript.Tests/Fixtures</c>.
	/// </summary>
	internal static IEnumerable<string> LivePages()
	{
		return
		[
			.. RootPages().Select(page => Below(page)),
			.. Directory.EnumerateFiles(Below("docs"), "*.md", SearchOption.AllDirectories).Order(StringComparer.Ordinal),
			.. Directory
				.EnumerateFiles(Below("IrisScript.Tests", "Fixtures"), "README.md", SearchOption.AllDirectories)
				.Order(StringComparer.Ordinal),
		];
	}

	/// <summary>
	/// Reads the names of the pages at the root from the live-set bullet of STYLEGUIDE.md, which puts each in backticks
	/// except the style guide itself, so a page the guide lists is scanned without a second list to edit.
	/// </summary>
	private static string[] RootPages()
	{
		string text = File.ReadAllText(Below(StyleGuide)).ReplaceLineEndings("\n");
		Match bullet = s_liveSetBullet.Match(text);

		if (!bullet.Success)
			Assert.Fail($"{StyleGuide} holds no bullet that starts 'The live set is', so the live pages cannot be derived.");

		return
		[
			.. s_rootPage.Matches(bullet.Groups["bullet"].Value).Select(match => match.Groups["page"].Value).Append(StyleGuide).Distinct(),
		];
	}

	/// <summary>
	/// Lists the C# sources below a folder, never entering a <c>bin</c>, <c>obj</c> or <c>TestResults</c> folder.
	/// </summary>
	/// <remarks>
	/// The test workspaces of a running suite live in the build output, so a walk that entered it would race
	/// their creation and deletion.
	/// </remarks>
	internal static IEnumerable<string> SourceFilesBelow(string folder)
	{
		foreach (string file in Directory.EnumerateFiles(folder, "*.cs"))
			yield return file;

		foreach (string child in Directory.EnumerateDirectories(folder))
		{
			if (Path.GetFileName(child) is "bin" or "obj" or "TestResults")
				continue;

			foreach (string file in SourceFilesBelow(child))
				yield return file;
		}
	}
}
