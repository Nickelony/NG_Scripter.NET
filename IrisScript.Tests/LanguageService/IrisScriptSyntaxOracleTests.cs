using IrisScript.Kernel.Diagnostics;
using IrisScript.Kernel.Runtime;
using IrisScript.Kernel.Syntax;
using IrisScript.LanguageService;
using IrisScript.LanguageService.Syntax;
using IrisScript.Model;
using IrisScript.Script;
using IrisScript.Tests.Support;

namespace IrisScript.Tests.LanguageService;

/// <summary>
/// Holds the logical lines of the language service to the compiler's, on every script file of the checked-in fixture workspaces: the
/// compiler is the oracle, so a rule the service copies cannot drift from it unseen.
/// </summary>
/// <remarks>
/// Both sides read a file alone, so an include line is a line of the stream and no file opens. A file the compiler cannot read to its
/// end is out of the comparison, because its stream stops where the error is.
/// </remarks>
[TestClass]
[TestCategory("IO")]
public sealed class IrisScriptSyntaxOracleTests
{
	private const string CommentShapesScript =
		"[Level]\r\n"
		+ "Cut= 8 // first ; second\r\n"
		+ "Cut= 9 // first // second\r\n"
		+ "ResetHUB= 6 // a trailing comment\r\n"
		+ "Legend= A legend // note ; more\r\n";

	[TestMethod]
	[DynamicData(nameof(FixtureWorkspaces.Names), typeof(FixtureWorkspaces))]
	public void LogicalLines_OfEachScriptFile_AreTheCompilersCommandLines(string workspaceName)
	{
		string[] files = ScriptFilesOf(FixtureWorkspaces.DirectoryOf(workspaceName));
		string scriptDirectory = DirectoryOf(files[0]);

		var differences = new List<string>();
		int compared = 0;

		foreach (string file in files)
		{
			if (CompilerLines(file, scriptDirectory) is not { } expected)
				continue;

			compared++;
			differences.AddRange(Differences(workspaceName + ":" + Path.GetFileName(file), expected, ServiceLines(file)));
		}

		Assert.IsGreaterThan(0, compared, $"{workspaceName}: the compiler read no script file to its end, so nothing was compared.");
		Assert.IsEmpty(differences, "The service reads lines the compiler reads another way:\n" + string.Join("\n", differences));
	}

	// The corpus scripts can hold no argument that the compiler reads as text and the output ignores, so the shape that tells "a ; first,
	// else //" from "the earlier of the two" is held here, in a script read alone, where nothing is compiled.
	[TestMethod]
	public void LogicalLines_OfACommentBeforeASemicolon_AreTheCompilersCommandLines()
	{
		string directory = Path.Combine(TestWorkspace.TempRoot, "oracle-" + Guid.NewGuid().ToString("N"));
		string file = Path.Combine(directory, CompilerFileNames.ScriptTxt);
		var overlay = new VirtualFileSystem(new Dictionary<string, string> { [file] = CommentShapesScript });

		List<(int Line, string Text)>? expected = CompilerLines(file, directory, overlay);

		Assert.IsNotNull(expected, "The compiler cannot read the script.");

		// The compiler keeps the text before a ';' as it is, a '//' included, and cuts at a '//' only in a line without a ';'.
		string[] compilerTexts = [.. expected.Select(line => line.Text)];

		CollectionAssert.Contains(compilerTexts, "Command Cut= [8 // first]");
		CollectionAssert.Contains(compilerTexts, "Command Cut= [9]");
		CollectionAssert.Contains(compilerTexts, "Command ResetHUB= [6]");
		CollectionAssert.Contains(compilerTexts, "Command Legend= [A legend // note]");

		IEnumerable<string> differences = Differences("comment shapes", expected, ServiceLines(file, overlay));

		Assert.IsEmpty(differences, "The service reads lines the compiler reads another way:\n" + string.Join("\n", differences));
	}

