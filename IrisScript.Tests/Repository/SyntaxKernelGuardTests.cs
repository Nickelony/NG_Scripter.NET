using System.Reflection;
using IrisScript.Kernel.Infrastructure;
using IrisScript.LanguageService;
using IrisScript.LanguageService.Syntax;
using IrisScript.Script;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace IrisScript.Tests.Repository;

/// <summary>
/// Holds the compiler and the language service to one copy of each reading rule: the syntax kernel owns the rules that every
/// reader of a script, an include or a language file follows, and the environment loader owns the read of the project's inputs.
/// </summary>
/// <remarks>
/// A guard reads the library's sources as syntax, so a rule that returns as a literal, a type or a second call fails here with the
/// file that holds it.
/// </remarks>
[TestClass]
[TestCategory("Repository")]
public sealed class SyntaxKernelGuardTests
{
	// The Ctrl-Z that ends a file for VB6, which only the kernel names.
	private const char EndMark = '\u001A';

	private static readonly string[] s_libraryProjects =
	[
		"IrisScript.Core",
		"IrisScript.Compiler",
		"IrisScript.LanguageService",
		"IrisScript.Cli",
	];

	// The names of the rules that only the kernel writes: the directives, the headers of both kinds of file and the end mark.
	private static readonly string[] s_ruleLiterals =
	[
		"#INCLUDE",
		"#DEFINE",
		"#FIRST_ID",
		"THE LAST STRING ENTRY",
		"[PSXExtensions]",
		"[PCExtensions]",
		"[Language]",
		"[Options]",
		"[Title]",
		"[Level]",
		"[Strings]",
		"[PSXStrings]",
		"[PCStrings]",
		"[ExtraNG]",
	];

	[TestMethod]
	public void RuleLiterals_AreWrittenInTheSyntaxKernelAlone()
	{
		string[] offenders =
		[
			.. LibrarySources()
				.Where(source => !source.Path.Contains("Kernel/Syntax/", StringComparison.Ordinal))
				.SelectMany(source =>
					source
						.Tree.GetRoot()
						.DescendantTokens()
						.Where(IsRuleText)
						.Select(token => $"{source.Path}: \"{token.ValueText.Replace(EndMark, '^')}\"")
				),
		];

		Assert.IsEmpty(offenders, "A directive, a section header or the end mark is written outside Kernel/Syntax, where its rule has one home:\n" + string.Join("\n", offenders));
	}

	// A literal that is a rule with blanks around it, such as "#include " or "[Level]\r\n", writes the rule as much as the bare name does.
	// The Ctrl-Z that ends a file is a rule as a character and inside a string. A message that merely names a directive is no rule.
	[TestMethod]
	public void RuleLiterals_AreCaughtWithBlanksAroundThem_AndWhenTheyAreTheEndMark()
	{
		const string sample = """class C { string[] a = ["#include ", "[Level]\r\n", "x\u001Ay", "Too many #INCLUDE files", $"#DEFINE {a}"]; char b = '\u001A'; char c = 'x'; }""";

		string[] caught = [.. CSharpSyntaxTree.ParseText(sample).GetRoot().DescendantTokens().Where(IsRuleText).Select(token => token.ToString())];

		Assert.HasCount(4, caught, string.Join(" | ", caught));
	}

	private static bool IsRuleText(Microsoft.CodeAnalysis.SyntaxToken token)
	{
		if (token.IsKind(SyntaxKind.CharacterLiteralToken))
			return token.ValueText.Length == 1 && token.ValueText[0] == EndMark;

		if (!token.IsKind(SyntaxKind.StringLiteralToken))
			return false;

		return token.ValueText.Contains(EndMark, StringComparison.Ordinal) || s_ruleLiterals.Contains(token.ValueText.Trim(), StringComparer.OrdinalIgnoreCase);
	}

	// The names of the helpers that scan a line for a blank, a comment or a word: the kernel owns them, so a second helper of the same job
	// beside it drifts, as the service's SkipBlanks and TrimEnd did from the kernel's.
	[TestMethod]
	public void LineScanningHelpers_AreDeclaredInTheSyntaxKernelAlone()
	{
		string[] helpers = ["SkipBlanks", "SkipWhiteSpace", "TrimEnd", "TrimBlanks", "TrimBlanksEnd", "IsBlank", "CommentStart", "WordEnd", "FindContinuationMarker"];

		string[] offenders =
		[
			.. LibrarySources()
				.Where(source => !source.Path.Contains("Kernel/Syntax/", StringComparison.Ordinal))
				.SelectMany(source =>
					source
						.Tree.GetRoot()
						.DescendantNodes()
						.OfType<MethodDeclarationSyntax>()
						.Where(method => helpers.Contains(method.Identifier.ValueText, StringComparer.Ordinal))
						.Select(method => $"{source.Path}: {method.Identifier.ValueText}")
				),
		];

		Assert.IsEmpty(offenders, "A line-scanning helper is declared outside Kernel/Syntax, where the kernel has it:\n" + string.Join("\n", offenders));
	}

