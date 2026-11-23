using System.Collections.Immutable;
using System.IO.Enumeration;
using IrisScript.Kernel.Infrastructure;

namespace IrisScript.Project;

/// <summary>
/// Records the state of the inputs an environment reads, so a later request tells whether it may reuse the environment.
/// </summary>
/// <remarks>
/// A file on disk is known by its size and its last write time, and a file of the overlay by its text; a path compares
/// without regard to case. The plugin scripts count as one input with each script that discovery would find. A path that
/// is blank or does not normalize stamps as missing, and an unreadable file or folder as unreadable, so taking a stamp
/// never throws and a file that becomes readable again changes the stamp. The limits are in the language service guide.
/// </remarks>
internal sealed class EnvironmentStamp : IEquatable<EnvironmentStamp>
{
	private const string PluginScriptPattern = "Plugin*.script";

	/// <summary>The length that stamps a file or folder that does not exist.</summary>
	private const long Missing = -1;

	/// <summary>The length that stamps a file or folder that exists but cannot be read.</summary>
	private const long Unreadable = -2;

	private readonly ImmutableArray<FileStamp> _files;

	private EnvironmentStamp(ImmutableArray<FileStamp> files, EnvironmentInputs inputs)
	{
		_files = files;
		Inputs = inputs;
	}

	/// <summary>Gets the resolved paths of the inputs that this stamp took.</summary>
	internal EnvironmentInputs Inputs { get; }

	/// <summary>
	/// Takes the stamp of the constants file, <c>Objects.h</c> and the plugin scripts of a project's options.
	/// </summary>
	/// <param name="options">The options of the project.</param>
	/// <param name="overlay">The in-memory files a host supplies, or <see langword="null"/> for the disk alone.</param>
	/// <param name="known">
	/// The resolved paths of an earlier stamp of the same options, which spare the probes of a resolution; they are resolved
	/// again when an input reads as missing, where a file of another case may have appeared.
	/// </param>
	internal static EnvironmentStamp Take(IrisScriptCompilerOptions options, VirtualFileSystem? overlay, EnvironmentInputs? known = null)
	{
		EnvironmentInputs inputs = known ?? EnvironmentInputs.Resolve(options, overlay: overlay);
		EnvironmentStamp stamp = Build(overlay, inputs);

		if (known is not null && stamp.ReadsAsMissing(overlay))
			stamp = Build(overlay, EnvironmentInputs.Resolve(options, overlay: overlay));

		return stamp;
	}

	private static EnvironmentStamp Build(VirtualFileSystem? overlay, EnvironmentInputs inputs)
	{
		ImmutableArray<FileStamp>.Builder files = ImmutableArray.CreateBuilder<FileStamp>();

		files.Add(StampOf(inputs.ConstantsFile, overlay));
		files.Add(StampOf(inputs.ObjectsH, overlay));

		// The engine folder's file is stamped on its own, because the file that is read may be the default: the engine file that
		// appears while the default is read changes this stamp, and the default itself is stamped as the file that is read.
		files.Add(StampOf(inputs.EngineObjectsH, overlay));

		if (inputs.PluginFolder.Length > 0)
			files.AddRange(PluginScripts(inputs.PluginFolder, overlay));

		return new EnvironmentStamp(files.ToImmutable(), inputs);
	}

	/// <summary>Tells whether the constants file, <c>Objects.h</c> or the plugin folder that the options name is missing.</summary>
	/// <remarks>
	/// The engine <c>Objects.h</c> is known missing while the default header is read, which is the normal state of a project that
	/// ships none, so it does not count: only its appearance changes the stamp, and the next load resolves the paths again. When
	/// no default is read, the file that is read is the engine's, and a missing one counts.
	/// </remarks>
	private bool ReadsAsMissing(VirtualFileSystem? overlay) =>
		_files[0].Length == Missing
		|| (Inputs.ObjectsH.Length > 0 && _files[1].Length == Missing)
		|| (Inputs.PluginFolder.Length > 0 && !VirtualFileSystem.DirectoryExists(Inputs.PluginFolder, overlay));