	// The compiler reads the sections of a script by the kernel's headers and finds the span of each argument for its diagnostics by the
	// kernel's lexer, so the service's sections and argument ranges are the compiler's on every script file of the fixtures.
	[TestMethod]
	[DynamicData(nameof(FixtureWorkspaces.Names), typeof(FixtureWorkspaces))]
	public void SectionsAndArgumentSpans_OfEachScriptFile_AreTheCompilers(string workspaceName)
	{
		string[] files = ScriptFilesOf(FixtureWorkspaces.DirectoryOf(workspaceName));
		string scriptDirectory = DirectoryOf(files[0]);

		var differences = new List<string>();

		foreach (string file in files)
		{
			if (CompilerSourceLines(file, scriptDirectory) is not { } lines)
				continue;

			IrisScriptDocument document = ParseForService(file);
			string name = workspaceName + ":" + Path.GetFileName(file);

			string[] compilerSections =
			[
				.. lines
					.Where(line => ScriptSectionHeaders.Find(line.Text) != ScriptSectionType.None)
					.Select(line => $"{line.Source.Location.Line} {ScriptSectionKinds.From(ScriptSectionHeaders.Find(line.Text))}"),
			];

			string[] serviceSections = [.. document.Sections.Select(section => $"{section.HeaderRange.Start.Line + 1} {section.Kind}")];

			Assert.AreSequenceEqual(compilerSections, serviceSections, name);

			differences.AddRange(ArgumentSpanDifferences(name, lines, document, out _));
		}

		Assert.IsEmpty(differences, "The service reads argument spans the compiler reads another way:\n" + string.Join("\n", differences));
	}

	// The comparison says nothing about spans it never meets, so the fixtures must hold a good many located arguments.
	[TestMethod]
	public void Fixtures_HoldManyLocatedArguments()
	{
		int compared = 0;

		foreach (string name in FixtureWorkspaces.Names().Select(row => (string)row[0]))
		{
			string[] files = ScriptFilesOf(FixtureWorkspaces.DirectoryOf(name));

			foreach (string file in files.Distinct(StringComparer.OrdinalIgnoreCase))
			{
				if (CompilerSourceLines(file, DirectoryOf(files[0])) is not { } lines)
					continue;

				_ = ArgumentSpanDifferences(name, lines, ParseForService(file), out int count);
				compared += count;
			}
		}

		Assert.IsGreaterThan(1000, compared, "The fixtures hold too few located arguments to prove anything.");
	}

	private static List<string> ArgumentSpanDifferences(
		string name,
		List<(ScriptSourceLine Source, string Text)> lines,
		IrisScriptDocument document,
		out int compared
	)
	{
		var differences = new List<string>();
		compared = 0;

		foreach ((ScriptSourceLine source, string text) in lines)
		{
			if (text.StartsWith('[') || text.StartsWith('#'))
				continue;

			(string command, List<string> arguments) = ScriptLineLexer.ParseCommandLine(text);

			if (command.Length == 0 || IsRawTextCommand(command))
				continue;

			var commandLine = new ScriptCommandLine(text, source.SourceText, command, arguments, source.Location);
			int line = (source.Location.Line ?? 0) - 1;
			SyntaxLine? service = document.Lines.FirstOrDefault(candidate => candidate.Kind == SyntaxLineKind.Command && candidate.Range.Start.Line == line);

			// A line that a > continues holds one range over several lines, which the compiler's first physical line does not.
			if (service is null || service.Range.End.Line != line || service.Arguments.Count != arguments.Count)
				continue;

			for (int index = 0; index < arguments.Count; index++)
			{
				SourceLocation located = commandLine.ArgumentLocation(index);

				// An argument that the source does not write as is, because the parse collapsed it, is located as the whole line.
				if (located.Column == 0 && located.Length == 0)
					continue;

				ScriptRange range = service.Arguments[index].Range;
				compared++;

				if (range.Start.Line != line || range.Start.Character != located.Column || range.End.Character - range.Start.Character != located.Length)
					differences.Add($"{name}, line {line + 1}, argument {index}: compiler {located.Column}+{located.Length}, service {range.Start.Character}-{range.End.Character}");
			}
		}

		return differences;
	}

	private static IrisScriptDocument ParseForService(string file)
	{
		string text = VirtualFileSystem.ReadAllText(file, overlay: null, out _);

		Assert.IsTrue(EndOfFileMark.TryCut(text, out text, out _), $"{file}: text follows a Ctrl-Z.");

		return IrisScriptDocument.Parse(text);
	}

