using System.Text;
using System.Text.Unicode;
using IrisScript.Kernel.Text;

namespace IrisScript.Kernel.Infrastructure;

/// <summary>Reads TRNG text inputs as Windows-1252 unless a Unicode byte-order mark names another encoding.</summary>
internal static class TextFileUtilities
{
	/// <summary>
	/// Reads a text file without its byte-order mark, decoded as that mark names or as Windows-1252 without one.
	/// </summary>
	/// <exception cref="IOException">
	/// The file could not be read, or it holds more than the limit of one input file.
	/// </exception>
	/// <remarks>
	/// <paramref name="encodingNote"/> is a note on a found mark, a warning naming the fix
	/// for unmarked non-ASCII UTF-8, or <see langword="null"/>.
	/// </remarks>
	internal static string ReadAllText(string path, out EncodingNote? encodingNote)
	{
		byte[] bytes = InputFileReader.ReadAllBytes(path);

		encodingNote = null;

		if (GetByteOrderMark(bytes) is ({ } encoding, int markLength, string markName, string codecName))
		{
			encodingNote = new EncodingNote(
				DiagnosticIds.ByteOrderMarkDecoded,
				$"'{Path.GetFileName(path)}' has a {markName} byte-order mark; the file will be decoded as {codecName}"
			);

			return encoding.GetString(bytes, markLength, bytes.Length - markLength);
		}

		if (!Ascii.IsValid(bytes) && Utf8.IsValid(bytes))
		{
			// VB6 reads every byte through the ANSI code page (Module1.bas:5150, 1992), as this file is read.
			encodingNote = new EncodingNote(
				DiagnosticIds.Utf8WithoutByteOrderMark,
				$"'{Path.GetFileName(path)}' looks like UTF-8 without a byte-order mark, so it is read as Windows-1252 and each character outside "
					+ "ASCII becomes several wrong ones; save the file as ANSI (Windows-1252), or as UTF-8 with a byte-order mark"
			);
		}

		return Vb6Ansi.GetString(bytes);
	}

	private static (Encoding Encoding, int MarkLength, string MarkName, string CodecName)? GetByteOrderMark(ReadOnlySpan<byte> bytes) =>
		// Each mark reads in either byte order, and the UTF-32 little-endian mark is tested before the UTF-16 one it starts with (PD-27).
		bytes switch
		{
			[0xEF, 0xBB, 0xBF, ..] => (new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: false), 3, "UTF-8", "UTF-8"),
			[0xFF, 0xFE, 0x00, 0x00, ..] => (new UTF32Encoding(bigEndian: false, byteOrderMark: false), 4, "UTF-32 (little-endian)", "UTF-32"),
			[0xFF, 0xFE, ..] => (Encoding.Unicode, 2, "UTF-16 (little-endian)", "UTF-16"),
			[0xFE, 0xFF, ..] => (Encoding.BigEndianUnicode, 2, "UTF-16 (big-endian)", "UTF-16"),
			[0x00, 0x00, 0xFE, 0xFF, ..] => (new UTF32Encoding(bigEndian: true, byteOrderMark: false), 4, "UTF-32 (big-endian)", "UTF-32"),
			_ => null,
		};
}
