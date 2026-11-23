using IrisScript.Kernel.Infrastructure;

namespace IrisScript.Kernel.Syntax;

/// <summary>
/// The header line that opens each section of <c>Script.txt</c> and of a language file, keyed by
/// <see cref="ScriptSectionType"/>.
/// </summary>
/// <remarks>
/// The parser, the <c>Script.dat</c> encoder, the language parser and the language service read these tables, so a header
/// has one spelling and one case rule for all of them.
/// </remarks>
internal static class ScriptSectionHeaders
{
	private static readonly ScriptSectionType[] s_scriptSections =
	[
		ScriptSectionType.PsxExtensions,
		ScriptSectionType.PcExtensions,
		ScriptSectionType.Language,
		ScriptSectionType.Options,
		ScriptSectionType.Title,
		ScriptSectionType.Level,
	];

	/// <summary>The classic string tables of a language file, in the order the game reads them.</summary>
	private static readonly ScriptSectionType[] s_stringTables =
	[
		ScriptSectionType.Strings,
		ScriptSectionType.PsxStrings,
		ScriptSectionType.PcStrings,
	];

	private static readonly ScriptSectionType[] s_languageSections = [.. s_stringTables, ScriptSectionType.ExtraNg];

	/// <summary>Gets the sections of a script that have a header, in the order the compiler tries them.</summary>
	internal static IReadOnlyList<ScriptSectionType> ScriptSections => s_scriptSections;

	/// <summary>Gets the sections of a language file: the classic string tables in the order the game reads them, then <c>[ExtraNG]</c>.</summary>
	internal static IReadOnlyList<ScriptSectionType> LanguageSections => s_languageSections;

	/// <summary>Gets the header of a section, such as <c>[Level]</c>.</summary>
	/// <exception cref="ArgumentOutOfRangeException">
	/// <paramref name="sectionType"/> is <see cref="ScriptSectionType.None"/>, which has no header.
	/// </exception>
	internal static string Of(ScriptSectionType sectionType)
	{
		return sectionType switch
		{
			ScriptSectionType.PsxExtensions => "[PSXExtensions]",
			ScriptSectionType.PcExtensions => "[PCExtensions]",
			ScriptSectionType.Language => "[Language]",
			ScriptSectionType.Options => "[Options]",
			ScriptSectionType.Title => "[Title]",
			ScriptSectionType.Level => "[Level]",
			ScriptSectionType.Strings => "[Strings]",
			ScriptSectionType.PsxStrings => "[PSXStrings]",
			ScriptSectionType.PcStrings => "[PCStrings]",
			ScriptSectionType.ExtraNg => "[ExtraNG]",
			_ => throw new ArgumentOutOfRangeException(nameof(sectionType), sectionType, "The section type has no header."),
		};
	}

	/// <summary>Finds the section of a script that a normalized line opens, without regard to case.</summary>
	/// <returns>The section the line is the header of; otherwise, <see cref="ScriptSectionType.None"/>.</returns>
	internal static ScriptSectionType Find(string line) => FindIn(s_scriptSections, line);

	/// <summary>Finds the section of a language file that a line opens, without regard to case.</summary>
	/// <returns>
	/// The section the line is the header of, one of the string tables or <see cref="ScriptSectionType.ExtraNg"/>; otherwise,
	/// <see cref="ScriptSectionType.None"/>.
	/// </returns>
	/// <remarks>
	/// The line matches whole, so a padded header or one that a comment follows is no header, as the compiler reads it. A
	/// caller that tolerates the padding, such as the language service, trims the line first.
	/// </remarks>
	internal static ScriptSectionType FindLanguage(string line) => FindIn(s_languageSections, line);

	/// <summary>Gets the position of a string table among the classic tables of a language file, or -1 for any other section.</summary>
	internal static int StringTableIndex(ScriptSectionType sectionType) => Array.IndexOf(s_stringTables, sectionType);

	private static ScriptSectionType FindIn(ScriptSectionType[] sections, string line)
	{
		foreach (ScriptSectionType sectionType in sections)
		{
			if (line.IgnoreCaseEquals(Of(sectionType)))
				return sectionType;
		}

		return ScriptSectionType.None;
	}
}
