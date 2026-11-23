using IrisScript.LanguageService;
using IrisScript.Tests.Support;

namespace IrisScript.Tests.LanguageService;

/// <summary>
/// Builds the environments and the readable forms of results that the language service tests compare.
/// </summary>
internal static class LanguageServiceFixtures
{
	/// <summary>
	/// The plugin script of <see cref="CreateEnvironment"/>, with a constant that has a two-line remark.
	/// </summary>
	internal const string PluginScript = "<START_CONSTANTS>\r\nPTEST_ONE:5 ;First line>Second line\r\nPTEST_TWO:$10\r\n<END>\r\n";

	/// <summary>
	/// Builds an environment from the shipped constants file, with <see cref="UnitRun.ObjectsHText"/> and
	/// <see cref="PluginScript"/> held in memory, so no file is written.
	/// </summary>
	internal static IrisScriptEnvironment CreateEnvironment(string? objectsH = UnitRun.ObjectsHText)
	{
		string root = Path.Combine(TestWorkspace.TempRoot, "service-" + Guid.NewGuid().ToString("N"));
		var files = new Dictionary<string, string> { [Path.Combine(root, "Plugins", "Plugin_Test.script")] = PluginScript };

		if (objectsH is not null)
			files[Path.Combine(root, "Objects.h")] = objectsH;

		return IrisScriptEnvironment.Load(OptionsFor(root), new VirtualFileSystem(files));
	}

	/// <summary>
	/// Builds the options of an engine folder whose plugin folder is <c>Plugins</c>, with the shipped constants file.
	/// </summary>
	internal static IrisScriptCompilerOptions OptionsFor(string engineDirectory)
	{
		return new IrisScriptCompilerOptions
		{
			EngineDirectory = engineDirectory,
			ScriptDirectory = Path.Combine(engineDirectory, "script"),
			PluginDirectory = Path.Combine(engineDirectory, "Plugins"),
			ConstantsFilePath = Path.Combine(AppContext.BaseDirectory, "scripter_constants.txt"),
		};
	}

	/// <summary>Writes each syntax token as its kind, place and text, such as <c>CommandName 1:0 'Snow'</c>.</summary>
	internal static IReadOnlyList<string> Describe(IrisScriptDocument document) =>
		[
			.. document.Tokens.Select(token =>
				$"{token.Kind} {token.Line}:{token.Character} '{Text(document, token.Line, token.Character, token.Length)}'"
			),
		];

	/// <summary>
	/// Writes each semantic token as its type, modifiers and text, such as <c>NgCommand 1:0 'Snow'</c>.
	/// </summary>
	internal static IReadOnlyList<string> Describe(IrisScriptDocument document, IEnumerable<IrisScriptSemanticToken> tokens)
	{
		return
		[
			.. tokens.Select(token =>
				$"{token.Type}{(token.Modifiers == IrisScriptTokenModifiers.None ? string.Empty : "+" + token.Modifiers)} {token.Line}:{token.Character} '{Text(document, token.Line, token.Character, token.Length)}'"
			),
		];
	}

	/// <summary>Writes a range as <c>line:character-line:character</c>.</summary>
	internal static string Describe(ScriptRange range) => $"{range.Start.Line}:{range.Start.Character}-{range.End.Line}:{range.End.Character}";

	private static string Text(IrisScriptDocument document, int line, int character, int length) =>
		document.GetLineText(line).Substring(character, length);
}
