using System.Text.Json;
using System.Text.RegularExpressions;
using IrisScript.Kernel.Syntax;
using IrisScript.LanguageService;

namespace IrisScript.Tests.LanguageService;

[TestClass]
[TestCategory("Fast")]
public sealed class IrisScriptGrammarTests
{
	[TestMethod]
	public void TextMateGrammar_NamesItsScope_AndEveryPatternCompiles()
	{
		using var grammar = JsonDocument.Parse(IrisScriptGrammar.ReadTextMateGrammar());

		Assert.AreEqual(IrisScriptGrammar.ScopeName, grammar.RootElement.GetProperty("scopeName").GetString());

		var findings = new List<string>();

		foreach ((string name, string value) in Walk(grammar.RootElement))
		{
			if (name == "match")
			{
				try
				{
					_ = new Regex(value);
				}
				catch (ArgumentException ex)
				{
					findings.Add($"{value}: {ex.Message}");
				}
			}
			else if (name == "name" && value.Contains('.', StringComparison.Ordinal) && !value.EndsWith(".irisscript", StringComparison.Ordinal))
			{
				findings.Add($"The scope {value} does not end in .irisscript");
			}
		}

		Assert.IsEmpty(findings, string.Join("\n", findings));
	}

	// The grammar is generic: any name before '=' is a command, and any UPPER_SNAKE name a mnemonic.
	[TestMethod]
	[DataRow("command", "  AnyName =", true)]
	[DataRow("command", "Plain text", false)]
	[DataRow("mnemonic", "CUST_ANY_NAME", true)]
	[DataRow("mnemonic", "Mixed_Case", false)]
	[DataRow("directive", "#include \"a.txt\"", true)]
	[DataRow("section", "[AnySection]", true)]
	public void TextMatePattern_MatchesWhatItColors(string rule, string text, bool matches)
	{
		using var grammar = JsonDocument.Parse(IrisScriptGrammar.ReadTextMateGrammar());
		string pattern = grammar.RootElement.GetProperty("repository").GetProperty(rule).GetProperty("match").GetString() ?? string.Empty;

		Assert.AreEqual(matches, Regex.IsMatch(text, pattern), pattern);
	}

	// The compiler cuts a line at its first semicolon, and at a double slash only in a line without one, so the earlier of the two
	// patterns must not win at a double slash that a semicolon follows. TextMate takes the pattern that matches earliest.
	[TestMethod]
	[DataRow("Fog= 1 ; red")]
	[DataRow("Fog= 1 // red")]
	[DataRow("Fog= 1 // red ; more")]
	[DataRow("Fog= 1 ; red // more")]
	[DataRow("Name= a // b ; c // d")]
	[DataRow("Fog= 1")]
	[DataRow("; whole line // x")]
	public void TextMateComments_StartWhereTheCompilerCutsTheLine(string line)
	{
		using var grammar = JsonDocument.Parse(IrisScriptGrammar.ReadTextMateGrammar());
		JsonElement patterns = grammar.RootElement.GetProperty("repository").GetProperty("comment").GetProperty("patterns");

		int start = patterns
			.EnumerateArray()
			.Select(pattern => Regex.Match(line, pattern.GetProperty("match").GetString() ?? string.Empty))
			.Where(match => match.Success)
			.Select(match => match.Index)
			.DefaultIfEmpty(-1)
			.Min();

		int compilerStart = ScriptLineText.CommentStart(line);

		Assert.AreEqual(compilerStart < line.Length ? compilerStart : -1, start, line);
	}

	// The grammar names no file type, because it fits a script and the include files of a project and no other .txt file, which
	// the host knows by the project files. A host that ships it names the files itself.
	[TestMethod]
	public void TextMateGrammar_ClaimsNoFileType()
	{
		using var grammar = JsonDocument.Parse(IrisScriptGrammar.ReadTextMateGrammar());

		Assert.IsFalse(grammar.RootElement.TryGetProperty("fileTypes", out _));
	}

	[TestMethod]
	public void LanguageConfiguration_CommentsWithASemicolon()
	{
		using var configuration = JsonDocument.Parse(IrisScriptGrammar.ReadLanguageConfiguration());

		Assert.AreEqual(";", configuration.RootElement.GetProperty("comments").GetProperty("lineComment").GetString());
	}

	private static IEnumerable<(string Name, string Value)> Walk(JsonElement element)
	{
		if (element.ValueKind == JsonValueKind.Object)
		{
			foreach (JsonProperty property in element.EnumerateObject())
			{
				if (property.Value.ValueKind == JsonValueKind.String)
				{
					yield return (property.Name, property.Value.GetString() ?? string.Empty);
				}
				else
				{
					foreach ((string, string) inner in Walk(property.Value))
						yield return inner;
				}
			}
		}
		else if (element.ValueKind == JsonValueKind.Array)
		{
			foreach (JsonElement item in element.EnumerateArray())
			{
				foreach ((string, string) inner in Walk(item))
					yield return inner;
			}
		}
	}
}