	// The members that name both blank characters and write no rule of how a script line reads, each with the reason. An exemption names
	// one member, so a second blank rule written beside it in the same file is still caught.
	private static readonly (string Path, string Member, string Reason)[] s_blankPairExemptions =
	[
		("IrisScript.Core/Constants/ObjectsHCatalog.cs", "ParseEnum", "Objects.h is a C header, and its whitespace is no rule of a script line"),
	];

	// The parsers of the service ask the kernel what a blank is, so a space or a tab written in one of them is a rule of its own.
	[TestMethod]
	public void ServiceParsers_WriteNoBlankCharacterOfTheirOwn()
	{
		string[] parsers = ["ScriptDocumentParser.cs", "LanguageDocumentParser.cs", "ScriptLexer.cs"];

		string[] offenders =
		[
			.. LibrarySources()
				.Where(source => source.Path.StartsWith("IrisScript.LanguageService/Syntax/", StringComparison.Ordinal) && parsers.Any(parser => source.Path.EndsWith(parser, StringComparison.Ordinal)))
				.SelectMany(source =>
					source
						.Tree.GetRoot()
						.DescendantTokens()
						.Where(token => token.IsKind(SyntaxKind.CharacterLiteralToken) && token.ValueText is " " or "\t")
						.Select(token => $"{source.Path}: {token.ToString()} at line {token.GetLocation().GetLineSpan().StartLinePosition.Line + 1}")
				),
		];

		Assert.IsEmpty(offenders, "A parser of the service names a blank character, where the kernel decides what a blank is:\n" + string.Join("\n", offenders));
	}

	// A member that names both a space and a tab writes a rule of how a line reads, such as the collapse of a run of blanks into one
	// space, which only the kernel writes: a copy of it drifts, as the compiler's and the service's readings of an include name did.
	[TestMethod]
	public void BlankRules_AreWrittenInTheSyntaxKernelAlone()
	{
		string[] offenders =
		[
			.. BlankPairOffenders(LibrarySources(), s_blankPairExemptions),
		];

		Assert.IsEmpty(offenders, "A member names both a space and a tab outside Kernel/Syntax, where the kernel owns what a blank is:\n" + string.Join("\n", offenders));
	}

	// An exemption names a member and no file, so the exempt member of a file passes and another member of the same file does not.
	[TestMethod]
	public void BlankRuleExemption_CoversTheNamedMemberAlone()
	{
		const string sample = """
			class C
			{
				bool Exempt(char c) => c == ' ' || c == '\t';
				bool Another(char c) => c == ' ' || c == '\t';
			}
			""";

		const string path = "IrisScript.Core/Constants/ObjectsHCatalog.cs";

		LibrarySource[] sources = [new LibrarySource(path, CSharpSyntaxTree.ParseText(sample))];

		string[] offenders = [.. BlankPairOffenders(sources, [(path, "Exempt", "a sample")])];

		Assert.AreEqual(1, offenders.Length, string.Join(" | ", offenders));
		Assert.StartsWith($"{path}: Another at line ", offenders[0]);
	}

	// The copy that the guard exists for, the collapse of a run of blanks as ScriptCommandLine wrote it, and the forms of the same pair of
	// blanks: a pattern, a comparison, a trim and a collection. A member that names one blank alone is no rule of a blank.
	[TestMethod]
	public void BlankRuleGuard_CatchesEachFormOfTheBlankPair_AndNoMemberThatNamesOneBlank()
	{
		const string sample = """
			class C
			{
				bool Collapse(string written, int i) => i > 0 && (written[i] is ' ' or '\t') && (written[i - 1] is ' ' or '\t');
				char Map(string written, int i) { return written[i] == '\t' ? ' ' : written[i]; }
				bool Compare(char c) => c == ' ' || c == '\t';
				string Trim(string s) => s.Trim(' ', '\t');
				char[] Blanks = ['\t', ' '];
				string Indent(int n) => new string('\t', n);
				string Join(string a, string b) => a + ' ' + b;
				string Escape(char c) => c switch { '\t' => "\t", _ => "x" };
			}
			""";

		string[] caught = [.. MembersNamingBothBlanks(CSharpSyntaxTree.ParseText(sample)).Select(member => member.Name)];

		string[] expected = ["Collapse", "Map", "Compare", "Trim", "Blanks"];

		Assert.AreEqual(expected.Length, caught.Length, string.Join(" | ", caught));
		Assert.IsTrue(expected.All(name => caught.Contains(name)), string.Join(" | ", caught));
	}

