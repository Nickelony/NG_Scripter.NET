using System.ComponentModel;
using System.Diagnostics;
using IrisScript.Kernel.Infrastructure;
using IrisScript.Tests.Support;

namespace IrisScript.Tests.Kernel.Infrastructure;

[TestClass]
public sealed class PathResolverTests
{
	[TestMethod]
	[DataRow(ResolverKind.Cached, DisplayName = nameof(ResolveFullPath_RestoresOnDiskCasing) + " (Cached)")]
	[DataRow(ResolverKind.Uncached, DisplayName = nameof(ResolveFullPath_RestoresOnDiskCasing) + " (Uncached)")]
	[DataRow(ResolverKind.CachedListing, DisplayName = nameof(ResolveFullPath_RestoresOnDiskCasing) + " (Cached list)")]
	[DataRow(ResolverKind.UncachedListing, DisplayName = nameof(ResolveFullPath_RestoresOnDiskCasing) + " (Uncached list)")]
	[TestCategory("IO")]
	public void ResolveFullPath_RestoresOnDiskCasing(ResolverKind kind)
	{
		using var workspace = TestWorkspace.CreateEmpty();

		string baseDirectory = workspace.RootPath;
		string actualDirectory = Path.Combine(baseDirectory, "EngineX", "SubDir");

		Directory.CreateDirectory(actualDirectory);
		File.WriteAllText(Path.Combine(actualDirectory, "Script.txt"), string.Empty);

		PathResolver resolver = CreateResolver(kind);

		string resolvedDirectory = resolver.ResolveFullPath(Path.Combine(baseDirectory, "enginex", "SUBDIR"));
		Assert.EndsWith(Path.Combine("EngineX", "SubDir"), resolvedDirectory, "Directory casing must be restored from disk.");

		string resolvedFile = resolver.ResolveFullPath(Path.Combine(path1: baseDirectory, path2: "ENGINEX", path3: "subdir", path4: "script.TXT"));

		Assert.EndsWith(Path.Combine("SubDir", "Script.txt"), resolvedFile, "File casing must be restored from disk.");
		Assert.IsTrue(File.Exists(resolvedFile), "The resolved file path must exist.");

		string resolvedMissing = resolver.ResolveFullPath(
			Path.Combine(path1: baseDirectory, path2: "enginex", path3: "subdir", path4: "MISSING.DAT")
		);

		Assert.EndsWith(
			Path.Combine("SubDir", "MISSING.DAT"),
			resolvedMissing,
			"Non-existent segments keep their requested casing while resolved parents are used."
		);
	}

	[TestMethod]
	[DataRow(ResolverKind.Cached, DisplayName = nameof(ResolveFullPath_RestoresCasingOfHiddenEntry) + " (Cached)")]
	[DataRow(ResolverKind.Uncached, DisplayName = nameof(ResolveFullPath_RestoresCasingOfHiddenEntry) + " (Uncached)")]
	[DataRow(ResolverKind.CachedListing, DisplayName = nameof(ResolveFullPath_RestoresCasingOfHiddenEntry) + " (Cached list)")]
	[DataRow(ResolverKind.UncachedListing, DisplayName = nameof(ResolveFullPath_RestoresCasingOfHiddenEntry) + " (Uncached list)")]
	[TestCategory("IO")]
	public void ResolveFullPath_RestoresCasingOfHiddenEntry(ResolverKind kind)
	{
		using var workspace = TestWorkspace.CreateEmpty();
		DirectoryInfo directory = Directory.CreateDirectory(workspace.PathOf("HiddenDir"));

		directory.Attributes |= FileAttributes.Hidden;

		Assert.EndsWith(Path.DirectorySeparatorChar + "HiddenDir", CreateResolver(kind).ResolveFullPath(workspace.PathOf("hiddendir")));
	}

	[TestMethod]
	[DataRow(ResolverKind.Cached, DisplayName = nameof(ResolveFullPath_WildcardSegment_MatchesOnlyItself) + " (Cached)")]
	[DataRow(ResolverKind.Uncached, DisplayName = nameof(ResolveFullPath_WildcardSegment_MatchesOnlyItself) + " (Uncached)")]
	[DataRow(ResolverKind.CachedListing, DisplayName = nameof(ResolveFullPath_WildcardSegment_MatchesOnlyItself) + " (Cached list)")]
	[DataRow(ResolverKind.UncachedListing, DisplayName = nameof(ResolveFullPath_WildcardSegment_MatchesOnlyItself) + " (Uncached list)")]
	[TestCategory("IO")]
	public void ResolveFullPath_WildcardSegment_MatchesOnlyItself(ResolverKind kind)
	{
		using var workspace = TestWorkspace.CreateEmpty();
		File.WriteAllText(workspace.PathOf("Script.txt"), string.Empty);

		Assert.EndsWith(
			Path.DirectorySeparatorChar + "*",
			CreateResolver(kind).ResolveFullPath(workspace.PathOf("*")),
			"A wildcard segment must not match an existing entry."
		);
	}

