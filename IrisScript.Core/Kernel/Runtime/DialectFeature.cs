namespace IrisScript.Kernel.Runtime;

/// <summary>A part of the script language that a dialect may leave out.</summary>
[Flags]
internal enum DialectFeature
{
	None = 0,

	/// <summary>
	/// The NG layer: the NG commands, the constants that classic arguments may name, <c>Objects.h</c>, the NG header of
	/// <c>Script.dat</c> and its encryption.
	/// </summary>
	NgCommands = 1 << 0,

	/// <summary>The <c>Plugin=</c> lines and the plugin scripts they name.</summary>
	Plugins = 1 << 1,

	/// <summary>The <c>ImportFile=</c> lines.</summary>
	ImportFiles = 1 << 2,

	/// <summary>The <c>#DEFINE</c>, <c>#FIRST_ID</c> and <c>#INCLUDE</c> directives.</summary>
	Directives = 1 << 3,

	/// <summary>The <c>[ExtraNG]</c> section of a language file.</summary>
	ExtraNgStrings = 1 << 4,
}
