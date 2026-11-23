namespace IrisScript.LanguageService;

/// <summary>Tells what an outline entry stands for, which an editor groups the outline by.</summary>
public enum IrisScriptSymbolKind
{
	/// <summary>A section other than <c>[Level]</c>, named by its header.</summary>
	Section,

	/// <summary>A <c>[Level]</c> section, named by its <c>Name=</c> text.</summary>
	Level,

	/// <summary>An <c>#INCLUDE</c> line, named by its file name.</summary>
	Include,

	/// <summary>A <c>#DEFINE</c> line, named by the name it defines.</summary>
	Define,
}