	[TestMethod]
	[DataRow(ResolverKind.Cached, DisplayName = nameof(ResolveFullPath_FolderThatHoldsTwoSpellings_TakesTheOneNamed) + " (Cached)")]
	[DataRow(ResolverKind.Uncached, DisplayName = nameof(ResolveFullPath_FolderThatHoldsTwoSpellings_TakesTheOneNamed) + " (Uncached)")]
	[DataRow(ResolverKind.CachedListing, DisplayName = nameof(ResolveFullPath_FolderThatHoldsTwoSpellings_TakesTheOneNamed) + " (Cached list)")]
	[DataRow(ResolverKind.UncachedListing, DisplayName = nameof(ResolveFullPath_FolderThatHoldsTwoSpellings_TakesTheOneNamed) + " (Uncached list)")]
	[TestCategory("IO")]
	public void ResolveFullPath_FolderThatHoldsTwoSpellings_TakesTheOneNamed(ResolverKind kind)
	{
		using var workspace = TestWorkspace.CreateCaseSensitive();

		File.WriteAllText(workspace.PathOf("Script.txt"), "upper");
		File.WriteAllText(workspace.PathOf("script.txt"), "lower");

		PathResolver resolver = CreateResolver(kind);

		Assert.AreEqual("script.txt", Path.GetFileName(resolver.ResolveFullPath(workspace.PathOf("script.txt"))));
		Assert.AreEqual("Script.txt", Path.GetFileName(resolver.ResolveFullPath(workspace.PathOf("SCRIPT.TXT"))));
	}

	[TestMethod]
	[DataRow(ResolverKind.Cached, DisplayName = nameof(ResolveFullPath_EmptyOrWhitespace_IsReturnedUnchanged) + " (Cached)")]
	[DataRow(ResolverKind.Uncached, DisplayName = nameof(ResolveFullPath_EmptyOrWhitespace_IsReturnedUnchanged) + " (Uncached)")]
	[TestCategory("Fast")]
	public void ResolveFullPath_EmptyOrWhitespace_IsReturnedUnchanged(ResolverKind kind)
	{
		PathResolver resolver = CreateResolver(kind);

		Assert.AreEqual(string.Empty, resolver.ResolveFullPath(string.Empty));
		Assert.AreEqual("   ", resolver.ResolveFullPath("   "));
	}

	[TestMethod]
	[DataRow(ResolverKind.Cached, DisplayName = nameof(ResolveScriptPath_ReadsABackslashAsAFolderSeparator) + " (Cached)")]
	[DataRow(ResolverKind.Uncached, DisplayName = nameof(ResolveScriptPath_ReadsABackslashAsAFolderSeparator) + " (Uncached)")]
	[DataRow(ResolverKind.CachedListing, DisplayName = nameof(ResolveScriptPath_ReadsABackslashAsAFolderSeparator) + " (Cached list)")]
	[DataRow(ResolverKind.UncachedListing, DisplayName = nameof(ResolveScriptPath_ReadsABackslashAsAFolderSeparator) + " (Uncached list)")]
	[TestCategory("IO")]
	public void ResolveScriptPath_ReadsABackslashAsAFolderSeparator(ResolverKind kind)
	{
		// A script is written for Windows, so "sub\Inc.txt" names a file in a folder on every file system.
		using TestWorkspace workspace = TestWorkspace.CreateEmpty().WithTextFile(Path.Combine("Sub", "Inc.txt"), string.Empty);

		string resolved = CreateResolver(kind).ResolveScriptPath(workspace.RootPath, @"sub\INC.TXT");

		Assert.EndsWith(Path.DirectorySeparatorChar + Path.Combine("Sub", "Inc.txt"), resolved);
		Assert.IsTrue(File.Exists(resolved), resolved);
	}

