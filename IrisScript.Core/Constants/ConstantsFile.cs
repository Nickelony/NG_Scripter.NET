using IrisScript.Kernel.Diagnostics;
using IrisScript.Kernel.Infrastructure;
using IrisScript.Kernel.Runtime;
using IrisScript.Kernel.Syntax;

namespace IrisScript.Constants;

/// <summary>The content of a <c>scripter_constants.txt</c> file: its path and raw lines.</summary>
/// <remarks>
/// The run loads it once and shares it between the NG command definitions and the global constants, so both always see
/// the same content.
/// </remarks>
internal sealed record ConstantsFile
{
	/// <summary>Gets the full path of the constants file that was loaded.</summary>
	internal required string FilePath { get; init; }

	/// <summary>Gets the lines of the file as read, in order and split at each CRLF, LF or CR.</summary>
	internal required IReadOnlyList<string> Lines { get; init; }

	/// <summary>
	/// Loads a constants file from an overlay, or from disk
	/// when the overlay lacks it, and warns about its encoding note.
	/// </summary>
	/// <exception cref="IOException">The file is missing or could not be read.</exception>
	/// <exception cref="UnauthorizedAccessException">The file may not be read.</exception>
	internal static ConstantsFile Load(string filePath, DiagnosticSink diagnostics, VirtualFileSystem? overlay = null)
	{
		string[] lines = SourceLines.Split(TextInputReader.ReadAllText(filePath, overlay, diagnostics));
		return new ConstantsFile { FilePath = filePath, Lines = lines };
	}

	/// <summary>Reports that the constants file could not be read, in the one wording of a compile and of the language service.</summary>
	/// <param name="filePath">The full path of the file, which names it in the diagnostic.</param>
	/// <param name="exception">The exception that the read threw, kept as evidence.</param>
	/// <param name="diagnostics">The sink that receives the error.</param>
	internal static void ReportUnreadable(string filePath, Exception exception, DiagnosticSink diagnostics) =>
		diagnostics.Error(
			DiagnosticIds.ConstantsFileUnreadable,
			$"Cannot read the constants file: {exception.Reason()}",
			SourceLocation.InFile(filePath),
			exception
		);
}
