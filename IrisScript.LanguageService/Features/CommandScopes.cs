using IrisScript.Kernel.Runtime;
using IrisScript.Kernel.Syntax;
using IrisScript.LanguageService.Syntax;
using IrisScript.Model;
using IrisScript.Ng;
using IrisScript.Script;

namespace IrisScript.LanguageService.Features;

/// <summary>Tells whether a section takes a command, and whether an argument of it is a value or text.</summary>
/// <remarks>
/// Which classic command exists in which section comes from the compiler's catalog, asked with the rules of the dialect, so the
/// profile alone decides which commands a dialect has. The reference data only documents the commands.
/// </remarks>
internal static class CommandScopes
{
	internal static bool IsClassic(DialectProfile profile, ScriptSectionKind section, string name)
	{
		return section switch
		{
			ScriptSectionKind.Level
			or ScriptSectionKind.Title
			or ScriptSectionKind.Options
			or ScriptSectionKind.Language
			or ScriptSectionKind.PcExtensions
			or ScriptSectionKind.PsxExtensions => ClassicCommandCatalog.Contains(name, ScriptSectionKinds.To(section), profile.Classic),

			// A line above the first header, as an include file holds it, takes the section of the line that includes it.
			_ => ClassicCommandCatalog.ContainsInAnySection(name, profile.Classic),
		};
	}

	/// <summary>Tells whether the dialect of the profile has a command of the reference data.</summary>
	/// <remarks>
	/// An NG command needs the NG layer and a directive needs the directives. A classic command exists where the compiler's catalog
	/// lists it by its own name for the rules of the dialect, so the alias of a renamed command is not offered.
	/// </remarks>
	internal static bool IsOffered(ReferenceCommand command, DialectProfile profile)
	{
		return command.Kind switch
		{
			ReferenceCommandKind.Ng => profile.Supports(DialectFeature.NgCommands),
			ReferenceCommandKind.Directive => profile.Supports(DialectFeature.Directives),
			_ => ClassicCommandCatalog.NamesOf(profile.Classic).Contains(command.Name + "=", StringComparer.OrdinalIgnoreCase),
		};
	}

	/// <summary>
	/// Tells whether an argument of a command holds text rather than a value that names numbers and names.
	/// </summary>
	/// <remarks>
	/// An NG <c>String</c> argument, a level path and an inventory name are text, and so is every value of an extension
	/// section.
	/// </remarks>
	internal static bool IsTextArgument(DialectProfile profile, ScriptSectionKind section, string name, NgCommandDefinition? definition, int index)
	{
		if (section is ScriptSectionKind.PcExtensions or ScriptSectionKind.PsxExtensions)
			return true;

		if (definition is not null && definition.ArgumentTypes.Count > 0)
		{
			int typeIndex = Math.Min(index, definition.ArgumentTypes.Count - 1);
			return (index == typeIndex || definition.ArgumentTypes[^1].IsArray()) && definition.ArgumentTypes[typeIndex] == NgArgumentType.String;
		}

		if (name.Equals(ClassicCommandCatalog.FileCommand, StringComparison.OrdinalIgnoreCase))
			return index == 1;

		// A line above the first header takes the commands of a level, whose lines carry the text of a name, a path and a legend.
		ScriptSectionType type = ScriptSectionKinds.To(section) is var mapped and not ScriptSectionType.None ? mapped : ScriptSectionType.Level;

		if (!ClassicCommandCatalog.TryGet(name, type, profile.Classic, out ClassicCommandInfo? info))
			return false;

		return info.Handler switch
		{
			ClassicHandler.SectionHeader or ClassicHandler.Legend => true,
			ClassicHandler.Level => index == 0,
			ClassicHandler.InventoryItem => index == 1,
			ClassicHandler.InventoryCombo => index == 2,
			_ => false,
		};
	}
}
