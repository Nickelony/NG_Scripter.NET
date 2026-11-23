namespace IrisScript.LanguageService;

/// <summary>Tells which compiler accepts a command: the TR4 one and TRNG, or TRNG alone.</summary>
public enum ReferenceCommandKind
{
	/// <summary>A command of the TR4 script compiler, which TRNG also accepts.</summary>
	Classic,

	/// <summary>A command that TRNG adds, whose signature <c>scripter_constants.txt</c> defines.</summary>
	Ng,

	/// <summary>
	/// A directive that TRNG adds, such as <c>#INCLUDE</c>, which starts with <c>#</c> and takes no <c>=</c>.
	/// </summary>
	Directive,
}
