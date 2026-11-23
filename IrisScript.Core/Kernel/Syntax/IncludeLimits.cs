namespace IrisScript.Kernel.Syntax;

/// <summary>The limits of <c>#INCLUDE</c> that the compiler and the language service follow alike.</summary>
internal static class IncludeLimits
{
	/// <summary>The most include files one chain nests, because VB6's include stack holds 21 frames.</summary>
	/// <remarks>
	/// The stack holds <c>Script.txt</c> and 20 more files (<c>Mod_ScriptDat.bas:131</c>).
	/// </remarks>
	internal const int MaxNesting = 20;

	/// <summary>The most include files one run loads, a file included twice counting twice.</summary>
	/// <remarks>
	/// VB6 has no such limit, and nested includes multiply their loads, so the port stops at a count of loads (PD-94).
	/// </remarks>
	internal const int MaxFiles = 10_000;

	/// <summary>
	/// Tells whether a file that is <paramref name="depth"/> includes below <c>Script.txt</c> nests too deep to be read.
	/// </summary>
	/// <param name="depth">
	/// The number of files open above the file, <c>Script.txt</c> included, which is the depth of the file that includes it
	/// plus one.
	/// </param>
	/// <remarks>
	/// The next include overflows VB6's include stack, which the error handler of <c>CompilaTutto</c> reports as an internal
	/// error (<c>Module1.bas:8813</c>, <c>8991-8994</c>).
	/// </remarks>
	internal static bool IsTooDeep(int depth) => depth > MaxNesting;
}
