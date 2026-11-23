using System.Text;
using IrisScript.Kernel.Infrastructure;
using IrisScript.Kernel.Runtime;

namespace IrisScript.Tests.Support;

/// <summary>A disposable classic project on disk: a script folder to compile and an engine folder that receives the outputs.</summary>
/// <remarks>
/// It holds the files as the bytes a test gives, so a golden input reaches the compiler untouched.
/// </remarks>
internal sealed class ClassicWorkspace : IDisposable
{
	private readonly string _root = Path.Combine(TestWorkspace.TempRoot, Guid.NewGuid().ToString("N"));

	private ClassicWorkspace()
	{
		Directory.CreateDirectory(ScriptDirectory);
		Directory.CreateDirectory(EngineDirectory);
	}

	/// <summary>Gets the folder that holds the script and the language files.</summary>
	public string ScriptDirectory => Path.Combine(_root, "script");

	/// <summary>Gets the folder that receives the compiled outputs.</summary>
	public string EngineDirectory => Path.Combine(_root, "engine");

	/// <summary>Gets the dialect of the compile, which is TR4 unless the workspace was made for another.</summary>
	public IrisScriptDialect Dialect { get; private init; } = IrisScriptDialect.Tr4;

	/// <summary>Gets the options of a compile of this workspace.</summary>
	public IrisScriptCompilerOptions Options => IrisScriptCompilerOptions.CreateDefaults(Dialect, EngineDirectory, ScriptDirectory);

	/// <summary>Gives the text of a language file with the strings given, padded to the number of strings that the engine of the dialect reads.</summary>
	/// <remarks>
	/// The filler strings come last, in <c>[PCStrings]</c>, so the indexes of the strings given stay as they are.
	/// </remarks>
	public static string EnglishFor(IrisScriptDialect dialect, params string[] strings)
	{
		int total = DialectProfile.For(dialect).Classic.LanguageStringCount;
		string text = "[Strings]\r\n" + string.Concat(strings.Select(line => line + "\r\n"));

		if (total <= strings.Length)
			return text;

		return text + "[PCStrings]\r\n" + string.Concat(Enumerable.Range(strings.Length, total - strings.Length).Select(index => FormattableString.Invariant($"Filler {index}\r\n")));
	}

	/// <summary>Creates a TR4 workspace that holds <c>Script.txt</c> and the language files given.</summary>
	public static ClassicWorkspace Create(string script, params (string Name, string Content)[] languageFiles) =>
		CreateFor(IrisScriptDialect.Tr4, script, languageFiles);

	/// <summary>Creates a workspace of a dialect that holds <c>Script.txt</c> and the language files given.</summary>
	public static ClassicWorkspace CreateFor(IrisScriptDialect dialect, string script, params (string Name, string Content)[] languageFiles)
	{
		var workspace = new ClassicWorkspace { Dialect = dialect };
		workspace.WithText("Script.txt", script);

		foreach ((string name, string content) in languageFiles)
			workspace.WithText(name, content);

		return workspace;
	}

	/// <summary>Creates a workspace from the folder of a golden input, copying each file byte for byte.</summary>
	public static ClassicWorkspace CreateFrom(string inputDirectory)
	{
		var workspace = new ClassicWorkspace();

		foreach (string path in Directory.GetFiles(inputDirectory))
			File.Copy(path, Path.Combine(workspace.ScriptDirectory, Path.GetFileName(path)));

		return workspace;
	}

	/// <summary>Writes a text file to the script folder in Latin-1, which keeps each character below U+0100 as its byte.</summary>
	public ClassicWorkspace WithText(string name, string content)
	{
		File.WriteAllBytes(Path.Combine(ScriptDirectory, name), Encoding.Latin1.GetBytes(content));
		return this;
	}

	/// <summary>Compiles the workspace and returns the result with its diagnostics.</summary>
	public CompileResult Compile() => new IrisScriptCompiler { ConciseLogging = true }.Compile(Options);

	/// <summary>Analyzes the workspace in memory, which writes no file.</summary>
	public AnalysisResult Analyze() => new IrisScriptCompiler { ConciseLogging = true }.Analyze(Options);

	/// <summary>Reads an output of the engine folder, matching the name without regard to case.</summary>
	public byte[] ReadOutput(string name)
	{
		string path = Directory.GetFiles(EngineDirectory).Single(file => Path.GetFileName(file).IgnoreCaseEquals(name));
		return File.ReadAllBytes(path);
	}

	/// <summary>Lists the file names of the engine folder, in order.</summary>
	public IReadOnlyList<string> OutputNames() =>
		[.. Directory.GetFiles(EngineDirectory).Select(path => Path.GetFileName(path)).Order(StringComparer.OrdinalIgnoreCase)];

	/// <summary>Deletes the workspace.</summary>
	public void Dispose()
	{
		try
		{
			if (Directory.Exists(_root))
				Directory.Delete(_root, true);
		}
		catch (IOException) { }
		catch (UnauthorizedAccessException) { }
	}
}