	[TestMethod]
	[DataRow(ResolverKind.Cached, DisplayName = nameof(ResolveScriptPath_KeepsTheBackslashesOfTheFolder) + " (Cached)")]
	[DataRow(ResolverKind.Uncached, DisplayName = nameof(ResolveScriptPath_KeepsTheBackslashesOfTheFolder) + " (Uncached)")]
	[DataRow(ResolverKind.CachedListing, DisplayName = nameof(ResolveScriptPath_KeepsTheBackslashesOfTheFolder) + " (Cached list)")]
	[DataRow(ResolverKind.UncachedListing, DisplayName = nameof(ResolveScriptPath_KeepsTheBackslashesOfTheFolder) + " (Uncached list)")]
	[TestCategory("IO")]
	public void ResolveScriptPath_KeepsTheBackslashesOfTheFolder(ResolverKind kind)
	{
		// Only the script's part is written for Windows, so on Unix a folder whose name holds '\' keeps it; the folder does not exist, so
		// the path keeps every segment as given.
		using var workspace = TestWorkspace.CreateEmpty();
		PathResolver resolver = CreateResolver(kind);

		string folder = Path.Join(resolver.ResolveFullPath(workspace.RootPath), @"trle\one");

		string resolved = resolver.ResolveScriptPath(folder, @"sub\a.txt");

		Assert.AreEqual(Path.Join(folder, "sub", "a.txt"), resolved);
	}

	[TestMethod]
	[DataRow(ResolverKind.Cached, DisplayName = nameof(ResolveScriptPath_RootedScriptPath_NamesItself) + " (Cached)")]
	[DataRow(ResolverKind.Uncached, DisplayName = nameof(ResolveScriptPath_RootedScriptPath_NamesItself) + " (Uncached)")]
	[DataRow(ResolverKind.CachedListing, DisplayName = nameof(ResolveScriptPath_RootedScriptPath_NamesItself) + " (Cached list)")]
	[DataRow(ResolverKind.UncachedListing, DisplayName = nameof(ResolveScriptPath_RootedScriptPath_NamesItself) + " (Uncached list)")]
	[TestCategory("IO")]
	public void ResolveScriptPath_RootedScriptPath_NamesItself(ResolverKind kind)
	{
		using TestWorkspace workspace = TestWorkspace.CreateEmpty().WithTextFile("Inc.txt", string.Empty);
		PathResolver resolver = CreateResolver(kind);

		string resolved = resolver.ResolveScriptPath(Path.Join(workspace.RootPath, "other"), workspace.PathOf("INC.TXT"));

		Assert.AreEqual(resolver.ResolveFullPath(workspace.PathOf("Inc.txt")), resolved);
	}

	[TestMethod]
	[OSCondition(OperatingSystems.Linux)]
	[DataRow(ResolverKind.Cached, DisplayName = nameof(ResolveScriptPath_FolderNameThatHoldsABackslash_FindsTheFile) + " (Cached)")]
	[DataRow(ResolverKind.Uncached, DisplayName = nameof(ResolveScriptPath_FolderNameThatHoldsABackslash_FindsTheFile) + " (Uncached)")]
	[DataRow(ResolverKind.CachedListing, DisplayName = nameof(ResolveScriptPath_FolderNameThatHoldsABackslash_FindsTheFile) + " (Cached list)")]
	[DataRow(ResolverKind.UncachedListing, DisplayName = nameof(ResolveScriptPath_FolderNameThatHoldsABackslash_FindsTheFile) + " (Uncached list)")]
	[TestCategory("IO")]
	public void ResolveScriptPath_FolderNameThatHoldsABackslash_FindsTheFile(ResolverKind kind)
	{
		// Linux allows '\' in a folder name, which Windows reads as a separator, so the test runs on Linux alone.
		using var workspace = TestWorkspace.CreateEmpty();
		PathResolver resolver = CreateResolver(kind);

		string folder = Path.Join(resolver.ResolveFullPath(workspace.RootPath), @"trle\one");

		Directory.CreateDirectory(Path.Join(folder, "Sub"));
		File.WriteAllText(Path.Join(folder, "Sub", "Inc.txt"), string.Empty);

		string resolved = resolver.ResolveScriptPath(folder, @"sub\INC.TXT");

		Assert.AreEqual(Path.Join(folder, "Sub", "Inc.txt"), resolved);
	}

