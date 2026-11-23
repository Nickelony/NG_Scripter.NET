using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32.SafeHandles;

namespace IrisScript.Kernel.Infrastructure;

/// <summary>Reads the stored spelling of one folder entry on Windows without listing its folder.</summary>
/// <remarks>
/// A listing reads every entry of the folder, so its cost grows with the folder, while the probe asks
/// the file system for the one name, which is the entry Windows opens. The file system folds case by its own table,
/// so for a few characters, such as the two Greek sigmas, a listing that folds as <c>OrdinalIgnoreCase</c>
/// could choose another spelling, and the probe's answer wins.
/// </remarks>
internal static class EntryNameProbe
{
	private const int FindExInfoBasic = 1;
	private const int FindExSearchNameMatch = 0;
	private const int MaxPath = 260;

	/// <summary>Holds the pattern characters of FindFirstFile, which would match more than the segment.</summary>
	private static readonly char[] s_patternCharacters = ['*', '?', '<', '>', '"'];

	/// <summary>
	/// Gets the spelling the file system stores for the entry of a folder,
	/// or <see langword="false"/> when it cannot tell.
	/// </summary>
	/// <remarks>
	/// The probe cannot tell on another platform, for a segment that holds a pattern character,
	/// for a missing or unreadable entry, for a match that is no case variant of the segment (such as a short name),
	/// or when the folder holds a second case variant (<see cref="AcceptsMatch"/>). A path of <c>MAX_PATH</c>
	/// characters or more is read through the <c>\\?\</c> prefix.
	/// </remarks>
	internal static bool TryGetStoredName(string parent, string segment, [NotNullWhen(true)] out string? name)
	{
		name = null;

		if (!OperatingSystem.IsWindows() || segment.AsSpan().IndexOfAny(s_patternCharacters) >= 0)
			return false;

		return TryFind(WithLongPathPrefix(Path.Join(parent, segment)), segment, out name);
	}

	/// <summary>Tells whether the one entry a lookup found is the answer for a segment.</summary>
	/// <remarks>
	/// A test seam: a second case variant comes only from a file
	/// system that folds case itself, such as a remote one, which a test cannot create locally. An exact spelling
	/// is the answer as <see cref="PathUtilities.ChooseEntry"/> chooses it.
	/// </remarks>
	internal static bool AcceptsMatch(string stored, string segment, Func<bool> holdsSecondMatch)
	{
		if (!stored.Equals(segment, StringComparison.OrdinalIgnoreCase))
			return false;

		// A second match means a case-sensitive folder holds two spellings, so only a listing can choose between them.
		return stored.Equals(segment, StringComparison.Ordinal) || !holdsSecondMatch();
	}

	private static string WithLongPathPrefix(string path)
	{
		if (path.Length < MaxPath || path.StartsWith(@"\\?\", StringComparison.Ordinal) || path.StartsWith(@"\\.\", StringComparison.Ordinal))
			return path;

		string normalized = path.Replace('/', '\\');

		return normalized.StartsWith(@"\\", StringComparison.Ordinal) ? @"\\?\UNC\" + normalized[2..] : @"\\?\" + normalized;
	}

	[SupportedOSPlatform("windows")]
	private static bool TryFind(string path, string segment, [NotNullWhen(true)] out string? name)
	{
		name = null;

		using SafeFindHandle handle = FindFirstFileEx(
			fileName: path,
			infoLevel: FindExInfoBasic,
			findData: out FindData data,
			searchOp: FindExSearchNameMatch,
			searchFilter: IntPtr.Zero,
			additionalFlags: 0
		);

		if (handle.IsInvalid || !AcceptsMatch(data.FileName, segment, () => FindNextFile(handle, out _)))
			return false;

		name = data.FileName;

		return true;
	}

	[DllImport("kernel32.dll", EntryPoint = "FindFirstFileExW", CharSet = CharSet.Unicode)]
	private static extern SafeFindHandle FindFirstFileEx(
		string fileName,
		int infoLevel,
		out FindData findData,
		int searchOp,
		IntPtr searchFilter,
		int additionalFlags
	);

	[DllImport("kernel32.dll", EntryPoint = "FindNextFileW", CharSet = CharSet.Unicode)]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool FindNextFile(SafeFindHandle findFile, out FindData findData);

	[DllImport("kernel32.dll")]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool FindClose(IntPtr findFile);

	/// <summary>Mirrors WIN32_FIND_DATAW, whose FILETIME fields are 4-byte aligned.</summary>
	[StructLayout(LayoutKind.Sequential, Pack = 4, CharSet = CharSet.Unicode)]
	private struct FindData
	{
		public uint FileAttributes;

		public long CreationTime;
		public long LastAccessTime;
		public long LastWriteTime;

		public uint FileSizeHigh;
		public uint FileSizeLow;
		public uint Reserved0;
		public uint Reserved1;

		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
		public string FileName;

		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 14)]
		public string AlternateFileName;
	}

	private sealed class SafeFindHandle : SafeHandleMinusOneIsInvalid
	{
		public SafeFindHandle()
			: base(ownsHandle: true) { }

		protected override bool ReleaseHandle() => FindClose(handle);
	}
}
