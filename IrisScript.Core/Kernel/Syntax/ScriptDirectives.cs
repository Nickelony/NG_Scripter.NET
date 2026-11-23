using System.Collections.Immutable;

namespace IrisScript.Kernel.Syntax;

/// <summary>
/// The directives of <c>Script.txt</c>: their names, the word a line opens with and whether a line only starts like one.
/// </summary>
/// <remarks>
/// This is the one list of directives, which the parser, the define scan, the plugin registry and the language service read.
/// A directive word ends at a space, a tab or a <c>"</c>, so <c>#INCLUDEX</c> is no directive but starts like one. VB6 ends the word at a
/// space only (<c>Module1.bas:4966-4974</c>, <c>5001</c>, <c>13658</c>), so the quote is an extension (PD-37).
/// </remarks>
internal static class ScriptDirectives
{
	/// <summary>The directive that defines a constant, or names a plugin, given with its <c>#</c>.</summary>
	internal const string Define = "#DEFINE";

	/// <summary>The directive that the compiler skips, given with its <c>#</c>.</summary>
	internal const string FirstId = "#FIRST_ID";

	/// <summary>The directive that reads another file in place, given with its <c>#</c>.</summary>
	internal const string Include = "#INCLUDE";

	/// <summary>Gets the names of the directives, each given with its <c>#</c>, in the order that a line is tried against them.</summary>
	internal static ImmutableArray<string> Names { get; } = [Define, FirstId, Include];

	/// <summary>Gets the name of a directive, given with its <c>#</c>.</summary>
	/// <exception cref="ArgumentOutOfRangeException"><paramref name="directive"/> is <see cref="ScriptDirective.None"/>.</exception>
	internal static string NameOf(ScriptDirective directive)
	{
		return directive switch
		{
			ScriptDirective.Define => Define,
			ScriptDirective.FirstId => FirstId,
			ScriptDirective.Include => Include,
			_ => throw new ArgumentOutOfRangeException(nameof(directive), directive, "No directive has this name."),
		};
	}

	/// <summary>Gets the first word of a line, which ends at a space, a tab or a double quote.</summary>
	internal static ReadOnlySpan<char> WordOf(ReadOnlySpan<char> line)
	{
		int end = line.IndexOfAny(' ', '\t', '"');
		return end < 0 ? line : line[..end];
	}

	/// <summary>Reads the directive that the first word of a line names, in any case.</summary>
	/// <returns>The directive, or <see cref="ScriptDirective.None"/> when the first word is none of them.</returns>
	internal static ScriptDirective Read(ReadOnlySpan<char> line)
	{
		ReadOnlySpan<char> word = WordOf(line);

		if (word.Equals(Define, StringComparison.OrdinalIgnoreCase))
			return ScriptDirective.Define;

		if (word.Equals(FirstId, StringComparison.OrdinalIgnoreCase))
			return ScriptDirective.FirstId;

		return word.Equals(Include, StringComparison.OrdinalIgnoreCase) ? ScriptDirective.Include : ScriptDirective.None;
	}

	/// <summary>Tells whether the first word of a line is a given directive, in any case.</summary>
	internal static bool Is(ReadOnlySpan<char> line, ScriptDirective directive) => directive != ScriptDirective.None && Read(line) == directive;

	/// <summary>
	/// Finds the directive whose name a line starts with, even when the word goes on, such as <c>#INCLUDEX</c>, or gives
	/// <see langword="null"/> for a line that starts like none.
	/// </summary>
	internal static string? NameStartedBy(string line)
	{
		foreach (string name in Names)
		{
			if (line.StartsWith(name, StringComparison.OrdinalIgnoreCase))
				return name;
		}

		return null;
	}
}
