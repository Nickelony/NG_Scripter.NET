namespace IrisScript.LanguageService;

/// <summary>
/// Gives the TextMate grammar and the language configuration of IrisScript, which an editor colors and edits a
/// document with before the semantic tokens arrive.
/// </summary>
/// <remarks>
/// The grammar is generic: it colors any name before an <c>=</c> as a command and any UPPER_SNAKE name as a mnemonic,
/// and the semantic tokens give the exact meaning. The same files serve a Visual Studio Code extension. The grammar fits a
/// script and its include files, which end a comment at the first <c>;</c> as the compiler does, and it claims no file
/// type, so the host names the files. A language file, where a <c>;</c> starts a comment only at the start of a line, is
/// colored by the syntax model instead.
/// </remarks>
public static class IrisScriptGrammar
{
	/// <summary>The scope name of the grammar's root.</summary>
	public const string ScopeName = "source.irisscript";

	/// <summary>Reads the TextMate grammar, <c>irisscript.tmLanguage.json</c>.</summary>
	public static string ReadTextMateGrammar() => ReadResource("irisscript.tmLanguage.json");

	/// <summary>
	/// Reads the language configuration, <c>language-configuration.json</c>, as Visual Studio Code reads it.
	/// </summary>
	public static string ReadLanguageConfiguration() => ReadResource("language-configuration.json");

	private static string ReadResource(string fileName)
	{
		using Stream stream =
			typeof(IrisScriptGrammar).Assembly.GetManifestResourceStream("Grammar." + fileName)
			?? throw new InvalidOperationException($"The assembly embeds no grammar file named {fileName}.");

		using var reader = new StreamReader(stream);
		return reader.ReadToEnd();
	}
}
