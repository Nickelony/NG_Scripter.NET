namespace IrisScript.LanguageService;

/// <summary>
/// Tells what a semantic token means, in the order of <see cref="IrisScriptSemanticTokenLegend.TokenTypes"/>.
/// </summary>
public enum IrisScriptTokenType
{
	/// <summary>A header that names a section of the document's kind.</summary>
	Section,

	/// <summary>A header that names no section of the document's kind.</summary>
	UnknownSection,

	/// <summary>A directive, such as <c>#INCLUDE</c>, or the end mark of <c>[ExtraNG]</c>.</summary>
	Directive,

	/// <summary>A classic command that its section takes.</summary>
	ClassicCommand,

	/// <summary>An NG command of the constants file.</summary>
	NgCommand,

	/// <summary>A command that its section does not take.</summary>
	UnknownCommand,

	/// <summary>A constant of the constants file.</summary>
	Constant,

	/// <summary>A constant of a plugin script.</summary>
	PluginConstant,

	/// <summary>A moveable slot name of <c>Objects.h</c>.</summary>
	Slot,

	/// <summary>A static object name of <c>Objects.h</c>.</summary>
	StaticObject,

	/// <summary>A name that a <c>#DEFINE</c> of the same file defines.</summary>
	Define,

	/// <summary>A name in an expression that resolves to nothing the compiler knows.</summary>
	UnknownName,

	/// <summary>A numeric literal.</summary>
	Number,

	/// <summary>
	/// Text an argument holds as text, such as a level name, a path, a string reference or a string of a language file.
	/// </summary>
	Text,
}