	/// <summary>Reads a file with the compiler's source loader, and gives each non-blank line with its normalized text.</summary>
	private static List<(ScriptSourceLine Source, string Text)>? CompilerSourceLines(string file, string scriptDirectory)
	{
		var loader = new ScriptSourceLoader(new CompilationRun(conciseLogging: true), scriptPath: file, scriptDirectory, overlay: null);
		var lines = new List<(ScriptSourceLine Source, string Text)>();

		while (loader.HasPendingFiles)
		{
			if (!loader.TryReadNext(out ScriptSourceLine? source))
				return loader.Error is null ? lines : null;

			string text = ScriptLineText.Normalize(source.Text);

			if (!string.IsNullOrWhiteSpace(text))
				lines.Add((source, text));
		}

		return lines;
	}

	// The fixtures hold the shapes the rules cover, so the oracle is only worth its name when it has seen them.
	[TestMethod]
	public void Fixtures_HoldTheShapesTheRulesCover()
	{
		string[] lines =
		[
			.. FixtureWorkspaces
				.Names()
				.Select(row => (string)row[0])
				.SelectMany(name => ScriptFilesOf(FixtureWorkspaces.DirectoryOf(name)).Distinct(StringComparer.OrdinalIgnoreCase))
				.SelectMany(file => CompilerLines(file, DirectoryOf(file)) ?? [])
				.Select(line => line.Text),
		];

		string[] shapes = ["Header ", "Include ", "Define ", "FirstId ", "Command Name= [", "Command Legend= [", "Command Fog= ["];

		foreach (string shape in shapes)
			Assert.IsTrue(lines.Any(line => line.StartsWith(shape, StringComparison.Ordinal)), $"No fixture line is of the shape '{shape}'.");
	}

	// The oracle reads a file as the compiler does: its bytes by its byte-order mark, cut at a Ctrl-Z. The service takes the text an
	// editor holds, where a Ctrl-Z is text, so the cut is the host's step and the test applies it as a host reading a file does.
	private static List<(int Line, string Text)> ServiceLines(string file, VirtualFileSystem? overlay = null)
	{
		string text = VirtualFileSystem.ReadAllText(file, overlay, out _);

		Assert.IsTrue(EndOfFileMark.TryCut(text, out text, out _), $"{file}: text follows a Ctrl-Z.");

		var document = IrisScriptDocument.Parse(text);

		return [.. document.Lines.Select(line => (line.Range.Start.Line + 1, DescribeService(line)))];
	}

	// The service's texts only collapse whitespace here. ScriptLineText.Normalize would cut a comment as well, and a service that read
	// a comment as text would then pass, because the second cut would hide it.
	private static string CollapseSpaces(string text) =>
		string.Join(' ', text.Replace('	', ' ').Split(' ', StringSplitOptions.RemoveEmptyEntries));

	private static string DescribeService(SyntaxLine line)
	{
		string payload = CollapseSpaces(string.Join(' ', line.Arguments.Select(argument => argument.Text)));

		return line.Kind switch
		{
			SyntaxLineKind.SectionHeader => "Header " + CollapseSpaces(line.Name),
			SyntaxLineKind.Include => "Include " + payload,
			SyntaxLineKind.Define => "Define " + payload,
			SyntaxLineKind.FirstId => "FirstId " + payload,
			SyntaxLineKind.Command => Command(
				CollapseSpaces(line.Name),
				[.. line.Arguments.Select(argument => CollapseSpaces(argument.Text))]
			),
			_ => "Invalid",
		};
	}

	/// <summary>
	/// Reads a file with the compiler's source loader and normalizes each line as the parse does, or gives <see langword="null"/> when
	/// the read fails.
	/// </summary>
	private static List<(int Line, string Text)>? CompilerLines(string file, string scriptDirectory, VirtualFileSystem? overlay = null)
	{
		var loader = new ScriptSourceLoader(new CompilationRun(conciseLogging: true), scriptPath: file, scriptDirectory, overlay);
		var lines = new List<(int Line, string Text)>();

		while (loader.HasPendingFiles)
		{
			if (!loader.TryReadNext(out ScriptSourceLine? source))
				return loader.Error is null ? lines : null;

			string text = ScriptLineText.Normalize(source.Text);

			if (!string.IsNullOrWhiteSpace(text))
				lines.Add((source.Location.Line ?? 0, DescribeCompiler(text)));
		}

		return lines;
	}

