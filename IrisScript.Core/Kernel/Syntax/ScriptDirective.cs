namespace IrisScript.Kernel.Syntax;

/// <summary>Identifies a directive of <c>Script.txt</c>, the lines that start with a <c>#</c>.</summary>
internal enum ScriptDirective
{
	/// <summary>The first word of the line is no directive.</summary>
	None,

	/// <summary>The <c>#DEFINE</c> directive, which defines a constant or names a plugin.</summary>
	Define,

	/// <summary>The <c>#FIRST_ID</c> directive, which the compiler skips.</summary>
	FirstId,

	/// <summary>The <c>#INCLUDE</c> directive, which reads another file in place.</summary>
	Include,
}
