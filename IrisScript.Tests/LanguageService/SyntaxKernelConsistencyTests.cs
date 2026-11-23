using System.Globalization;
using IrisScript.Kernel.Runtime;
using IrisScript.Kernel.Syntax;
using IrisScript.Language;
using IrisScript.LanguageService;
using IrisScript.LanguageService.Syntax;
using IrisScript.Model;
using IrisScript.Script;
using IrisScript.Tests.Support;

namespace IrisScript.Tests.LanguageService;

/// <summary>
/// Holds the language service to the syntax kernel of the core: the service keeps no copy of a reading rule that the
/// compiler also follows, so each test names a rule and shows that the service reads it as the kernel does.
/// </summary>
[TestClass]
[TestCategory("Fast")]
public sealed class SyntaxKernelConsistencyTests
{
	// The public enum mirrors the kernel's one section enum, and maps from it in one place, so a section added to the kernel needs a
	// member here and a row of the mapping.
	[TestMethod]
	public void ScriptSectionKind_MirrorsTheKernelSectionTypesByName()
	{
		string[] kernel = [.. Enum.GetNames<ScriptSectionType>().Where(name => name != nameof(ScriptSectionType.None)).Order(StringComparer.Ordinal)];
		string[] mirror = [.. Enum.GetNames<ScriptSectionKind>().Where(name => name != nameof(ScriptSectionKind.Unknown)).Order(StringComparer.Ordinal)];

		Assert.AreSequenceEqual(kernel, mirror);

		foreach (ScriptSectionType type in Enum.GetValues<ScriptSectionType>().Where(type => type != ScriptSectionType.None))
			Assert.AreEqual(type.ToString(), ScriptSectionKinds.From(type).ToString());

		Assert.AreEqual(ScriptSectionKind.Unknown, ScriptSectionKinds.From(ScriptSectionType.None));
	}

	// The service once folded a header's case with the invariant upper case, so a long s (U+017F), which upper-cases to S, read as an s;
	// the compiler matches with an ordinal ignore-case comparison, which does not equate them, so the service now agrees.
	[TestMethod]
	public void LanguageHeader_WithALongS_IsNoHeader_AsTheCompilerReadsIt()
	{
		var document = IrisScriptDocument.Parse("[Strings]\n[\u017Ftrings]\nText\n", IrisScriptDocumentKind.Language);

		Assert.HasCount(1, document.Sections);
		Assert.AreEqual(ScriptSectionKind.Strings, document.Sections[0].Kind);
		Assert.HasCount(2, document.Lines.Where(line => line.Kind == SyntaxLineKind.Text));
	}

	// The service tells a directive from its first word with the kernel's one list, so it reads the word that the compiler reads as a
	// directive as that directive, and every other word, a longer one or one with a quote, as it does not.
	[TestMethod]
	[DataRow("#INCLUDE \"a\"", SyntaxLineKind.Include)]
	[DataRow("#include a", SyntaxLineKind.Include)]
	[DataRow("#INCLUDE\"a\"", SyntaxLineKind.Include)]
	[DataRow("#Define A 1", SyntaxLineKind.Define)]
	[DataRow("#FIRST_ID 4", SyntaxLineKind.FirstId)]
	[DataRow("#INCLUDEX \"a\"", SyntaxLineKind.Invalid)]
	[DataRow("#DEFINES A 1", SyntaxLineKind.Invalid)]
	[DataRow("#\u0130NCLUDE a", SyntaxLineKind.Invalid)]
	public void Directives_AreTheOnesOfTheKernel(string line, SyntaxLineKind expected)
	{
		var document = IrisScriptDocument.Parse("[Level]\n" + line + "\n");

		Assert.AreEqual(expected, document.Lines[1].Kind);
		Assert.AreEqual(
			expected switch
			{
				SyntaxLineKind.Include => ScriptDirective.Include,
				SyntaxLineKind.Define => ScriptDirective.Define,
				SyntaxLineKind.FirstId => ScriptDirective.FirstId,
				_ => ScriptDirective.None,
			},
			ScriptDirectives.Read(line)
		);
	}