	[TestMethod]
	[TestCategory("IO")]
	public void ResolveFullPath_SeveralPathsBelowOneFolder_ListsEachFolderOnce()
	{
		using TestWorkspace workspace = TestWorkspace
			.CreateEmpty()
			.WithTextFile(Path.Combine("sub", "A.txt"), string.Empty)
			.WithTextFile(Path.Combine("sub", "B.txt"), string.Empty)
			.WithTextFile("Top.txt", string.Empty)
			.WithTextFile(Path.Combine("other", "C.txt"), string.Empty);

		var resolver = PathResolver.ForListings(cacheListings: true);

		string first = resolver.ResolveFullPath(workspace.PathOf(@"SUB\a.txt"));
		int listedForFirst = resolver.ListingCount;

		string second = resolver.ResolveFullPath(workspace.PathOf(@"sub\B.TXT"));
		string third = resolver.ResolveFullPath(workspace.PathOf("top.txt"));

		Assert.AreEqual(listedForFirst, resolver.ListingCount, "Paths below folders already listed read no listing.");

		string fourth = resolver.ResolveFullPath(workspace.PathOf(@"OTHER\c.txt"));

		Assert.AreEqual(listedForFirst + 1, resolver.ListingCount, "A path below a new folder lists that folder alone.");

		Assert.EndsWith(Path.Combine("sub", "A.txt"), first);
		Assert.EndsWith(Path.Combine("sub", "B.txt"), second);
		Assert.EndsWith(Path.DirectorySeparatorChar + "Top.txt", third);
		Assert.EndsWith(Path.Combine("other", "C.txt"), fourth);
	}

	[TestMethod]
	[TestCategory("IO")]
	public void ResolveFullPath_FolderThatCannotBeListed_IsTriedOnce()
	{
		using var workspace = TestWorkspace.CreateEmpty();
		var resolver = PathResolver.ForListings(cacheListings: true);

		string first = resolver.ResolveFullPath(workspace.PathOf(@"Missing\A.txt"));
		int listedForFirst = resolver.ListingCount;

		string second = resolver.ResolveFullPath(workspace.PathOf(@"Missing\B.txt"));

		Assert.AreEqual(listedForFirst, resolver.ListingCount, "A folder that cannot be listed is remembered as such.");
		Assert.EndsWith(Path.Combine("Missing", "A.txt"), first);
		Assert.EndsWith(Path.Combine("Missing", "B.txt"), second);
	}

	[TestMethod]
	[TestCategory("IO")]
	public void ResolveFullPath_FileCreatedAfterTheListing_IsNotSeenUnderTheNameAlreadyAnswered()
	{
		using var workspace = TestWorkspace.CreateEmpty();
		string requested = workspace.PathOf("data.txt");

		var resolver = new PathResolver();

		Assert.EndsWith(Path.DirectorySeparatorChar + "data.txt", resolver.ResolveFullPath(requested));

		File.WriteAllText(workspace.PathOf("Data.txt"), string.Empty);

		Assert.EndsWith(
			Path.DirectorySeparatorChar + "data.txt",
			resolver.ResolveFullPath(requested),
			"The resolver keeps the answer it gave before the file existed."
		);

		Assert.EndsWith(Path.DirectorySeparatorChar + "Data.txt", new PathResolver().ResolveFullPath(requested), "Resolvers share no listing.");

		Assert.EndsWith(
			Path.DirectorySeparatorChar + "Data.txt",
			PathResolver.Uncached.ResolveFullPath(requested),
			"The uncached resolver reads the folder again."
		);
	}

	[TestMethod]
	[TestCategory("IO")]
	public void ResolveFullPath_ResolvedName_IsRememberedByTheCachedResolverAlone()
	{
		using TestWorkspace workspace = TestWorkspace.CreateEmpty().WithTextFile("Inc.txt", string.Empty);
		string requested = workspace.PathOf("INC.TXT");

		var resolver = new PathResolver();

		Assert.EndsWith(Path.DirectorySeparatorChar + "Inc.txt", resolver.ResolveFullPath(requested));

		File.Move(workspace.PathOf("Inc.txt"), workspace.PathOf("Renamed.txt"));

		Assert.EndsWith(
			Path.DirectorySeparatorChar + "Inc.txt",
			resolver.ResolveFullPath(requested),
			"The cached resolver keeps the answer it gave."
		);

		Assert.EndsWith(
			Path.DirectorySeparatorChar + "INC.TXT",
			PathResolver.CreateUncached().ResolveFullPath(requested),
			"The uncached resolver reads the folder again."
		);
	}