	private static string DescribeCompiler(string text)
	{
		if (text.StartsWith('['))
			return "Header " + text;

		if (ScriptDirectives.Is(text, ScriptDirective.Include))
			return "Include " + ScriptLineText.Normalize(PayloadOf(text, ScriptDirectives.Include).Replace("\"", string.Empty));

		if (ScriptDirectives.Is(text, ScriptDirective.Define))
			return "Define " + PayloadOf(text, ScriptDirectives.Define);

		if (ScriptDirectives.Is(text, ScriptDirective.FirstId))
			return "FirstId " + PayloadOf(text, ScriptDirectives.FirstId);

		if (text.StartsWith('#'))
			return "Invalid";

		(string command, List<string> arguments) = ScriptLineLexer.ParseCommandLine(text);

		// Both sides reject a line that names no command: the compiler for lack of a name before its '=', the service for lack of both.
		if (command is "" or "=")
			return "Invalid";

		// The compiler reads the text after the '=' of these two as one argument, whatever commas it holds.
		if (IsRawTextCommand(command))
			arguments = [ScriptLineLexer.GetRawRemainder(text)];

		return Command(command, [.. arguments]);
	}

	private static string DirectoryOf(string file)
	{
		string? directory = Path.GetDirectoryName(file);

		Assert.IsNotNull(directory, $"{file} has no folder.");

		return directory;
	}

	private static string PayloadOf(string text, string directive) => text[directive.Length..].Trim();

	private static bool IsRawTextCommand(string command) =>
		command.Equals(ClassicCommandCatalog.NameCommand, StringComparison.OrdinalIgnoreCase)
		|| command.Equals(ClassicCommandCatalog.LegendCommand, StringComparison.OrdinalIgnoreCase);

	private static string Command(string name, string[] arguments) => $"Command {name} [{string.Join("|", arguments)}]";

	/// <summary>
	/// Lists the files the compiler reads from a workspace's <c>Script.txt</c>, the script first, or only the script when the
	/// compiler stops before the end.
	/// </summary>
	private static string[] ScriptFilesOf(string workspace)
	{
		var unit = new UnitRun();
		string scriptDirectory = unit.Run.PathResolver.ResolveFullPath(Path.Combine(workspace, "script"));
		string scriptFile = unit.Run.PathResolver.ResolveFullPath(Path.Combine(scriptDirectory, CompilerFileNames.ScriptTxt));

		ScriptSource? source = unit.CreateScriptParser().ReadSource(scriptFile, scriptDirectory, overlay: null, CancellationToken.None);

		Assert.IsNotNull(source, $"{scriptFile} is not a file the compiler reads.");

		return
		[
			scriptFile,
			.. source.Files.Select(file => file.FilePath).Where(path => path != scriptFile).Distinct(StringComparer.OrdinalIgnoreCase),
		];
	}

	// A line is told by its first physical line, so a line one side reads and the other does not shows by itself.
	private static IEnumerable<string> Differences(string key, List<(int Line, string Text)> expected, List<(int Line, string Text)> actual)
	{
		ILookup<int, string> compiler = expected.ToLookup(line => line.Line, line => line.Text);
		ILookup<int, string> service = actual.ToLookup(line => line.Line, line => line.Text);

		foreach (int line in compiler.Select(group => group.Key).Union(service.Select(group => group.Key)).Order())
		{
			string compilerText = compiler[line].FirstOrDefault() ?? "(none)";
			string serviceText = service[line].FirstOrDefault() ?? "(none)";

			if (compilerText != serviceText || compiler[line].Count() != service[line].Count())
				yield return $"{key}, line {line}:{Environment.NewLine}    compiler: {compilerText}{Environment.NewLine}    service:  {serviceText}";
		}
	}
}
