namespace IrisScript.Kernel.Syntax;

/// <summary>
/// Splits text into lines as <see cref="File.ReadAllLines(string)"/> does, so a trailing terminator adds no line: the one
/// rule of every reader of a script, an include, a language file and the files that a compile reads beside them.
/// </summary>
/// <remarks>
/// CRLF, LF and CR each end a line, and every text input, from disk or a host's overlay, splits here, so both give the same
/// lines. <see cref="Ranges"/> finds the lines without copying the text, which an editor needs on every key, and
/// <see cref="Split"/> gives the lines as an array.
/// </remarks>
internal static class SourceLines
{
	/// <summary>Finds the lines of a text as ranges of it, in order, without copying any of them.</summary>
	internal static LineRanges Ranges(string text) => new(text);

	/// <summary>Splits a text into its lines.</summary>
	internal static string[] Split(string text)
	{
		var lines = new List<string>();

		foreach (Range range in Ranges(text))
			lines.Add(text[range]);

		return [.. lines];
	}

	/// <summary>The ranges of the lines of a text, which a <see langword="foreach"/> reads in order.</summary>
	internal readonly struct LineRanges(string text)
	{
		/// <summary>Gets the enumerator of the ranges.</summary>
		public Enumerator GetEnumerator() => new(text);
	}

	/// <summary>Walks the lines of a text, a line ending at CRLF, LF or CR, with no line after a final terminator.</summary>
	internal struct Enumerator(string text)
	{
		private int _next;

		/// <summary>Gets the range of the line that the last <see cref="MoveNext"/> found, without its terminator.</summary>
		public Range Current { get; private set; }

		/// <summary>Finds the next line, or tells that the text holds no more.</summary>
		public bool MoveNext()
		{
			if (_next >= text.Length)
				return false;

			int start = _next;
			int terminator = text.AsSpan(start).IndexOfAny('\r', '\n');

			if (terminator < 0)
			{
				Current = start..text.Length;
				_next = text.Length;

				return true;
			}

			int end = start + terminator;

			Current = start..end;

			// A CRLF ends the line as one terminator.
			_next = text[end] == '\r' && end + 1 < text.Length && text[end + 1] == '\n' ? end + 2 : end + 1;

			return true;
		}
	}
}
