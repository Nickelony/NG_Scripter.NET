namespace IrisScript;

/// <summary>Tells which compiler a project builds with, which decides the commands an editor offers.</summary>
/// <remarks>
/// The enum lives in the core, so the compiler and the language service share one value for the dialect.
/// </remarks>
public enum IrisScriptDialect
{
	/// <summary>The TRNG compiler, which takes the classic commands, the NG commands and the directives.</summary>
	Trng,

	/// <summary>The TR4 <c>script.exe</c>, which takes the classic commands alone.</summary>
	Tr4,

	/// <summary>The TR5 script, which takes the classic commands of TR5 alone.</summary>
	Tr5,
}
