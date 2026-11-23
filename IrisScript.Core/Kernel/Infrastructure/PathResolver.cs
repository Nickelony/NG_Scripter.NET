using System.IO.Enumeration;

namespace IrisScript.Kernel.Infrastructure;

/// <summary>
/// Resolves paths to their on-disk casing, and keeps what it reads unless it was created to keep nothing.
/// </summary>
/// <remarks>
/// On Windows an entry is read by name without a listing (<see cref="EntryNameProbe"/>), so an existing entry costs
/// one lookup however large its folder is, while a missing name, or an inexact spelling in a case-sensitive folder,
/// lists the folder. A resolver that keeps its answers remembers each listing and each (folder, name) answer, so a name
/// resolved before a file was created keeps its earlier answer. Use one only for a phase that writes no file;
/// it is not safe to share between threads.
/// </remarks>
internal sealed class PathResolver
{
	private static readonly EnumerationOptions s_entryOptions = new() { AttributesToSkip = 0, IgnoreInaccessible = true };

	private readonly Dictionary<string, string[]?>? _listings;
	private readonly Dictionary<(string Parent, string Segment), string>? _answers;
	private readonly bool _probeEntries;

	private int _listingCount;

	/// <summary>Initializes a resolver that lists each folder at most once and keeps each answer.</summary>
	internal PathResolver()
		: this(cacheListings: true, probeEntries: true) { }

	private PathResolver(bool cacheListings, bool probeEntries)
	{
		_listings = cacheListings ? new Dictionary<string, string[]?>(StringComparer.Ordinal) : null;
		_answers = cacheListings ? [] : null;
		_probeEntries = probeEntries;
	}

	/// <summary>Gets the resolver that keeps nothing, so it sees every change on disk and is safe to share.</summary>
	/// <remarks>
	/// Publication, which writes files, and the option helpers resolve through it.
	/// </remarks>
	internal static PathResolver Uncached { get; } = CreateUncached();

	/// <summary>
	/// Creates a resolver that keeps nothing, like <see cref="Uncached"/>, with a listing count of its own.
	/// </summary>
	/// <remarks>
	/// A test seam: the shared <see cref="Uncached"/> counts the listings of every thread.
	/// </remarks>
	internal static PathResolver CreateUncached() => new(cacheListings: false, probeEntries: true);

	/// <summary>
	/// Creates a resolver that always reads a listing, which is how it resolves where the entry probe cannot tell.
	/// </summary>
	/// <remarks>
	/// A test seam: the tests resolve through it to pin the listing path on Windows, where the probe
	/// would answer first.
	/// </remarks>
	internal static PathResolver ForListings(bool cacheListings) => new(cacheListings, probeEntries: false);

	/// <summary>Gets the number of folder listings this resolver has read.</summary>
	/// <remarks>
	/// A test seam: the tests read it to show that an entry is read without a listing and that a folder is listed once.
	/// </remarks>
	internal int ListingCount => Volatile.Read(ref _listingCount);

	/// <summary>
	/// Resolves a full path with each segment in its on-disk casing, so mixed-case paths work on case-sensitive
	/// file systems.
	/// </summary>
	/// <remarks>
	/// A segment that does not exist, such as an output file about to be created, keeps its input casing,
	/// and resolution continues below it.
	/// </remarks>
	internal string ResolveFullPath(string path)
	{
		if (PathUtilities.FullPathOrNull(path) is not { } fullPath)
			return path;

		string root = Path.GetPathRoot(fullPath) ?? string.Empty;

		if (root.Length == 0)
			return fullPath;

		string current = root;

		string[] segments = fullPath[root.Length..]
			.Split([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar], StringSplitOptions.RemoveEmptyEntries);

		foreach (string segment in segments)
			current = ResolveEntry(current, segment);

		return current;
	}

	/// <summary>
	/// Resolves a Windows-style script path in a folder, the current one when empty,
	/// as <see cref="ResolveFullPath"/> does.
	/// </summary>
	/// <remarks>
	/// The backslashes of any script path separate folders even on Unix, unlike those in the folder's names;
	/// a path rooted as written ignores it.
	/// </remarks>
	internal string ResolveScriptPath(string folder, string scriptPath)
	{
		string hostPath = scriptPath.Replace('\\', Path.DirectorySeparatorChar);
		return ResolveFullPath(Path.IsPathRooted(scriptPath) ? hostPath : Path.Join(folder, hostPath));
	}

	/// <summary>
	/// Resolves a file or folder name inside a folder whose path is already resolved, reading the name
	/// in that folder alone.
	/// </summary>
	/// <remarks>
	/// A name no entry matches keeps its casing, as <see cref="ResolveFullPath"/> keeps a missing segment's.
	/// </remarks>
	internal string ResolveEntry(string parent, string segment)
	{
		if (_answers is null)
			return ReadEntry(parent, segment);

		if (!_answers.TryGetValue((parent, segment), out string? answer))
		{
			answer = ReadEntry(parent, segment);
			_answers.Add((parent, segment), answer);
		}

		return answer;
	}

	/// <summary>
	/// Reads a name from the file system, by the entry probe where it can tell and by a listing otherwise.
	/// </summary>
	/// <remarks>
	/// A successful probe answers even for a folder that was listed earlier, so the answer never depends on the order
	/// of lookups.
	/// </remarks>
	private string ReadEntry(string parent, string segment)
	{
		if (_probeEntries && EntryNameProbe.TryGetStoredName(parent, segment, out string? storedName))
			return Path.Combine(parent, storedName);

		string[]? names = NamesIn(parent, segment);

		if (names is not null && PathUtilities.ChooseEntry(names, segment) is { } name)
			return Path.Combine(parent, name);

		return Path.Combine(parent, segment);
	}

	/// <summary>
	/// Gets the names in a folder that can match a segment, or <see langword="null"/> when the folder cannot be listed.
	/// </summary>
	/// <remarks>
	/// A resolver that keeps listings reads every name of the folder once, and remembers a folder it could not list.
	/// </remarks>
	private string[]? NamesIn(string parent, string segment)
	{
		if (_listings is null)
		{
			Interlocked.Increment(ref _listingCount);
			return ListNames(parent, segment);
		}

		if (!_listings.TryGetValue(parent, out string[]? names))
		{
			names = ListNames(parent, segment: null);
			_listings.Add(parent, names);
			Interlocked.Increment(ref _listingCount);
		}

		return names;
	}

	private static string[]? ListNames(string parent, string? segment)
	{
		try
		{
			// The name is compared literally, so a segment holding '*' or '?', legal on Unix, matches only itself.
			var entries = new FileSystemEnumerable<string>(parent, (ref FileSystemEntry entry) => entry.FileName.ToString(), s_entryOptions)
			{
				ShouldIncludePredicate = (ref FileSystemEntry entry) =>
					segment is null || entry.FileName.Equals(segment, StringComparison.OrdinalIgnoreCase),
			};

			return [.. entries];
		}
		catch (Exception ex) when (ex.IsFileAccessFault() || ex is ArgumentException)
		{
			// Parent is missing or inaccessible - the caller keeps the requested casing.
			return null;
		}
	}
}