	public bool Equals(EnvironmentStamp? other) => other is not null && _files.SequenceEqual(other._files);

	public override bool Equals(object? obj) => Equals(obj as EnvironmentStamp);

	public override int GetHashCode() => _files.Length;

	private static FileStamp StampOf(string path, VirtualFileSystem? overlay)
	{
		if (path.Length == 0)
			return new FileStamp(path, Missing, default, null);

		if (overlay is not null && overlay.TryGetFile(path, out string? text))
			return new FileStamp(path, text.Length, default, text);

		try
		{
			var file = new FileInfo(path);
			return file.Exists ? new FileStamp(path, file.Length, file.LastWriteTimeUtc, null) : new FileStamp(path, Missing, default, null);
		}
		catch (Exception ex) when (ex.IsFileAccessFault() || ex is ArgumentException or NotSupportedException)
		{
			// A file that vanishes between the check and the read, or that a lock or a permission hides, is a state of its own.
			return new FileStamp(path, Unreadable, default, null);
		}
	}

	/// <summary>
	/// Stamps the plugin scripts of a folder and its immediate subfolders, on disk and in the overlay, in one order.
	/// </summary>
	/// <remarks>
	/// A folder that cannot be listed stamps as unreadable, where the compiler's discovery warns and reads no script of it.
	/// </remarks>
	private static IEnumerable<FileStamp> PluginScripts(string folder, VirtualFileSystem? overlay)
	{
		var scripts = new List<string>();
		var unreadable = new List<string>();

		List<string> folders = [folder];

		try
		{
			folders.AddRange(Subfolders(folder, overlay));
		}
		catch (Exception ex) when (ex.IsFileAccessFault())
		{
			unreadable.Add(folder);
		}

		foreach (string path in folders)
		{
			try
			{
				scripts.AddRange(ScriptsIn(path, overlay));
			}
			catch (Exception ex) when (ex.IsFileAccessFault())
			{
				unreadable.Add(path);
			}
		}

		return scripts
			.Select(script => StampOf(script, overlay))
			.Concat(unreadable.Select(path => new FileStamp(path, Unreadable, default, null)))
			.DistinctBy(stamp => stamp.Path, StringComparer.OrdinalIgnoreCase)
			.Order(StampOrder.Instance);
	}

	private static IEnumerable<string> Subfolders(string folder, VirtualFileSystem? overlay)
	{
		IEnumerable<string> onDisk = Directory.Exists(folder) ? Directory.EnumerateDirectories(folder) : [];
		return (overlay?.EnumerateDirectories(folder) ?? []).Concat(onDisk);
	}

	private static List<string> ScriptsIn(string folder, VirtualFileSystem? overlay)
	{
		IEnumerable<string> inOverlay = (overlay?.EnumerateFiles(folder) ?? []).Where(path =>
			FileSystemName.MatchesSimpleExpression(PluginScriptPattern, Path.GetFileName(path), ignoreCase: true)
		);

		return [.. inOverlay.Concat(PathUtilities.EnumerateFilesInsensitive(folder, PluginScriptPattern))];
	}

	/// <summary>The state of one input: its path, its size, its last write time and, for an overlay file, its text.</summary>
	private readonly record struct FileStamp(string Path, long Length, DateTime Written, string? Text) : IEquatable<FileStamp>
	{
		public bool Equals(FileStamp other)
		{
			return string.Equals(Path, other.Path, StringComparison.OrdinalIgnoreCase)
				&& Length == other.Length
				&& Written == other.Written
				&& string.Equals(Text, other.Text, StringComparison.Ordinal);
		}

		public override int GetHashCode() => StringComparer.OrdinalIgnoreCase.GetHashCode(Path);
	}

	private sealed class StampOrder : IComparer<FileStamp>
	{
		internal static StampOrder Instance { get; } = new();

		public int Compare(FileStamp left, FileStamp right) => StringComparer.OrdinalIgnoreCase.Compare(left.Path, right.Path);
	}
}
