namespace IrisScript.LanguageService.Reference;

/// <summary>The documentation of one dialect: its sections, its commands and its help topics, as its dataset holds them.</summary>
internal sealed record CommandData(
	IReadOnlyList<ReferenceSection> Sections,
	IReadOnlyList<ReferenceCommand> Commands,
	IReadOnlyList<ReferenceTopic> Topics
);