	private static IEnumerable<string> BlankPairOffenders(IEnumerable<LibrarySource> sources, (string Path, string Member, string Reason)[] exemptions) =>
		sources
			.Where(source => !source.Path.Contains("Kernel/Syntax/", StringComparison.Ordinal))
			.SelectMany(source =>
				MembersNamingBothBlanks(source.Tree)
					.Where(member => !exemptions.Any(exemption => exemption.Path == source.Path && exemption.Member == member.Name))
					.Select(member => $"{source.Path}: {member.Name} at line {member.Line}")
			);

	private static IEnumerable<(string Name, int Line)> MembersNamingBothBlanks(SyntaxTree tree)
	{
		foreach (SyntaxNode member in tree.GetRoot().DescendantNodes().Where(node => node is BaseMethodDeclarationSyntax or BasePropertyDeclarationSyntax or BaseFieldDeclarationSyntax))
		{
			HashSet<string> characters = [.. member.DescendantTokens().Where(token => token.IsKind(SyntaxKind.CharacterLiteralToken)).Select(token => token.ValueText)];

			if (characters.Contains(" ") && characters.Contains("\t"))
				yield return (MemberName(member), member.GetLocation().GetLineSpan().StartLinePosition.Line + 1);
		}
	}

	private static string MemberName(SyntaxNode member) =>
		member switch
		{
			MethodDeclarationSyntax method => method.Identifier.ValueText,
			BaseMethodDeclarationSyntax other => other.Kind().ToString(),
			PropertyDeclarationSyntax property => property.Identifier.ValueText,
			FieldDeclarationSyntax field => field.Declaration.Variables[0].Identifier.ValueText,
			_ => member.Kind().ToString(),
		};

	[TestMethod]
	public void TheOldDuplicates_AreGone()
	{
		Assembly core = typeof(IrisScriptCompilerOptions).Assembly;
		Assembly service = typeof(IrisScriptDocument).Assembly;

		string[] removedTypes =
		[
			"IrisScript.LanguageService.Syntax.LineSplitter",
			"IrisScript.LanguageService.Paths.SafePath",
			"IrisScript.Model.ScriptSectionType",
			"IrisScript.Script.ScriptSectionHeaders",
			"IrisScript.Script.ScriptLineLexer",
			"IrisScript.Kernel.Text.ScriptLineText",
			"IrisScript.LanguageService.Environment.EnvironmentStamp",
			"IrisScript.LanguageService.Environment.EnvironmentPaths",
			"IrisScript.LanguageService.Environment.EnvironmentInputs",
			"IrisScript.LanguageService.Reference.ConstantsFileReader",
		];

		string[] stillThere = [.. removedTypes.Where(name => core.GetType(name) is not null || service.GetType(name) is not null)];

		Assert.IsEmpty(stillThere, "A type that the syntax kernel or the environment loader replaced is back: " + string.Join(", ", stillThere));

		(Type Type, string Member)[] removedMembers =
		[
			(typeof(TextFileUtilities), "SplitLines"),
			(typeof(TextFileUtilities), "TryCutAtEndOfFileMark"),
			(typeof(ScriptParser), "s_directives"),
			(typeof(ScriptSourceLoader), "MaxNestedIncludes"),
			(typeof(ScriptSourceLoader), "MaxIncludeFiles"),
			(typeof(IrisScriptProjectFiles), "MaxNestedIncludes"),
			(typeof(ScriptLexer), "CommentStart"),
			(typeof(ScriptLexer), "WordEnd"),
			(typeof(ScriptLexer), "SkipBlanks"),
			(typeof(ScriptLexer), "TrimEnd"),
			(typeof(ScriptLexer), "IsBlank"),
		];

		const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly;

		string[] stillDeclared = [.. removedMembers.Where(entry => entry.Type.GetMember(entry.Member, all).Length > 0).Select(entry => $"{entry.Type.Name}.{entry.Member}")];

		Assert.IsEmpty(stillDeclared, "A member that the syntax kernel replaced is back: " + string.Join(", ", stillDeclared));
	}