	// The compiler trims the name and each argument of a command with string.Trim, which takes any Unicode whitespace. The service took
	// a space and a tab only, so a no-break space at an edge stayed in the text of its argument and moved the argument's range.
	[TestMethod]
	[DataRow(0xA0)]
	[DataRow(0x0B)]
	[DataRow(0x85)]
	[DataRow(0x2003)]
	public void CommandLine_IsSplitAsTheCompilerSplitsIt_WhateverTheWhitespace(int code)
	{
		string space = ((char)code).ToString();
		string line = "Snow" + space + "=" + space + "A" + space + "," + space + "B" + space;

		(string command, List<string> expected) = ScriptLineLexer.ParseCommandLine(ScriptLineText.Normalize(line));

		var document = IrisScriptDocument.Parse("[Level]\n" + line + "\n");
		SyntaxLine syntax = document.Lines[1];
		int first = line.IndexOf('A');

		Assert.AreEqual(command, syntax.Name);
		Assert.AreSequenceEqual(expected, syntax.Arguments.Select(argument => argument.Text));
		Assert.AreEqual(ScriptRange.OnLine(1, first, 1), syntax.Arguments[0].Range);
		Assert.AreEqual(ScriptRange.OnLine(1, 0, 4), syntax.NameRange);
	}

	// An [ExtraNG] entry is an index and a text that the compiler cuts at the first colon and trims of spaces alone, so a tab stays in
	// either. The service once trimmed tabs too, so it read the text of a line that ended in a tab as the compiler does not.
	[TestMethod]
	[DataRow("5: Five")]
	[DataRow("  7 :  Seven  ")]
	[DataRow("9:a: b")]
	[DataRow("10:\tafter a tab")]
	[DataRow("11: before a tab\t")]
	[DataRow("12:   ")]
	public void ExtraNgEntries_AreTheCompilersEntries(string entry)
	{
		string text = "[Strings]\nA\n[ExtraNG]\n" + entry + "\nTHE LAST STRING ENTRY\n";

		var run = new CompilationRun(conciseLogging: true);
		LanguageData? data = new LanguageParser(run.Logger, run.Diagnostics, run.Gate).Parse("Test.txt", text);

		Assert.IsNotNull(data, string.Join("\n", run.Diagnostics.Recorded.Select(diagnostic => diagnostic.Message)));

		ExtraNgString compiler = data.ExtraStrings.Single();
		var document = IrisScriptDocument.Parse(text, IrisScriptDocumentKind.Language);
		SyntaxLine service = document.Lines.Single(line => line.Kind == SyntaxLineKind.Text && line.Arguments.Count == 2);

		Assert.AreEqual(compiler.Index.ToString(CultureInfo.InvariantCulture), service.Arguments[0].Text);
		Assert.AreEqual(compiler.Text, service.Arguments[1].Text);
	}

	// Both read an include chain to the depth that IncludeLimits allows, so the service lists the files the compiler reads, and no file
	// beyond the limit.
	[TestMethod]
	[DataRow(19)]
	[DataRow(20)]
	[DataRow(21)]
	[DataRow(30)]
	public void IncludeChain_IsReadToTheSameDepthByTheCompilerAndTheService(int chain)
	{
		string root = Path.Combine(TestWorkspace.TempRoot, "chain-" + Guid.NewGuid().ToString("N"));
		string scriptDirectory = Path.Combine(root, "script");
		string scriptFile = Path.Combine(scriptDirectory, "Script.txt");

		var files = new Dictionary<string, string> { [scriptFile] = "#INCLUDE \"i1.txt\"\r\n" };

		// The last file includes a file that does not exist, so the service lists it as the includer of an edge.
		for (int index = 1; index <= chain; index++)
			files[Path.Combine(scriptDirectory, $"i{index}.txt")] = $"#INCLUDE \"{(index < chain ? $"i{index + 1}.txt" : "missing.txt")}\"\r\n";

		var overlay = new VirtualFileSystem(files);

		var unit = new UnitRun();
		ScriptSource? source = unit.CreateScriptParser().ReadSource(scriptFile, scriptDirectory, overlay, CancellationToken.None);

		Assert.IsNotNull(source);

		var options = new IrisScriptCompilerOptions { EngineDirectory = root, ScriptDirectory = scriptDirectory };
		var project = IrisScriptProjectFiles.Read(options, overlay);

		string[] compilerRead = [.. source.Files.Select(file => file.FilePath).Distinct(StringComparer.OrdinalIgnoreCase)];
		string[] serviceRead = [.. project.Includes.Select(include => include.IncludingFile).Prepend(project.ScriptFile).Distinct(StringComparer.OrdinalIgnoreCase)];

		Assert.AreSequenceEqual(compilerRead, serviceRead);
		Assert.AreEqual(Math.Min(chain, IncludeLimits.MaxNesting) + 1, compilerRead.Length);
		Assert.AreEqual(IncludeLimits.IsTooDeep(chain + 1) ? DiagnosticIds.IncludeNestingTooDeep : DiagnosticIds.IncludeFileNotFound, source.ReadError?.Code);
	}