	[TestMethod]
	[OSCondition(OperatingSystems.Windows)] // Only Windows reads an entry by name, so only there can a listed folder be asked again.
	[TestCategory("IO")]
	public void ResolveFullPath_OnWindows_FileCreatedAfterTheFolderWasListed_IsSeenWhenFirstAsked()
	{
		using TestWorkspace workspace = TestWorkspace.CreateEmpty().WithTextFile("Early.txt", string.Empty);
		var resolver = new PathResolver();

		resolver.ResolveFullPath(workspace.PathOf("missing.txt"));

		Assert.AreEqual(1, resolver.ListingCount, "A missing name lists its folder.");

		File.WriteAllText(workspace.PathOf("Late.txt"), string.Empty);

		Assert.EndsWith(Path.DirectorySeparatorChar + "Late.txt", resolver.ResolveFullPath(workspace.PathOf("LATE.TXT")));
		Assert.AreEqual(1, resolver.ListingCount, "A successful read of the entry needs no second listing.");
	}

	[TestMethod]
	[OSCondition(OperatingSystems.Windows)] // Only a Windows volume folds case by its own table, which the probe reads.
	[TestCategory("IO")]
	public void ResolveFullPath_OnWindows_TwoSigmas_ResolvesTheEntryWindowsOpensWhateverWasListed()
	{
		using TestWorkspace workspace = TestWorkspace.CreateEmpty().WithTwoSigmas();

		string requested = workspace.PathOf(TestWorkspace.SigmaRequest);
		string opened = File.ReadAllText(requested);

		var listed = new PathResolver();

		listed.ResolveFullPath(workspace.PathOf("missing.txt"));

		PathResolver[] resolvers = [PathResolver.CreateUncached(), new PathResolver(), listed];

		foreach (PathResolver resolver in resolvers)
			Assert.AreEqual(opened, File.ReadAllText(resolver.ResolveFullPath(requested)));
	}

