namespace IrisScript.LanguageService;

/// <summary>Identifies a section by its header.</summary>
public enum ScriptSectionKind
{
	/// <summary>A bracketed header that names no section of the document's kind.</summary>
	Unknown,

	/// <summary>The <c>[Options]</c> section of a script.</summary>
	Options,

	/// <summary>The <c>[Title]</c> section of a script.</summary>
	Title,

	/// <summary>A <c>[Level]</c> section of a script.</summary>
	Level,

	/// <summary>The <c>[Language]</c> section of a script.</summary>
	Language,

	/// <summary>The <c>[PCExtensions]</c> section of a script.</summary>
	PcExtensions,

	/// <summary>The <c>[PSXExtensions]</c> section of a script.</summary>
	PsxExtensions,

	/// <summary>The <c>[Strings]</c> section of a language file.</summary>
	Strings,

	/// <summary>The <c>[PSXStrings]</c> section of a language file.</summary>
	PsxStrings,

	/// <summary>The <c>[PCStrings]</c> section of a language file.</summary>
	PcStrings,

	/// <summary>The <c>[ExtraNG]</c> section of a language file, the last one.</summary>
	ExtraNg,
}
