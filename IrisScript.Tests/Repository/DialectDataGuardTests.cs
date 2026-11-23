using System.Text.RegularExpressions;

namespace IrisScript.Tests.Repository;

/// <summary>
/// Holds the dialects to data: the library names a dialect in its profile, its rules and its command delta, and in no step
/// that branches on it, so a new dialect is a new entry of that data. The options factory takes the dialect from its caller.
/// </summary>
[TestClass]
[TestCategory("Repository")]
public sealed partial class DialectDataGuardTests
{
	private static readonly string[] s_sourceFolders = ["IrisScript.Compiler", "IrisScript.Cli", "IrisScript.Core", "IrisScript.LanguageService"];

	/// <summary>The files that declare the dialects, which may name every one of them.</summary>
	private static readonly string[] s_declarations =
	[
		"IrisScript.Core/Kernel/Runtime/ClassicCommandSet.cs",
		"IrisScript.Core/Kernel/Runtime/ClassicRules.cs",
		"IrisScript.Core/Kernel/Runtime/IrisScriptDialect.cs",
		"IrisScript.Core/Kernel/Runtime/DialectProfile.cs",
	];

	[TestMethod]
	public void Dialects_AreNamedOnlyWhereTheirDataLives()
	{
		var findings = new List<string>();

		foreach (string folder in s_sourceFolders)
		{
			string root = RepositoryPaths.Below(folder);

			foreach (string path in RepositoryPaths.SourceFilesBelow(root))
			{
				string file = $"{folder}/{Path.GetRelativePath(root, path).Replace('\\', '/')}";

				if (s_declarations.Contains(file))
					continue;

				findings.AddRange(Findings(File.ReadAllLines(path)).Select(line => $"{file}: {line.Trim()}"));
			}
		}

		Assert.IsEmpty(findings, "A step names a dialect, so it branches on it instead of reading the profile:" + Environment.NewLine + string.Join(Environment.NewLine, findings));
	}

	[TestMethod]
	public void Scan_CatchesEachWayToBranchOnADialect()
	{
		string[] branches =
		[
			"if (options.Dialect == IrisScriptDialect.Trng)",
			"if (profile.Dialect is IrisScriptDialect.Tr4 or IrisScriptDialect.Tr5)",
			"switch (rules.CommandSet) { case ClassicCommandSet.Tr5: break; }",
			"if (run.Dialect == DialectProfile.Tr4)",
			"if (rules == ClassicRules.Tr5)",
			"if ((int)dialect == 2)",
			"if (dialect == (IrisScriptDialect)2)",
			"if (profile.Name == \"TR5\")",
			"bool ng = name.Equals(\"TRNG\", StringComparison.Ordinal);",

			// The options factory takes the dialect from its caller, so a host that writes one there has chosen it for every run.
			"var options = IrisScriptCompilerOptions.CreateDefaults(IrisScriptDialect.Tr4, engineDirectoryPath, scriptDirectoryPath);",
		];

		foreach (string branch in branches)
			Assert.HasCount(1, Findings([branch]).ToArray(), branch);
	}

	[TestMethod]
	public void Scan_AcceptsTheWaysTheDataNamesADialect()
	{
		string[] data =
		[
			"/// <see cref=\"IrisScriptDialect.Tr4\"/> compiles what script.exe compiles.",
			"public IrisScriptDialect Dialect { get; init; } = IrisScriptDialect.Trng;",
			"internal DialectProfile Dialect { get; init; } = DialectProfile.Trng;",
			"public IrisScriptLanguageService(IrisScriptDialect dialect = IrisScriptDialect.Trng)",
			"CommandLineParser.CreateOptions(IrisScriptDialect.Trng, engineDirectoryPath, scriptDirectory);",
			"[ClassicCommandSet.Tr5] = new()",
		];

		Assert.IsEmpty(Findings(data).ToArray());
	}

	/// <summary>Finds the lines that name a dialect, its command set or its rules in code, outside a comment and the lines of data.</summary>
	private static IEnumerable<string> Findings(IEnumerable<string> lines) =>
		lines.Where(line => !Comment().IsMatch(line) && !Data().IsMatch(line) && Branch().IsMatch(line));

	[GeneratedRegex(@"^\s*//")]
	private static partial Regex Comment();

	/// <summary>A default value, the one host that names the dialect of its options and a key of the command delta, which hold the data and branch on nothing.</summary>
	[GeneratedRegex(
		@"(?<![=!<>])=\s*(IrisScriptDialect|DialectProfile)\.Trng\s*[;,)]|^\s*(public|internal)\s+\w+\s+Dialect\s*\{|CreateOptions\(IrisScriptDialect\.\w+,|^\s*\[ClassicCommandSet\.\w+\]\s*=\s*new"
	)]
	private static partial Regex Data();

	[GeneratedRegex(@"\bIrisScriptDialect\.\w+|\bClassicCommandSet\.\w+|\bClassicRules\.(Trng|Tr4|Tr5)\b|\bDialectProfile\.(Trng|Tr4|Tr5)\b|\(IrisScriptDialect\)|\(int\)\s*\w*[dD]ialect|""(TR4|TR5|TRNG)""")]
	private static partial Regex Branch();
}
