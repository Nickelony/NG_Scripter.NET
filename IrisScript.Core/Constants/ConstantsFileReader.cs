using IrisScript.Kernel.Diagnostics;
using IrisScript.Kernel.Infrastructure;

namespace IrisScript.Constants;

/// <summary>Reads a constants file as a compile does, for the project environment and for the reference data alike.</summary>
/// <remarks>
/// The path checks and their messages are the compiler's own, so a diagnostic carries the code and the wording that a
/// compile gives, and a file that does not exist is never read, which keeps a device name such as <c>CON</c> from
/// blocking.
/// </remarks>
internal static class ConstantsFileReader
{
	/// <summary>Reads the constants file that an option names, resolving its path with no kept state.</summary>
	/// <param name="written">The path as the options write it.</param>
	/// <param name="overlay">The in-memory files a host supplies, or <see langword="null"/> for the disk alone.</param>
	/// <param name="diagnostics">The sink that receives the findings.</param>
	/// <returns>The file, with no lines after a diagnostic, and whether its lines were read.</returns>
	internal static ConstantsFileRead Read(string written, VirtualFileSystem? overlay, DiagnosticSink diagnostics) =>
		Read(written, resolved: string.IsNullOrWhiteSpace(written) ? string.Empty : PathResolver.Uncached.ResolveFullPath(written), overlay, diagnostics);

	/// <summary>Reads the constants file that an option names, at its resolved path.</summary>
	/// <param name="written">The path as the options write it, which the option check reads.</param>
	/// <param name="resolved">The resolved path, which names the file in later diagnostics.</param>
	/// <param name="overlay">The in-memory files a host supplies, or <see langword="null"/> for the disk alone.</param>
	/// <param name="diagnostics">The sink that receives the findings.</param>
	/// <returns>The file, with no lines after a diagnostic, and whether its lines were read.</returns>
	internal static ConstantsFileRead Read(string written, string resolved, VirtualFileSystem? overlay, DiagnosticSink diagnostics)
	{
		if (IrisScriptCompilerOptions.CheckConstantsFile(written, overlay) is { } finding)
		{
			diagnostics.Report(finding);
			return new ConstantsFileRead(new ConstantsFile { FilePath = resolved, Lines = [] }, Loaded: false);
		}

		try
		{
			return new ConstantsFileRead(ConstantsFile.Load(resolved, diagnostics, overlay), Loaded: true);
		}
		catch (Exception ex) when (ex.IsFileAccessFault() || ex is ArgumentException or NotSupportedException)
		{
			ConstantsFile.ReportUnreadable(resolved, ex, diagnostics);
			return new ConstantsFileRead(new ConstantsFile { FilePath = resolved, Lines = [] }, Loaded: false);
		}
	}

	/// <summary>The constants file that a read gave, and whether its lines were read.</summary>
	/// <param name="File">The file, whose lines are empty when the read failed.</param>
	/// <param name="Loaded"><see langword="true"/> when the lines were read.</param>
	internal readonly record struct ConstantsFileRead(ConstantsFile File, bool Loaded);
}
