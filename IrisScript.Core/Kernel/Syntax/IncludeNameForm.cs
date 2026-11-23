namespace IrisScript.Kernel.Syntax;

/// <summary>Tells how an <c>#INCLUDE</c> line writes the name of the file.</summary>
internal enum IncludeNameForm
{
	/// <summary>The name stands between two double quotes.</summary>
	Quoted,

	/// <summary>A double quote opens the name and none closes it.</summary>
	Unclosed,

	/// <summary>The name is the word after the directive, which may be missing.</summary>
	Bare,
}
