namespace IrisScript.LanguageService.Environment;

/// <summary>Tells what a name of an expression resolves to, in the compiler's order of lookup.</summary>
internal enum NameKind
{
	Unknown,
	Constant,
	PluginConstant,
	Slot,
	Static,
}
