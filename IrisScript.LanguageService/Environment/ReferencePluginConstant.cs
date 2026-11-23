namespace IrisScript.LanguageService;

/// <summary>A constant that a plugin script defines.</summary>
public sealed record ReferencePluginConstant
{
	public ReferencePluginConstant(string plugin, string name, int value, string? description)
	{
		Plugin = plugin;
		Name = name;
		Value = value;
		Description = description;
	}

	/// <summary>
	/// Gets the plugin, the name of its script without the extension, such as <c>Plugin_Video</c>.
	/// </summary>
	public string Plugin { get; init; }

	/// <summary>Gets the name as its first definition in the script writes it.</summary>
	public string Name { get; init; }

	/// <summary>Gets the value that the compiler reads for the name.</summary>
	public int Value { get; init; }

	/// <summary>
	/// Gets the remark of the line, with each <c>&gt;</c> read as a line break, or <see langword="null"/>
	/// when the line has none.
	/// </summary>
	public string? Description { get; init; }
}
