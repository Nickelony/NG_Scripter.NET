namespace IrisScript.Ng;

/// <summary>Names why an NG command definition is not admitted to a section.</summary>
internal enum NgSectionFault
{
	/// <summary>The section admits the command.</summary>
	None,

	/// <summary>The definition is the word form of <c>TriggerGroup=</c>, which the port names apart and no script writes.</summary>
	WordForm,

	/// <summary>The command belongs in <c>[Options]</c> alone, and the section is another.</summary>
	OptionsOnly,

	/// <summary>The command belongs in <c>[Title]</c> alone, and the section is another.</summary>
	TitleOnly,

	/// <summary>The command belongs in <c>[Level]</c> and <c>[Title]</c>, and the section is <c>[Options]</c>.</summary>
	LevelOrTitleOnly,
}
