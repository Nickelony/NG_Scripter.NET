namespace IrisScript.LanguageService;

/// <summary>A help topic about several commands, such as the one on the commands whose effect is unknown.</summary>
public sealed record ReferenceTopic
{
	public ReferenceTopic(string name, ReferenceCommandKind kind, string description)
	{
		Name = name;
		Kind = kind;
		Description = description;
	}

	/// <summary>Gets the title of the topic.</summary>
	public string Name { get; init; }

	/// <summary>Gets the kind of the commands it explains, which places it in a command list.</summary>
	public ReferenceCommandKind Kind { get; init; }

	/// <summary>Gets the help text.</summary>
	public string Description { get; init; }
}
