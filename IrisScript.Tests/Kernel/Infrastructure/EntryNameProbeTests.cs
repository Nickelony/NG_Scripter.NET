using System.Runtime.InteropServices;
using IrisScript.Kernel.Infrastructure;
using IrisScript.Tests.Support;

namespace IrisScript.Tests.Kernel.Infrastructure;

[TestClass]
public sealed class EntryNameProbeTests
{
	[TestMethod]
	[OSCondition(OperatingSystems.Windows)] // Only Windows has the probe.
	[TestCategory("IO")]
	public void TryGetStoredName_FileAndFolder_GiveTheSpellingOnDisk()
	{
		using TestWorkspace workspace = TestWorkspace.CreateEmpty().WithTextFile(Path.Combine("Sub", "Inc.txt"), string.Empty);

		Assert.IsTrue(EntryNameProbe.TryGetStoredName(workspace.RootPath, "SUB", out string? folder));
		Assert.AreEqual("Sub", folder);

		Assert.IsTrue(EntryNameProbe.TryGetStoredName(workspace.PathOf("sub"), "INC.TXT", out string? file));
		Assert.AreEqual("Inc.txt", file);

		Assert.IsTrue(EntryNameProbe.TryGetStoredName(workspace.PathOf("sub"), "Inc.txt", out string? exact));
		Assert.AreEqual("Inc.txt", exact);
	}

	[TestMethod]
	[OSCondition(OperatingSystems.Windows)] // Only Windows has the probe.
	[TestCategory("IO")]
	public void TryGetStoredName_MissingEntryOrFolder_CannotTell()
	{
		using TestWorkspace workspace = TestWorkspace.CreateEmpty().WithTextFile("Inc.txt", string.Empty);

		Assert.IsFalse(EntryNameProbe.TryGetStoredName(workspace.RootPath, "Missing.txt", out string? missingEntry));
		Assert.IsNull(missingEntry);

		Assert.IsFalse(EntryNameProbe.TryGetStoredName(workspace.PathOf("missing"), "Inc.txt", out string? missingFolder));
		Assert.IsNull(missingFolder);

		Assert.IsFalse(EntryNameProbe.TryGetStoredName(workspace.PathOf("Inc.txt"), "Inc.txt", out string? folderThatIsAFile));
		Assert.IsNull(folderThatIsAFile);
	}

	[TestMethod]
	[OSCondition(OperatingSystems.Windows)] // Only Windows has the probe.
	[DataRow("*")]
	[DataRow("Inc.*")]
	[DataRow("In?.txt")]
	[DataRow("<")]
	[DataRow(">")]
	[DataRow("\"")]
	[TestCategory("IO")]
	public void TryGetStoredName_PatternCharacter_CannotTell(string segment)
	{
		using TestWorkspace workspace = TestWorkspace.CreateEmpty().WithTextFile("Inc.txt", string.Empty);
		Assert.IsFalse(EntryNameProbe.TryGetStoredName(workspace.RootPath, segment, out _));
	}

	[TestMethod]
	[OSCondition(OperatingSystems.Windows)] // Only Windows has the probe, and only a Windows volume holds short names.
	[TestCategory("IO")]
	public void TryGetStoredName_ShortName_CannotTell()
	{
		using TestWorkspace workspace = TestWorkspace.CreateEmpty().WithTextFile("A long file name.txt", string.Empty);

		string shortPath = ShortPathOf(workspace.PathOf("A long file name.txt"));

		if (shortPath.Equals(workspace.PathOf("A long file name.txt"), StringComparison.OrdinalIgnoreCase))
			Assert.Inconclusive("This volume holds no short names.");

		string shortName = Path.GetFileName(shortPath);

		// The short name must open the file, or the probe would decline it for being a missing entry, which tests nothing here.
		Assert.IsTrue(File.Exists(workspace.PathOf(shortName)), "The short name does not open the file.");
		Assert.IsFalse(EntryNameProbe.TryGetStoredName(workspace.RootPath, shortName, out _));
	}

	[TestMethod]
	[OSCondition(OperatingSystems.Windows)] // Only Windows has the probe, and only Windows can mark a folder case-sensitive this way.
	[TestCategory("IO")]
	public void TryGetStoredName_FolderThatHoldsTwoSpellings_AnswersOnlyForTheExactOne()
	{
		using var workspace = TestWorkspace.CreateCaseSensitive();

		File.WriteAllText(workspace.PathOf("Script.txt"), "upper");
		File.WriteAllText(workspace.PathOf("script.txt"), "lower");

		Assert.IsTrue(EntryNameProbe.TryGetStoredName(workspace.RootPath, "script.txt", out string? lower));
		Assert.AreEqual("script.txt", lower);

		Assert.IsTrue(EntryNameProbe.TryGetStoredName(workspace.RootPath, "Script.txt", out string? upper));
		Assert.AreEqual("Script.txt", upper);

		// NTFS looks a name up by its exact spelling in this folder, so it finds nothing for the capitals.
		// The branch for a second match is pinned through AcceptsMatch, because only a file system that folds case itself reaches it.
		Assert.IsFalse(EntryNameProbe.TryGetStoredName(workspace.RootPath, "SCRIPT.TXT", out _), "Only a listing chooses between two spellings.");
	}

