namespace IrisScript.LanguageService;

/// <summary>A script command or directive, with its syntax in each section and its help text.</summary>
public sealed class ReferenceCommand
{
	public ReferenceCommand(
		string name,
		ReferenceCommandKind kind,
		IReadOnlyList<ReferenceSyntax> syntaxes,
		string? description,
		IReadOnlyList<ReferenceSubcommand> subcommands
	)
	{
		Name = name;
		Kind = kind;
		Syntaxes = syntaxes;
		Description = description;
		Subcommands = subcommands;
	}

	/// <summary>Gets the name without its <c>=</c>, such as <c>AddEffect</c> or <c>#INCLUDE</c>.</summary>
	public string Name { get; init; }

	/// <summary>Gets which compiler accepts the command.</summary>
	public ReferenceCommandKind Kind { get; init; }

	/// <summary>Gets the syntax of each section that the help documents, which may be none.</summary>
	public IReadOnlyList<ReferenceSyntax> Syntaxes { get; init; }

	/// <summary>Gets the help text, or <see langword="null"/> when the help has none.</summary>
	public string? Description { get; init; }

	/// <summary>Gets the forms of the command that its first argument selects, which may be none.</summary>
	public IReadOnlyList<ReferenceSubcommand> Subcommands { get; init; }
}
