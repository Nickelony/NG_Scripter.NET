namespace IrisScript.Kernel.Syntax;

/// <summary>Identifies the kind of a section of <c>Script.txt</c> or of a language file.</summary>
/// <remarks>
/// The sections of the two kinds of file share one enum and one table of headers, <see cref="ScriptSectionHeaders"/>, so the
/// compiler and the language service name a header one way. The language service has a public mirror of this enum, which
/// maps from it in one place.
/// </remarks>
internal enum ScriptSectionType
{
	/// <summary>No section yet: lines before the first recognized section header.</summary>
	None,

	/// <summary>The <c>[PSXExtensions]</c> section.</summary>
	PsxExtensions,

	/// <summary>The <c>[PCExtensions]</c> section.</summary>
	PcExtensions,

	/// <summary>The <c>[Language]</c> section.</summary>
	Language,

	/// <summary>The <c>[Options]</c> section.</summary>
	Options,

	/// <summary>The <c>[Title]</c> section.</summary>
	Title,

	/// <summary>A <c>[Level]</c> section.</summary>
	Level,

	/// <summary>The <c>[Strings]</c> section of a language file.</summary>
	Strings,

	/// <summary>The <c>[PSXStrings]</c> section of a language file.</summary>
	PsxStrings,

	/// <summary>The <c>[PCStrings]</c> section of a language file.</summary>
	PcStrings,

	/// <summary>The <c>[ExtraNG]</c> section of a language file, the last one.</summary>
	ExtraNg,
}
