namespace IrisScript.Tests.Repository;

/// <summary>
/// Holds the test of <c>SolutionName</c> that decides whether a build is this repository's in <c>Directory.Build.props</c>.
/// </summary>
/// <remarks>
/// The common targets, which <c>Directory.Build.targets</c> and the projects run after, default an unset
/// <c>SolutionName</c> to <c>*Undefined*</c>, so a test of it anywhere else never sees it empty and every own build of
/// one project silently loses the Stanza rules.
/// </remarks>
[TestClass]
[TestCategory("Repository")]
public sealed class StanzaDetectionGuardTests
{
	private const string SolutionNameTest = "'$(SolutionName)'";

	[TestMethod]
	public void DirectoryBuildProps_HoldsTheSolutionNameTest()
	{
		string props = File.ReadAllText(RepositoryPaths.Below("Directory.Build.props"));
		Assert.Contains(SolutionNameTest, props, "The detection of an own build reads SolutionName before the common targets default it.");
	}

	[TestMethod]
	public void TheOtherBuildFiles_DoNotTestTheSolutionName()
	{
		string[] misplaced =
		[
			.. OtherBuildFiles()
				.Where(file => File.ReadAllText(file).Contains(SolutionNameTest, StringComparison.Ordinal))
				.Select(RepositoryPaths.Relative)
				.Order(StringComparer.Ordinal),
		];

		Assert.IsEmpty(
			misplaced,

			"The common targets set an unset SolutionName to *Undefined*, so only Directory.Build.props sees it empty:\n"
				+ string.Join("\n", misplaced)
		);
	}

	// The other build files are the targets at the root and the project file of each folder at the root. The walk goes no deeper,
	// so it never reaches a build output.
	private static IEnumerable<string> OtherBuildFiles()
	{
		string root = RepositoryPaths.Root();

		foreach (string file in Directory.EnumerateFiles(root, "*.targets"))
			yield return file;

		foreach (string folder in Directory.EnumerateDirectories(root))
		{
			foreach (string file in Directory.EnumerateFiles(folder, "*.csproj"))
				yield return file;
		}
	}
}
