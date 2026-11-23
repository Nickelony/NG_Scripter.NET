using IrisScript.Kernel.Runtime;

namespace IrisScript.LanguageService.Features;

/// <summary>Builds the outline of a document: its sections, each with its includes and defines.</summary>
/// <remarks>
/// An include or define above the first header, as an include file holds them, is an entry of its own. A section is named
/// by its header as written, so an unterminated header keeps no closing bracket it never had, and an entry without a
/// visible name, such as an <c>#INCLUDE</c> of spaces or a <c>#DEFINE @plugin</c> line, is no symbol. The TR4 dialect has
/// no directive, so its outline holds the sections alone.
/// </remarks>
internal static class SymbolProvider
{
	internal static IReadOnlyList<IrisScriptSymbol> GetSymbols(IrisScriptDocument document, DialectProfile profile)
	{
		var roots = new List<IrisScriptSymbol>();
		var children = new List<IrisScriptSymbol>[document.Sections.Count];
		string?[] levelNames = new string?[document.Sections.Count];
		string?[] headers = new string?[document.Sections.Count];

		for (int i = 0; i < children.Length; i++)
			children[i] = [];

		foreach (SyntaxLine line in document.Lines)
		{
			if (line.SectionIndex >= 0 && IsLevelName(document, line))
				levelNames[line.SectionIndex] ??= line.Arguments[0].Text;

			if (line.Kind == SyntaxLineKind.SectionHeader && line.SectionIndex >= 0)
				headers[line.SectionIndex] = line.Name;

			if (!profile.Supports(DialectFeature.Directives))
				continue;

			if (ToSymbol(line) is not { } symbol)
				continue;

			if (line.SectionIndex >= 0)
				children[line.SectionIndex].Add(symbol);
			else
				roots.Add(symbol);
		}

		var sections = new List<IrisScriptSymbol>(document.Sections.Count);

		for (int i = 0; i < document.Sections.Count; i++)
		{
			SyntaxSection section = document.Sections[i];
			bool isLevel = section.Kind == ScriptSectionKind.Level;
			string header = headers[i] ?? $"[{section.Name}]";
			string? levelName = levelNames[i];
			string name = isLevel && !string.IsNullOrWhiteSpace(levelName) ? levelName : header;

			sections.Add(
				new IrisScriptSymbol(
					name,
					detail: isLevel ? header : null,
					isLevel ? IrisScriptSymbolKind.Level : IrisScriptSymbolKind.Section,
					section.Range,
					section.HeaderRange,
					children[i]
				)
			);
		}

		// The entries above the first header come first, because they stand first in the document.
		return [.. roots, .. sections];
	}

	private static bool IsLevelName(IrisScriptDocument document, SyntaxLine line)
	{
		return line.Kind == SyntaxLineKind.Command
			&& document.SectionOf(line)?.Kind == ScriptSectionKind.Level
			&& line.Name.Equals("Name=", StringComparison.OrdinalIgnoreCase)
			&& line.Arguments.Count == 1;
	}

	private static IrisScriptSymbol? ToSymbol(SyntaxLine line)
	{
		if (line.Arguments.Count == 0 || string.IsNullOrWhiteSpace(line.Arguments[0].Text))
			return null;

		SyntaxArgument first = line.Arguments[0];

		// A #DEFINE @plugin line configures the plugin table and defines no name.
		if (line.Kind == SyntaxLineKind.Define && first.Text.StartsWith('@'))
			return null;

		return line.Kind switch
		{
			SyntaxLineKind.Include => new IrisScriptSymbol(first.Text, detail: null, IrisScriptSymbolKind.Include, line.Range, first.Range, []),
			SyntaxLineKind.Define => new IrisScriptSymbol(
				first.Text,
				detail: line.Arguments.Count > 1 ? line.Arguments[1].Text : null,
				IrisScriptSymbolKind.Define,
				line.Range,
				first.Range,
				[]
			),
			_ => null,
		};
	}
}
