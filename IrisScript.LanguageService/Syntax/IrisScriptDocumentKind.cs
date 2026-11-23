namespace IrisScript.LanguageService;

/// <summary>Tells which grammar a document follows.</summary>
public enum IrisScriptDocumentKind
{
	/// <summary>A <c>Script.txt</c> or a file it includes, whose lines are sections, commands and directives.</summary>
	Script,

	/// <summary>A language file, such as <c>English.txt</c>, whose lines are sections and strings.</summary>
	Language,
}