	// Each parser takes each rule from the kernel, so a rule that one of them stops asking for, and writes again, shows here.
	[TestMethod]
	public void EachParser_AsksTheKernelForItsRules()
	{
		(string File, string[] Kernel)[] expectations =
		[
			("IrisScript.Core/Script/ScriptSourceLoader.cs", ["SourceLines", "ScriptLineText", "IncludeLimits", "IncludeName", "IncludeLocator", "EndOfFileMark"]),
			("IrisScript.Core/Script/ScriptParser.cs", ["ScriptDirectives", "ScriptSectionHeaders", "ScriptLineLexer", "ScriptLineText"]),
			("IrisScript.Core/Language/LanguageParser.cs", ["SourceLines", "LanguageFileLines", "ScriptSectionHeaders", "ScriptLineText", "EndOfFileMark"]),
			("IrisScript.Core/Language/LanguageEscapeCodec.cs", ["LanguageFileLines"]),
			("IrisScript.Core/Model/ScriptCommandLine.cs", ["ScriptLineLexer", "ScriptLineText"]),
			("IrisScript.LanguageService/Syntax/IrisScriptDocument.cs", ["SourceLines"]),
			("IrisScript.LanguageService/Syntax/ScriptDocumentParser.cs", ["ScriptLineLexer", "ScriptDirectives", "IncludeName", "ScriptSectionHeaders", "ScriptLineText"]),
			("IrisScript.LanguageService/Syntax/LanguageDocumentParser.cs", ["LanguageFileLines", "ScriptSectionHeaders", "ScriptLineText"]),
			("IrisScript.LanguageService/Syntax/ScriptLexer.cs", ["ScriptLineText"]),
			("IrisScript.LanguageService/Features/LinkProvider.cs", ["IncludeLocator"]),
			("IrisScript.LanguageService/Project/IrisScriptProjectFiles.cs", ["IncludeLimits"]),
		];

		var sources = LibrarySources().ToDictionary(source => source.Path, StringComparer.Ordinal);
		var missing = new List<string>();

		foreach ((string file, string[] kernel) in expectations)
		{
			Assert.IsTrue(sources.TryGetValue(file, out LibrarySource? source), $"{file} is not a library source.");

			HashSet<string> identifiers = [.. source.Tree.GetRoot().DescendantTokens().Where(token => token.IsKind(SyntaxKind.IdentifierToken)).Select(token => token.ValueText)];

			missing.AddRange(kernel.Where(name => !identifiers.Contains(name)).Select(name => $"{file} never names {name}"));
		}

		Assert.IsEmpty(missing, string.Join("\n", missing));
	}

	// The constants file, Objects.h, the plugin scripts and the NG command definitions are read in one place, whoever asks.
	[TestMethod]
	public void TheProjectInputs_AreReadInTheEnvironmentLoaderAlone()
	{
		(string Call, string[] AllowedIn)[] reads =
		[
			("ConstantsFileReader.Read", ["IrisScript.Core/Project/ProjectEnvironmentLoader.cs", "IrisScript.LanguageService/Reference/IrisScriptReference.cs"]),
			("ConstantsFile.Load", ["IrisScript.Core/Constants/ConstantsFileReader.cs"]),
			("PluginDiscovery.Discover", ["IrisScript.Core/Project/ProjectEnvironmentLoader.cs"]),
			("NgCommandCatalog.Parse", ["IrisScript.Core/Project/ProjectEnvironmentLoader.cs"]),
		];

		string[] objectsHLoaders = ["IrisScript.Core/Project/ProjectEnvironmentLoader.cs"];
		var offenders = new List<string>();

		foreach (LibrarySource source in LibrarySources())
		{
			string text = source.Tree.GetRoot().ToString();

			foreach ((string call, string[] allowed) in reads)
			{
				if (text.Contains(call + "(", StringComparison.Ordinal) && !allowed.Contains(source.Path))
					offenders.Add($"{source.Path} calls {call}");
			}

			if (text.Contains("new ObjectsHCatalog(", StringComparison.Ordinal) && !objectsHLoaders.Contains(source.Path))
				offenders.Add($"{source.Path} builds an ObjectsHCatalog");
		}

		Assert.IsEmpty(offenders, "An input of the project is read outside the environment loader:\n" + string.Join("\n", offenders));
	}

	private static List<LibrarySource> LibrarySources()
	{
		var sources = new List<LibrarySource>();

		foreach (string project in s_libraryProjects)
		{
			string root = RepositoryPaths.Below(project);

			foreach (string file in Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
			{
				string relative = RepositoryPaths.Relative(file);

				if (relative.Contains("/obj/", StringComparison.Ordinal) || relative.Contains("/bin/", StringComparison.Ordinal))
					continue;

				sources.Add(new LibrarySource(relative, CSharpSyntaxTree.ParseText(File.ReadAllText(file))));
			}
		}

		return sources;
	}

	private sealed record LibrarySource(string Path, SyntaxTree Tree);
}
