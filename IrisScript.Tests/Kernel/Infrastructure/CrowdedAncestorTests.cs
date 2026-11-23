using IrisScript.Kernel.Infrastructure;
using IrisScript.Tests.Support;

namespace IrisScript.Tests.Kernel.Infrastructure;

// A folder above the engine folder can hold many entries, such as the system temp folder, and a run must not pay for them.
// Only Windows reads an entry by name without a listing, so the class runs there alone.
[TestClass]
[OSCondition(OperatingSystems.Windows)]
public sealed class CrowdedAncestorTests
{
	private const int CrowdSize = 10_000;

	private static string s_crowdedFolder = string.Empty;

	[ClassInitialize]
	public static void CreateCrowdedFolder(TestContext _)
	{
		// Every test of the class is skipped elsewhere, so no other platform pays for the crowd.
		if (!OperatingSystem.IsWindows())
			return;

		s_crowdedFolder = Path.Combine(TestWorkspace.TempRoot, "Crowded-" + Guid.NewGuid().ToString("N"));

		Directory.CreateDirectory(s_crowdedFolder);

		for (int i = 0; i < CrowdSize; i++)
			File.WriteAllBytes(Path.Combine(s_crowdedFolder, "entry" + i + ".tmp"), []);
	}

	[TestMethod]
	[DataRow(true, DisplayName = nameof(ResolveFullPath_BelowACrowdedFolder_ListsNothing) + " (Cached)")]
	[DataRow(false, DisplayName = nameof(ResolveFullPath_BelowACrowdedFolder_ListsNothing) + " (Uncached)")]
	[TestCategory("IO")]
	public void ResolveFullPath_BelowACrowdedFolder_ListsNothing(bool cached)
	{
		// Each row has a folder of its own, because the rows may run at the same time.
		string name = cached ? "Cached" : "Uncached";
		string folder = Path.Combine(s_crowdedFolder, name, "Engine");

		Directory.CreateDirectory(folder);
		File.WriteAllBytes(Path.Combine(folder, "Script.dat"), []);

		// The uncached resolver is a private instance, because the shared one counts the listings of every test.
		PathResolver resolver = cached ? new PathResolver() : PathResolver.CreateUncached();

		string resolved = resolver.ResolveFullPath(
			Path.Combine(path1: s_crowdedFolder.ToUpperInvariant(), path2: name.ToUpperInvariant(), path3: "engine", path4: "SCRIPT.DAT")
		);

		Assert.AreEqual(BelowTheDrive(Path.Combine(folder, "Script.dat")), BelowTheDrive(resolved));
		Assert.AreEqual(0, resolver.ListingCount);

		string missing = resolver.ResolveFullPath(
			Path.Combine(path1: s_crowdedFolder, path2: name.ToLowerInvariant(), path3: "ENGINE", path4: "Missing.dat")
		);

		Assert.AreEqual(BelowTheDrive(Path.Combine(folder, "Missing.dat")), BelowTheDrive(missing));
		Assert.AreEqual(1, resolver.ListingCount, "A missing entry lists its own folder alone, never a folder above it.");
	}

	[TestMethod]
	[TestCategory("IO")]
	public void Compile_BelowACrowdedFolder_PublishesTheSameFilesAsBeside()
	{
		using var clean = TestWorkspace.CreateCompilable();

		string crowdedRoot = Path.Combine(s_crowdedFolder, "Compiled");

		CopyDirectory(clean.RootPath, crowdedRoot);

		IrisScriptCompilerOptions cleanOptions = clean.CreateOptions();

		// The engine folder is named in the wrong case, so the published paths show whether the casing is restored above it.
		IrisScriptCompilerOptions crowdedOptions = IrisScriptCompilerOptions.CreateDefaults(IrisScriptDialect.Trng, crowdedRoot.ToUpperInvariant(), mainLanguage: "English") with
		{
			DeterministicSeed = cleanOptions.DeterministicSeed,
		};

		CompileResult cleanResult = TestWorkspace.CreateCompiler().Compile(cleanOptions);
		CompileResult crowdedResult = TestWorkspace.CreateCompiler().Compile(crowdedOptions);

		Assert.IsTrue(cleanResult.Success);
		Assert.IsTrue(crowdedResult.Success);

		Assert.AreEqual(
			string.Join('|', cleanResult.PublishedFiles.Select(file => Path.GetRelativePath(clean.RootPath, file))),
			string.Join('|', crowdedResult.PublishedFiles.Select(file => Path.GetRelativePath(crowdedRoot, file)))
		);

		Assert.IsTrue(
			crowdedResult.PublishedFiles.All(file => BelowTheDrive(file).StartsWith(BelowTheDrive(crowdedRoot), StringComparison.Ordinal)),
			"The published paths take the casing on disk."
		);

		// The root of a message keeps the casing of the option, so its replacement ignores case; the published paths pin the casing.
		Assert.AreEqual(
			string.Join('|', cleanResult.Diagnostics.Select(diagnostic => diagnostic.Message.Replace(clean.RootPath, "<root>"))),

			string.Join(
				'|',
				crowdedResult.Diagnostics.Select(diagnostic => diagnostic.Message.Replace(crowdedRoot, "<root>", StringComparison.OrdinalIgnoreCase))
			)
		);

		CollectionAssert.AreEqual(clean.ReadScriptDat(), File.ReadAllBytes(Path.Combine(crowdedRoot, "Script.dat")));
	}

	// The resolver keeps the drive letter as written, so a comparison of the casing on disk leaves the drive out.
	private static string BelowTheDrive(string path) => path[(Path.GetPathRoot(path) ?? string.Empty).Length..];

	private static void CopyDirectory(string source, string destination)
	{
		Directory.CreateDirectory(destination);

		foreach (string file in Directory.GetFiles(source))
			File.Copy(file, Path.Combine(destination, Path.GetFileName(file)));

		foreach (string directory in Directory.GetDirectories(source))
			CopyDirectory(directory, Path.Combine(destination, Path.GetFileName(directory)));
	}
}