	[TestMethod]
	[DataRow("Script.txt", "Script.txt", true, false, true, DisplayName = "AcceptsMatch_ExactSpelling_IsTheAnswerWithoutAskingForASecondMatch")]
	[DataRow("Script.txt", "SCRIPT.TXT", false, true, true, DisplayName = "AcceptsMatch_OtherCaseWithoutASecondMatch_IsTheAnswer")]
	[DataRow("Script.txt", "SCRIPT.TXT", true, true, false, DisplayName = "AcceptsMatch_OtherCaseWithASecondMatch_LeavesTheChoiceToAListing")]
	[DataRow("A long file name.txt", "ALONGF~1.TXT", false, false, false, DisplayName = "AcceptsMatch_NameThatIsNoCaseVariant_IsNoAnswer")]
	[TestCategory("Fast")]
	public void AcceptsMatch_GivesTheAnswerOfTheMatchesTheLookupFound(
		string stored,
		string segment,
		bool holdsSecondMatch,
		bool asksForASecondMatch,
		bool expected
	)
	{
		int asked = 0;

		bool accepted = EntryNameProbe.AcceptsMatch(
			stored,
			segment,

			() =>
			{
				asked++;
				return holdsSecondMatch;
			}
		);

		Assert.AreEqual(expected, accepted);

		Assert.AreEqual(asksForASecondMatch ? 1 : 0, asked, "Only an inexact spelling of a case variant needs the second match.");
	}

	[TestMethod]
	[OSCondition(OperatingSystems.Windows)] // Only Windows has the probe, and only a Windows path can pass MAX_PATH.
	[TestCategory("IO")]
	public void TryGetStoredName_PathPastMaxPath_ReadsThroughTheLongPathPrefix()
	{
		using var workspace = TestWorkspace.CreateEmpty();

		string folder = workspace.PathOf(Path.Combine(new string('a', 100), new string('b', 100), new string('c', 100)));

		Directory.CreateDirectory(folder);
		File.WriteAllText(Path.Combine(folder, "Inc.txt"), string.Empty);

		Assert.IsGreaterThan(260, Path.Combine(folder, "INC.TXT").Length, "The test needs a path past MAX_PATH.");

		Assert.IsTrue(EntryNameProbe.TryGetStoredName(folder, "INC.TXT", out string? name));
		Assert.AreEqual("Inc.txt", name);

		Assert.IsTrue(EntryNameProbe.TryGetStoredName(@"\\?\" + folder, "INC.TXT", out string? prefixed), "A prefixed folder is read as it is.");
		Assert.AreEqual("Inc.txt", prefixed);
	}

	[TestMethod]
	[OSCondition(OperatingSystems.Windows)] // Only a Windows volume folds case by its own table, which the probe reads.
	[TestCategory("IO")]
	public void TryGetStoredName_TwoSigmas_AnswersTheEntryWindowsOpens()
	{
		using TestWorkspace workspace = TestWorkspace.CreateEmpty().WithTwoSigmas();

		Assert.IsTrue(EntryNameProbe.TryGetStoredName(workspace.RootPath, TestWorkspace.SigmaRequest, out string? name));
		Assert.AreEqual(File.ReadAllText(workspace.PathOf(TestWorkspace.SigmaRequest)), File.ReadAllText(workspace.PathOf(name)));
	}

	[TestMethod]
	[OSCondition(OperatingSystems.Linux)] // Another platform than Windows has no probe, so the resolver lists.
	[TestCategory("IO")]
	public void TryGetStoredName_OnLinux_CannotTell()
	{
		using TestWorkspace workspace = TestWorkspace.CreateEmpty().WithTextFile("Inc.txt", string.Empty);
		Assert.IsFalse(EntryNameProbe.TryGetStoredName(workspace.RootPath, "Inc.txt", out _));
	}

	private static string ShortPathOf(string path)
	{
		char[] buffer = new char[1024];
		uint length = GetShortPathName(path, buffer, (uint)buffer.Length);

		// A failure returns 0 and a short buffer returns the size it needs, and either would leave the test without a short name.
		if (length == 0 || length >= buffer.Length)
			Assert.Inconclusive($"The file system gave no short path for a path of {path.Length} characters; GetShortPathName fails past MAX_PATH.");

		return new string(buffer, 0, (int)length);
	}

	[DllImport("kernel32.dll", EntryPoint = "GetShortPathNameW", CharSet = CharSet.Unicode, SetLastError = true)]
	private static extern uint GetShortPathName(string longPath, [Out] char[] shortPath, uint bufferLength);
}
