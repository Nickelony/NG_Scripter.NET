using IrisScript.Tests.Support;

namespace IrisScript.Tests.Parity;

/// <summary>
/// Compares a TR4 compile of each workspace of <c>Fixtures/Tr4</c> with the files the DOS <c>script.exe</c> wrote for it
/// (see <c>Fixtures/Tr4/README.md</c>).
/// </summary>
[TestClass]
public sealed class Tr4GoldenTests(TestContext testContext)
{
	public static IEnumerable<object[]> Workspaces() =>
		Directory
			.EnumerateDirectories(TestFixtures.Tr4Directory)
			.Select(Path.GetFileName)
			.OfType<string>()
			.Order(StringComparer.Ordinal)
			.Select(name => new object[] { name });

	[TestMethod]
	[TestCategory("Tr4Parity")]
	[DynamicData(nameof(Workspaces))]
	public void Workspace_MatchesTheScriptExeOutputs(string workspaceName)
	{
		// script.exe writes capitals, and on Linux a search pattern matches with regard to case unless told otherwise.
		var anyCase = new EnumerationOptions { MatchCasing = MatchCasing.CaseInsensitive };
		string[] goldens = [.. Directory.GetFiles(TestFixtures.Tr4OutputDirectory(workspaceName), "*.dat", anyCase)];

		Assert.IsNotEmpty(goldens, $"{workspaceName} has no script.exe output; commit the files script.exe wrote.");

		using var workspace = ClassicWorkspace.CreateFrom(TestFixtures.Tr4WorkspaceDirectory(workspaceName));

		CompileResult result = workspace.Compile();

		Assert.IsTrue(result.Success, $"The compile failed. {DiagnosticAssert.Describe(result.Diagnostics)}");

		// The port keeps the casing of the File= line, so the names compare without regard to case.
		Assert.AreSequenceEqual(
			[.. goldens.Select(path => Path.GetFileName(path).ToUpperInvariant()).Order(StringComparer.Ordinal)],
			[.. workspace.OutputNames().Select(name => name.ToUpperInvariant()).Order(StringComparer.Ordinal)],
			"The port wrote other files than script.exe."
		);

		foreach (string golden in goldens)
		{
			string output = Directory
				.GetFiles(workspace.EngineDirectory)
				.Single(path => Path.GetFileName(path).Equals(Path.GetFileName(golden), StringComparison.OrdinalIgnoreCase));

			GoldenAssert.FileMatches(File.ReadAllBytes(golden), output, testContext);
		}
	}
}
