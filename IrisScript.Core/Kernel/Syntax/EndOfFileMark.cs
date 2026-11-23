namespace IrisScript.Kernel.Syntax;

/// <summary>
/// Cuts a script, an include or a language file at its first Ctrl-Z, which VB6's <c>Line Input</c> reads as the end of the file.
/// </summary>
/// <remarks>
/// Only <c>script.txt</c>, its includes and the language files are cut this way; <c>Objects.h</c> and <c>@file</c> texts keep the
/// byte. The compiler cuts what it reads, and so does the project walk of the language service, which reads the files of a project
/// from disk or from an overlay. <c>IrisScriptDocument.Parse</c> takes the text an editor holds and never cuts it, so a Ctrl-Z is
/// text there.
/// </remarks>
internal static class EndOfFileMark
{
	/// <summary>The error for text after a Ctrl-Z, which <see cref="TryCut"/> rejects.</summary>
	internal const string TextAfterError =
		"Text after a Ctrl-Z byte would be dropped, because the Ctrl-Z ends the file; remove the Ctrl-Z byte";

	/// <summary>Cuts text at its first Ctrl-Z.</summary>
	/// <param name="text">The text a file holds.</param>
	/// <param name="content">The text before the mark, or all of it when it has none.</param>
	/// <param name="markLineNumber">The 1-based line of the mark, or 0 when the text has none.</param>
	/// <returns><see langword="false"/> when anything but white space follows the mark, which the cut would drop.</returns>
	internal static bool TryCut(string text, out string content, out int markLineNumber)
	{
		int markIndex = text.IndexOf('\u001A');

		if (markIndex < 0)
		{
			content = text;
			markLineNumber = 0;

			return true;
		}

		content = text[..markIndex];
		markLineNumber = 0;

		foreach (Range line in SourceLines.Ranges(content))
			markLineNumber++;

		// A terminator at the end of the text before the mark, or no text at all, leaves the mark at the start of a line of its own.
		if (content.Length == 0 || content[^1] is '\r' or '\n')
			markLineNumber++;

		return string.IsNullOrWhiteSpace(text[(markIndex + 1)..]);
	}
}
