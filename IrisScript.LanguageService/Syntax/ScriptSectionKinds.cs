using IrisScript.Kernel.Syntax;

namespace IrisScript.LanguageService.Syntax;

/// <summary>Maps the compiler's section type, the one enum of the sections, to the public <see cref="ScriptSectionKind"/>.</summary>
/// <remarks>
/// This is the one place that names both enums. A header that names no section maps to
/// <see cref="ScriptSectionKind.Unknown"/>, and a test holds the two enums to the same names.
/// </remarks>
internal static class ScriptSectionKinds
{
	/// <summary>Maps a section kind back to the compiler's section type, which names the commands the section takes.</summary>
	/// <returns>The type, or <see cref="ScriptSectionType.None"/> for a kind that names no section of a script.</returns>
	internal static ScriptSectionType To(ScriptSectionKind kind)
	{
		return kind switch
		{
			ScriptSectionKind.Options => ScriptSectionType.Options,
			ScriptSectionKind.Title => ScriptSectionType.Title,
			ScriptSectionKind.Level => ScriptSectionType.Level,
			ScriptSectionKind.Language => ScriptSectionType.Language,
			ScriptSectionKind.PcExtensions => ScriptSectionType.PcExtensions,
			ScriptSectionKind.PsxExtensions => ScriptSectionType.PsxExtensions,
			ScriptSectionKind.Strings => ScriptSectionType.Strings,
			ScriptSectionKind.PsxStrings => ScriptSectionType.PsxStrings,
			ScriptSectionKind.PcStrings => ScriptSectionType.PcStrings,
			ScriptSectionKind.ExtraNg => ScriptSectionType.ExtraNg,
			_ => ScriptSectionType.None,
		};
	}

	internal static ScriptSectionKind From(ScriptSectionType type)
	{
		return type switch
		{
			ScriptSectionType.Options => ScriptSectionKind.Options,
			ScriptSectionType.Title => ScriptSectionKind.Title,
			ScriptSectionType.Level => ScriptSectionKind.Level,
			ScriptSectionType.Language => ScriptSectionKind.Language,
			ScriptSectionType.PcExtensions => ScriptSectionKind.PcExtensions,
			ScriptSectionType.PsxExtensions => ScriptSectionKind.PsxExtensions,
			ScriptSectionType.Strings => ScriptSectionKind.Strings,
			ScriptSectionType.PsxStrings => ScriptSectionKind.PsxStrings,
			ScriptSectionType.PcStrings => ScriptSectionKind.PcStrings,
			ScriptSectionType.ExtraNg => ScriptSectionKind.ExtraNg,
			_ => ScriptSectionKind.Unknown,
		};
	}
}
