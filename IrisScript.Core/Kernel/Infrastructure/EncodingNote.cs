namespace IrisScript.Kernel.Infrastructure;

/// <summary>A note on how a text file was decoded, which the run reports as a warning.</summary>
/// <param name="Code">The <see cref="DiagnosticIds"/> constant that names the note.</param>
/// <param name="Message">The full text of the note.</param>
internal readonly record struct EncodingNote(string Code, string Message);
