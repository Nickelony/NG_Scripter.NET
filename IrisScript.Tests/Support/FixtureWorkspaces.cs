namespace IrisScript.Tests.Support;

/// <summary>
/// Lists the checked-in workspaces of the fixtures, the inputs of the byte-parity goldens, for a test that runs over each of them.
/// </summary>
/// <remarks>
/// A workspace is named by its folder below <c>Fixtures</c>, such as <c>Workspace</c>, <c>Quirks</c> or <c>Corpus/Includes</c>.
/// </remarks>
public static class FixtureWorkspaces
{
	private const string CorpusPrefix = "Corpus/";

	/// <summary>Lists the name of every fixture workspace, one data row each, in a fixed order.</summary>
	public static IEnumerable<object[]> Names()
	{
		string[] corpus =
		[
			.. Directory
				.EnumerateDirectories(TestFixtures.CorpusDirectory)
				.Select(Path.GetFileName)
				.OfType<string>()
				.Where(name => Directory.Exists(TestFixtures.CorpusWorkspaceDirectory(name)))
				.Select(name => CorpusPrefix + name)
				.Order(StringComparer.Ordinal),
		];

		string[] names = ["Workspace", "Quirks", .. corpus];

		return names.Select(name => new object[] { name });
	}

	/// <summary>Gets the input folder of a fixture workspace.</summary>
	/// <param name="name">The name <see cref="Names"/> gives.</param>
	public static string DirectoryOf(string name)
	{
		return name switch
		{
			"Workspace" => TestFixtures.WorkspaceDirectory,
			"Quirks" => TestFixtures.QuirksWorkspaceDirectory,
			_ when name.StartsWith(CorpusPrefix, StringComparison.Ordinal) => TestFixtures.CorpusWorkspaceDirectory(name[CorpusPrefix.Length..]),
			_ => throw new ArgumentException($"'{name}' names no fixture workspace.", nameof(name)),
		};
	}
}