	// The compiler includes the first quoted name and ignores the text before it; the service once read that text as the name, so the
	// link opened no file.
	[TestMethod]
	public void IncludeName_AfterOtherText_IsTheQuotedName()
	{
		var document = IrisScriptDocument.Parse("#INCLUDE junk \"a b.txt\" tail\n");
		SyntaxLine include = document.Lines.Single();

		Assert.AreEqual("a b.txt", include.Arguments.Single().Text);
		Assert.AreSequenceEqual(
			new[] { SyntaxTokenKind.Directive, SyntaxTokenKind.Unknown, SyntaxTokenKind.Text, SyntaxTokenKind.Unknown },
			document.Tokens.Select(token => token.Kind)
		);
	}

	// A header and a directive line end where the compiler's Trim ends them, so any Unicode whitespace after one is no stray text.
	[TestMethod]
	[DataRow(0xA0)]
	[DataRow(0x2003)]
	public void HeaderAndDirectiveLines_WithTrailingWhitespace_LeaveNoUnknownText(int code)
	{
		string space = ((char)code).ToString();
		var document = IrisScriptDocument.Parse("[Level]" + space + "\n#DEFINE A 1" + space + "\nSnow= 1\n");

		Assert.AreSequenceEqual(
			[SyntaxLineKind.SectionHeader, SyntaxLineKind.Define, SyntaxLineKind.Command],
			document.Lines.Select(line => line.Kind)
		);

		Assert.DoesNotContain(SyntaxTokenKind.Unknown, document.Tokens.Select(token => token.Kind));
		Assert.AreEqual("1", document.Lines[1].Arguments[1].Text);
	}

	// A tab before the end mark makes it no end mark for the compiler, which fails on the line, so the lines after it stay entries.
	[TestMethod]
	public void ExtraNgEndMark_AfterATab_IsNoEndMark_AsTheCompilerReadsIt()
	{
		const string text = "[ExtraNG]\n3: Three\n\tTHE LAST STRING ENTRY\n4: Four\n";

		var document = IrisScriptDocument.Parse(text, IrisScriptDocumentKind.Language);

		Assert.AreEqual(2, document.Lines.Count(line => line.Kind == SyntaxLineKind.Text && line.Arguments.Count == 2));
		Assert.AreEqual(SyntaxTokenKind.Text, document.Tokens[^1].Kind);
	}

	// The end mark and a comment read as the compiler reads them, and nothing after the mark is a string.
	[TestMethod]
	public void ExtraNgEndMark_AndTheCommentsAroundIt_AreTheCompilersReading()
	{
		const string text = "[Strings]\nA\n[ExtraNG]\n; note\n3: Three\n  the last string entry  \n4: Four\n";

		var run = new CompilationRun(conciseLogging: true);
		LanguageData? data = new LanguageParser(run.Logger, run.Diagnostics, run.Gate).Parse("Test.txt", text);

		Assert.IsNotNull(data);

		var document = IrisScriptDocument.Parse(text, IrisScriptDocumentKind.Language);

		Assert.AreEqual(data.ExtraStrings.Count, document.Lines.Count(line => line.Kind == SyntaxLineKind.Text && line.Arguments.Count == 2));
		Assert.AreEqual(SyntaxTokenKind.Comment, document.Tokens[^1].Kind);
	}
}