	[TestMethod]
	[OSCondition(OperatingSystems.Windows)] // The listing resolver is the reference the probe must equal; only Windows probes.
	[TestCategory("IO")]
	public void ResolveFullPath_OnWindows_ResolvesTheSpellingTheListingResolves()
	{
		using TestWorkspace workspace = TestWorkspace.CreateEmpty().WithTextFile(Path.Combine("Sub", "Inc.txt"), string.Empty);
		DirectoryInfo hidden = Directory.CreateDirectory(workspace.PathOf("HiddenDir"));

		hidden.Attributes |= FileAttributes.Hidden;

		string system = Environment.SystemDirectory;

		string[] paths =
		[
			workspace.PathOf(@"sub\INC.txt"),
			workspace.PathOf(@"SUB\Missing.txt"),
			workspace.PathOf(@"missing\sub\inc.txt"),
			workspace.PathOf(@"hiddendir"),
			workspace.PathOf(@"SUB\*"),
			workspace.PathOf(@"SUB\In?.txt"),
			workspace.PathOf(@"sub\..\SUB\inc.txt\"),
			workspace.PathOf(@"SCRIPT\..\SUB\INC.TXT").ToUpperInvariant(),
			workspace.PathOf(@"sub\inc.txt."),
			@"\\?\" + workspace.PathOf(@"SUB\inc.TXT"),
			workspace.PathOf(@"SCRIPT"),
			system.ToUpperInvariant(),
			system.ToLowerInvariant(),
			Path.Combine(system, "KERNEL32.DLL"),
			(Path.GetPathRoot(system) ?? string.Empty).ToLowerInvariant(),
		];

		foreach (string path in paths)
			AssertEveryResolverAgreesWithTheListing(path);
	}

	[TestMethod]
	[OSCondition(OperatingSystems.Windows)] // Only Windows probes, and only a Windows path can pass MAX_PATH.
	[TestCategory("IO")]
	public void ResolveFullPath_OnWindows_PathPastMaxPath_ReadsNoListing()
	{
		using var workspace = TestWorkspace.CreateEmpty();

		string folder = workspace.PathOf(Path.Combine(new string('a', 100), new string('b', 100), new string('c', 100)));
		string path = Path.Combine(folder.ToUpperInvariant(), "INC.TXT");

		Directory.CreateDirectory(folder);
		File.WriteAllText(Path.Combine(folder, "Inc.txt"), string.Empty);

		Assert.IsGreaterThan(260, path.Length, "The test needs a path past MAX_PATH.");

		var resolver = PathResolver.CreateUncached();

		Assert.EndsWith(Path.DirectorySeparatorChar + "Inc.txt", resolver.ResolveFullPath(path));
		Assert.AreEqual(0, resolver.ListingCount);

		AssertEveryResolverAgreesWithTheListing(path);
	}

	[TestMethod]
	[OSCondition(OperatingSystems.Windows)] // Only Windows has junctions and the probe.
	[TestCategory("IO")]
	public void ResolveFullPath_OnWindows_PathThroughAJunction_ReadsNoListing()
	{
		using TestWorkspace workspace = TestWorkspace.CreateEmpty().WithTextFile(Path.Combine("Target", "Inc.txt"), string.Empty);

		string link = workspace.PathOf("Link");

		if (!TryCreateJunction(link, workspace.PathOf("Target")))
			Assert.Inconclusive($"This machine refuses to create a junction, or mklink cannot take the path of {link.Length} characters.");

		string path = workspace.PathOf(@"LINK\INC.TXT");

		var resolver = PathResolver.CreateUncached();

		Assert.EndsWith(Path.Combine("Link", "Inc.txt"), resolver.ResolveFullPath(path));
		Assert.AreEqual(0, resolver.ListingCount);

		AssertEveryResolverAgreesWithTheListing(path);
	}

	[TestMethod]
	[OSCondition(OperatingSystems.Windows)] // Only Windows has network paths and the probe.
	[TestCategory("IO")]
	public void ResolveFullPath_OnWindows_NetworkPath_ReadsNoListing()
	{
		using TestWorkspace workspace = TestWorkspace.CreateEmpty().WithTextFile(Path.Combine("Sub", "Inc.txt"), string.Empty);

		string root = workspace.RootPath;

		if (root.Length < 3 || root[1] != ':')
			Assert.Inconclusive("The workspace has no drive letter.");

		// The administrative share of the drive reaches the same folder through a network path.
		string share = @"\\localhost\" + root[0] + "$" + root[2..];

		if (!Directory.Exists(share))
			Assert.Inconclusive("The administrative share of the drive is not reachable.");

		string path = Path.Combine(share, "SUB", "INC.TXT");

		var resolver = PathResolver.CreateUncached();

		Assert.EndsWith(Path.Combine("Sub", "Inc.txt"), resolver.ResolveFullPath(path));
		Assert.AreEqual(0, resolver.ListingCount);

		AssertEveryResolverAgreesWithTheListing(path);
	}

	private static void AssertEveryResolverAgreesWithTheListing(string path)
	{
		string expected = PathResolver.ForListings(cacheListings: false).ResolveFullPath(path);

		var listed = new PathResolver();

		// Each folder above the path is listed first, which the probe must not let change the answer.
		for (string? folder = Path.GetDirectoryName(Path.GetFullPath(path)); folder is not null; folder = Path.GetDirectoryName(folder))
			listed.ResolveFullPath(Path.Combine(folder, "no-such-entry"));

		Assert.AreEqual(expected, PathResolver.CreateUncached().ResolveFullPath(path), path);
		Assert.AreEqual(expected, new PathResolver().ResolveFullPath(path), path);
		Assert.AreEqual(expected, listed.ResolveFullPath(path), path);
	}

	private static bool TryCreateJunction(string link, string target)
	{
		var startInfo = new ProcessStartInfo("cmd.exe")
		{
			CreateNoWindow = true,
			UseShellExecute = false,
			RedirectStandardOutput = true,
			RedirectStandardError = true,
		};

		foreach (string argument in new[] { "/c", "mklink", "/J", link, target })
			startInfo.ArgumentList.Add(argument);

		try
		{
			using var process = Process.Start(startInfo);

			if (process is null)
				return false;

			process.StandardOutput.ReadToEnd();
			process.StandardError.ReadToEnd();

			return process.WaitForExit(15000) && process.ExitCode == 0 && Directory.Exists(link);
		}
		catch (Win32Exception)
		{
			return false;
		}
	}

	private static PathResolver CreateResolver(ResolverKind kind)
	{
		return kind switch
		{
			ResolverKind.Cached => new PathResolver(),
			ResolverKind.Uncached => PathResolver.Uncached,
			ResolverKind.CachedListing => PathResolver.ForListings(cacheListings: true),
			_ => PathResolver.ForListings(cacheListings: false),
		};
	}

	public enum ResolverKind
	{
		Cached,
		Uncached,
		CachedListing,
		UncachedListing,
	}
}
