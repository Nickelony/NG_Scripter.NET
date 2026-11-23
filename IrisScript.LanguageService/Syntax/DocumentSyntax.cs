namespace IrisScript.LanguageService.Syntax;

/// <summary>The tokens, lines and sections a parser reads from a document.</summary>
internal sealed record DocumentSyntax(IReadOnlyList<SyntaxToken> Tokens, IReadOnlyList<SyntaxLine> Lines, IReadOnlyList<SyntaxSection> Sections);
