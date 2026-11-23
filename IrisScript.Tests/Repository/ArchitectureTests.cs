using System.Text.RegularExpressions;
using System.Xml.Linq;
using IrisScript.Cli;

namespace IrisScript.Tests.Repository;

/// <summary>
/// Holds the library to the layer rules and the public surface that <c>docs/ARCHITECTURE.md</c> owns, so a breach fails
/// the suite.
/// </summary>
/// <remarks>
/// The scan reads text, so a <c>IrisScript.*</c> namespace in a <c>using</c>, a qualified name,
/// a <c>cref</c> or a comment is a reference, and so is the name of a type of the root namespace.
/// </remarks>
[TestClass]
[TestCategory("Fast")]
public sealed partial class ArchitectureTests
{
	/// <summary>Layer name of a source folder (first path segment under the library root).</summary>
	internal static readonly Dictionary<string, string> s_folderLayers = new(StringComparer.Ordinal)
	{
		["Kernel"] = "Kernel",
		["Model"] = "Model",
		["Plugins"] = "Plugins",
		["Language"] = "Language",
		["Constants"] = "Constants",
		["Ng"] = "NG",
		["Script"] = "Script",
		["Project"] = "Project",
		["Pipeline"] = "Pipeline",
		["Hosting"] = "Hosting",
	};

	/// <summary>The core project, which holds the layers that the language service shares with the compiler.</summary>
	internal const string CoreProject = "IrisScript.Core";

	/// <summary>The compiler project, which keeps the pipeline and the hosting on top of the core.</summary>
	internal const string CompilerProject = "IrisScript.Compiler";

	/// <summary>Project of a layer: the core holds every layer the language service reads, the compiler the two above them.</summary>
	internal static readonly Dictionary<string, string> s_layerProjects = new(StringComparer.Ordinal)
	{
		["Kernel"] = CoreProject,
		["Model"] = CoreProject,
		["Plugins"] = CoreProject,
		["Language"] = CoreProject,
		["Constants"] = CoreProject,
		["NG"] = CoreProject,
		["Script"] = CoreProject,
		["Project"] = CoreProject,
		["Pipeline"] = CompilerProject,
		["Hosting"] = CompilerProject,
	};

	/// <summary>Allowed namespace-reference edges: layer -> layers it may reference.</summary>
	internal static readonly Dictionary<string, string[]> s_allowedEdges = new(StringComparer.Ordinal)
	{
		["Kernel"] = [],
		["Model"] = ["Kernel"],
		["Plugins"] = ["Kernel", "Model"],
		["Language"] = ["Kernel", "Model"],
		["Constants"] = ["Kernel", "Model", "Plugins"],
		["NG"] = ["Kernel", "Model", "Constants", "Plugins"],
		["Script"] = ["Kernel", "Model", "Constants"],
		["Project"] = ["Kernel", "Model", "Plugins", "Constants", "NG"],
		["Pipeline"] = ["Kernel", "Model", "Plugins", "Language", "Constants", "NG", "Script", "Project"],
		["Hosting"] = ["Kernel", "Pipeline", "Project"],
	};

	/// <summary>
	/// Allowed namespace-reference edges between the Kernel's folders: folder -> folders it may reference.
	/// </summary>
	internal static readonly Dictionary<string, string[]> s_kernelEdges = new(StringComparer.Ordinal)
	{
		["Text"] = [],
		["Numerics"] = [],
		["Diagnostics"] = [],
		["Infrastructure"] = ["Diagnostics", "Text"],
		["Syntax"] = ["Infrastructure", "Runtime", "Text"],
		["Runtime"] = ["Diagnostics", "Infrastructure", "Numerics", "Text"],
	};

	/// <summary>
	/// The namespaces of the public surface: a public type declares its folder's namespace
	/// when it is one of these, and the root namespace otherwise.
	/// </summary>
	internal static readonly string[] s_publicNamespaces = ["IrisScript", "IrisScript.Hosting"];

	/// <summary>The public types of the embedding surface, by full name.</summary>
	internal static readonly string[] s_publicTypes =
	[
		"IrisScript.AnalysisResult",
		"IrisScript.IrisScriptDialect",
		"IrisScript.CompileResult",
		"IrisScript.CompilerDiagnostic",
		"IrisScript.DiagnosticIds",
		"IrisScript.DiagnosticSeverity",
		"IrisScript.Hosting.CompilationHost",
		"IrisScript.Hosting.DiagnosticsResult",
		"IrisScript.Hosting.IDiagnosticsProvider",
		"IrisScript.LogEntry",
		"IrisScript.LogEntryProducedEventArgs",
		"IrisScript.LogSeverity",
		"IrisScript.MainLanguageSelector",
		"IrisScript.ProjectEnvironment",
		"IrisScript.IrisScriptCompiler",
		"IrisScript.IrisScriptCompilerOptions",
		"IrisScript.VirtualFileSystem",
	];

	/// <summary>
	/// The files of the publication stage, which write files and so list their folders afresh.
	/// <c>IrisScriptCompiler.cs</c> holds the publication path, and it names no resolver but the uncached one.
	/// </summary>
	private static readonly string[] s_publicationFiles =
	[
		Path.Combine("Pipeline", "OutputPublisher.cs"),
		Path.Combine("Pipeline", "OutputStaging.cs"),
		Path.Combine("Pipeline", "IrisScriptCompiler.cs"),
	];

	/// <summary>
	/// Maps a Kernel namespace to its folder, the third namespace segment; any other namespace maps
	/// to <see langword="null"/>.
	/// </summary>
	private static string? ResolveKernelFolder(string namespaceName)
	{
		string[] segments = namespaceName.Split('.');
		return segments.Length >= 3 && segments[0] == "IrisScript" && segments[1] == "Kernel" ? segments[2] : null;
	}

	/// <summary>Maps a namespace to its layer using segment-wise prefix matching.</summary>
	private static string? ResolveLayer(string namespaceName)
	{
		string[] segments = namespaceName.Split('.');

		if (segments.Length < 2 || segments[0] != "IrisScript")
			return null;

		return s_folderLayers.TryGetValue(segments[1], out string? layer) ? layer : null;
	}

	/// <summary>
	/// A library source, with the project that holds it, the Kernel folder its path names, if any, and the public types it
	/// declares.
	/// </summary>
	private sealed record SourceFile(
		string Path,
		string RelativePath,
		string Project,
		string Layer,
		string? KernelFolder,
		string Namespace,
		string[] PublicTypes,
		string Text
	);

	// The core and the compiler together hold the library, and a path is relative to the project that holds the file.
	private static List<SourceFile> LoadLibrarySources()
	{
		return
		[
			.. new[] { CoreProject, CompilerProject }.SelectMany(project =>
			{
				string projectRoot = RepositoryPaths.Below(project);

				return RepositoryPaths
					.SourceFilesBelow(projectRoot)
					.Select(path => ParseSource(path, Path.GetRelativePath(projectRoot, path), File.ReadAllText(path), project));
			}),
		];
	}

	private static SourceFile ParseSource(string path, string relativePath, string text, string project)
	{
		Match namespaceMatch = NamespaceDeclarationRegex().Match(text);
		string declaredNamespace = namespaceMatch.Success ? namespaceMatch.Groups[1].Value : "?";

		string[] segments = relativePath.Split(Path.DirectorySeparatorChar);
		string layer = s_folderLayers.TryGetValue(segments[0], out string? known) ? known : "?";
		string? kernelFolder = layer == "Kernel" && segments.Length > 2 ? segments[1] : null;
		string[] publicTypes = [.. PublicTypeRegex().Matches(text).Select(match => match.Groups[1].Value)];

		return new SourceFile(path, relativePath, project, layer, kernelFolder, Namespace: declaredNamespace, publicTypes, text);
	}

	private static List<string> ExtractNamespaceReferences(string text)
	{
		var references = new List<string>();

		foreach (Match match in NamespaceReferenceRegex().Matches(text))
			references.Add(match.Value);

		return references;
	}

	/// <summary>
	/// Finds the root-namespace types another file of the library names, which every file sees without a <c>using</c>,
	/// so the namespace scan cannot catch them.
	/// </summary>
	private static IEnumerable<SourceFile> RootTypeReferences(SourceFile source, List<SourceFile> sources)
	{
		foreach (SourceFile declaring in sources.Where(other => other.Namespace == "IrisScript" && other.Path != source.Path))
		{
			if (declaring.PublicTypes.Any(type => Regex.IsMatch(source.Text, $@"\b{type}\b")))
				yield return declaring;
		}
	}

	[TestMethod]
	public void LibrarySources_LiveInKnownLayers_WithMatchingNamespaces()
	{
		List<string> findings = FindNamespaceFindings(LoadLibrarySources());

		Assert.IsEmpty(
			findings,

			"Every source file must live in a known layer folder and declare its folder's namespace, or the root one for a public type:\n"
				+ string.Join("\n", findings)
		);
	}

	private static List<string> FindNamespaceFindings(List<SourceFile> sources)
	{
		var findings = new List<string>();

		foreach (SourceFile source in sources)
		{
			if (source.Layer == "?")
			{
				findings.Add($"{source.RelativePath}: file is outside every known layer folder ({string.Join(", ", s_folderLayers.Keys)}).");
				continue;
			}

			if (s_layerProjects[source.Layer] != source.Project)
				findings.Add($"{source.RelativePath}: the {source.Layer} layer belongs to {s_layerProjects[source.Layer]}, not to {source.Project}.");

			string directory = Path.GetDirectoryName(source.RelativePath) ?? string.Empty;

			string folderNamespace =
				directory.Length == 0 ? "IrisScript" : "IrisScript." + directory.Replace(Path.DirectorySeparatorChar, '.');

			// A public type lives in a public namespace, so an embedder imports the surface and never a layer.
			string expectedNamespace =
				source.PublicTypes.Length > 0 && !s_publicNamespaces.Contains(folderNamespace, StringComparer.Ordinal)
					? "IrisScript"
					: folderNamespace;

			if (source.Namespace != expectedNamespace)
				findings.Add($"{source.RelativePath}: declared namespace '{source.Namespace}' must be '{expectedNamespace}'.");
		}

		return findings;
	}

	// The sample holds a file outside every layer, a namespace that is not its folder's, a public type in a layer namespace,
	// a layer in the other project, and the three forms that are right: an internal type in its folder, a public type in the root and one in Hosting.
	[TestMethod]
	public void FindNamespaceFindings_ReportsEachFileOutsideItsLayerOrNamespaceAndNothingElse()
	{
		List<SourceFile> sources =
		[
			Source(Path.Combine("Orphan", "Stray.cs"), "namespace IrisScript.Orphan;\n\ninternal sealed class Stray;"),
			Source(Path.Combine("Model", "Wrong.cs"), "namespace IrisScript.Ng;\n\ninternal sealed class Wrong;"),
			Source(Path.Combine("Pipeline", "Leaky.cs"), "namespace IrisScript.Pipeline;\n\npublic sealed class Leaky;"),
			Source(Path.Combine("Model", "Right.cs"), "namespace IrisScript.Model;\n\ninternal sealed class Right;"),
			Source(Path.Combine("Pipeline", "Facade.cs"), "namespace IrisScript;\n\npublic sealed class Facade;"),
			Source(Path.Combine("Hosting", "Host.cs"), "namespace IrisScript.Hosting;\n\npublic sealed class Host;"),
			Source(Path.Combine("Pipeline", "Stray.cs"), "namespace IrisScript.Pipeline;\n\ninternal sealed class Stray;", project: CoreProject),
		];

		Assert.AreSequenceEqual(
			[
				$"{Path.Combine("Orphan", "Stray.cs")}: file is outside every known layer folder ({string.Join(", ", s_folderLayers.Keys)}).",
				$"{Path.Combine("Model", "Wrong.cs")}: declared namespace 'IrisScript.Ng' must be 'IrisScript.Model'.",
				$"{Path.Combine("Pipeline", "Leaky.cs")}: declared namespace 'IrisScript.Pipeline' must be 'IrisScript'.",
				$"{Path.Combine("Pipeline", "Stray.cs")}: the Pipeline layer belongs to IrisScript.Compiler, not to IrisScript.Core.",
			],

			FindNamespaceFindings(sources)
		);
	}

	[TestMethod]
	public void LibraryReferences_RespectTheLayerEdgeTable()
	{
		List<string> findings = FindLayerBreaches(LoadLibrarySources());
		Assert.IsEmpty(findings, "Layer references must follow the allowed-edge table in docs/ARCHITECTURE.md:\n" + string.Join("\n", findings));
	}

	private static List<string> FindLayerBreaches(List<SourceFile> sources)
	{
		var findings = new List<string>();

		foreach (SourceFile source in sources)
		{
			if (source.Layer == "?")
				continue;

			foreach (SourceFile declaring in RootTypeReferences(source, sources))
			{
				if (declaring.Layer != source.Layer && !s_allowedEdges[source.Layer].Contains(declaring.Layer, StringComparer.Ordinal))
				{
					findings.Add(
						$"{source.RelativePath}: {source.Layer} must not reference {declaring.Layer} ('{string.Join(", ", declaring.PublicTypes)}')."
					);
				}
			}

			foreach (string reference in ExtractNamespaceReferences(source.Text))
			{
				string? targetLayer = ResolveLayer(reference);

				if (targetLayer is null)
				{
					findings.Add(
						$"{source.RelativePath}: reference to unknown namespace '{reference}' (add the folder to the layer map or move the type)."
					);

					continue;
				}

				if (targetLayer == source.Layer)
					continue;

				if (!s_allowedEdges[source.Layer].Contains(targetLayer, StringComparer.Ordinal))
					findings.Add($"{source.RelativePath}: {source.Layer} must not reference {targetLayer} ('{reference}').");
			}
		}

		return [.. findings.Distinct()];
	}

	// The sample holds a namespace of a layer the file may not reference, a root type of such a layer, a namespace of no layer,
	// the Kernel's reach for a layer above it, and an edge the table allows.
	[TestMethod]
	public void FindLayerBreaches_ReportsEachReferenceTheEdgeTableForbidsAndNothingElse()
	{
		List<SourceFile> sources =
		[
			Source(Path.Combine("Ng", "NgParser.cs"), "namespace IrisScript.Ng;\n\nusing IrisScript.Script;\n"),
			Source(Path.Combine("Ng", "Allowed.cs"), "namespace IrisScript.Ng;\n\nusing IrisScript.Constants;\n"),
			Source(Path.Combine("Model", "Uses.cs"), "namespace IrisScript.Model;\n\ninternal sealed class Uses { Facade _facade; }\n"),
			Source(Path.Combine("Model", "Odd.cs"), "namespace IrisScript.Model;\n\n// See IrisScript.Elsewhere.Thing.\n"),
			Source(Path.Combine("Kernel", "Text", "Reach.cs"), "namespace IrisScript.Kernel.Text;\n\nusing IrisScript.Model;\n"),
			Source(Path.Combine("Pipeline", "Facade.cs"), "namespace IrisScript;\n\npublic sealed class Facade;\n"),
		];

		Assert.AreSequenceEqual(
			[
				$"{Path.Combine("Ng", "NgParser.cs")}: NG must not reference Script ('IrisScript.Script').",
				$"{Path.Combine("Model", "Uses.cs")}: Model must not reference Pipeline ('Facade').",
				$"{Path.Combine("Model", "Odd.cs")}: reference to unknown namespace 'IrisScript.Elsewhere.Thing' (add the folder to the layer map or move the type).",
				$"{Path.Combine("Kernel", "Text", "Reach.cs")}: Kernel must not reference Model ('IrisScript.Model').",
			],

			FindLayerBreaches(sources)
		);
	}

	[TestMethod]
	public void KernelReferences_RespectTheKernelEdgeTable()
	{
		List<string> findings = FindKernelBreaches(LoadLibrarySources());
		Assert.IsEmpty(findings, "Kernel references must follow the Kernel edge table in docs/ARCHITECTURE.md:\n" + string.Join("\n", findings));
	}

	private static List<string> FindKernelBreaches(List<SourceFile> sources)
	{
		var findings = new List<string>();

		foreach (SourceFile source in sources.Where(source => source.Layer == "Kernel"))
		{
			string? folder = source.KernelFolder;

			if (folder is null || !s_kernelEdges.TryGetValue(folder, out string[]? allowed))
			{
				findings.Add($"{source.RelativePath}: file is outside every known Kernel folder ({string.Join(", ", s_kernelEdges.Keys)}).");
				continue;
			}

			foreach (SourceFile declaring in RootTypeReferences(source, sources).Where(declaring => declaring.KernelFolder is not null))
			{
				if (declaring.KernelFolder != folder && !allowed.Contains(declaring.KernelFolder, StringComparer.Ordinal))
				{
					findings.Add(
						$"{source.RelativePath}: Kernel/{folder} must not reference Kernel/{declaring.KernelFolder} ('{string.Join(", ", declaring.PublicTypes)}')."
					);
				}
			}

			foreach (string reference in ExtractNamespaceReferences(source.Text))
			{
				string? target = ResolveKernelFolder(reference);

				if (target is not null && target != folder && !allowed.Contains(target, StringComparer.Ordinal))
					findings.Add($"{source.RelativePath}: Kernel/{folder} must not reference Kernel/{target} ('{reference}').");
			}
		}

		return [.. findings.Distinct()];
	}

	// The sample holds a file outside every Kernel folder, a folder that reaches for one above it, a root type of such a folder,
	// and an edge the table allows.
	[TestMethod]
	public void FindKernelBreaches_ReportsEachKernelReferenceTheEdgeTableForbidsAndNothingElse()
	{
		const string text = "namespace IrisScript.Kernel.Text;\n\n";
		const string runtime = "namespace IrisScript.Kernel.Runtime;\n\n";

		List<SourceFile> sources =
		[
			Source(Path.Combine("Kernel", "Loose.cs"), "namespace IrisScript.Kernel;\n"),
			Source(Path.Combine("Kernel", "Text", "Reach.cs"), text + "using IrisScript.Kernel.Runtime;\n"),
			Source(Path.Combine("Kernel", "Text", "Holds.cs"), text + "internal sealed class Holds { Gauge _gauge; }\n"),
			Source(Path.Combine("Kernel", "Runtime", "Gauge.cs"), "namespace IrisScript;\n\npublic sealed class Gauge;\n"),
			Source(Path.Combine("Kernel", "Runtime", "Allowed.cs"), runtime + "using IrisScript.Kernel.Text;\n"),
		];

		Assert.AreSequenceEqual(
			[
				$"{Path.Combine("Kernel", "Loose.cs")}: file is outside every known Kernel folder ({string.Join(", ", s_kernelEdges.Keys)}).",
				$"{Path.Combine("Kernel", "Text", "Reach.cs")}: Kernel/Text must not reference Kernel/Runtime ('IrisScript.Kernel.Runtime').",
				$"{Path.Combine("Kernel", "Text", "Holds.cs")}: Kernel/Text must not reference Kernel/Runtime ('Gauge').",
			],

			FindKernelBreaches(sources)
		);
	}

	private static SourceFile Source(string relativePath, string text, string? project = null) =>
		ParseSource(relativePath, relativePath, text, project ?? ProjectOf(relativePath));

	// A sample file sits in the project that holds its layer, unless a test puts it elsewhere.
	private static string ProjectOf(string relativePath) =>
		s_folderLayers.TryGetValue(relativePath.Split(Path.DirectorySeparatorChar)[0], out string? layer)
			? s_layerProjects[layer]
			: CompilerProject;

	[TestMethod]
	public void AllowedEdges_FormAnAcyclicGraph()
	{
		// A cycle in a rule table itself would make the architecture unsatisfiable.
		List<string> cyclic = FindCycles(s_allowedEdges);
		Assert.IsEmpty(cyclic, "The allowed-edge table must stay acyclic. Layers in a cycle: " + string.Join(", ", cyclic));

		cyclic = FindCycles(s_kernelEdges);
		Assert.IsEmpty(cyclic, "The Kernel edge table must stay acyclic. Folders in a cycle: " + string.Join(", ", cyclic));
	}

	private static List<string> FindCycles(Dictionary<string, string[]> edges)
	{
		var visiting = new HashSet<string>(StringComparer.Ordinal);
		var visited = new HashSet<string>(StringComparer.Ordinal);
		var cyclic = new List<string>();

		void Visit(string node)
		{
			if (visited.Contains(node))
				return;

			if (!visiting.Add(node))
			{
				cyclic.Add(node);
				return;
			}

			foreach (string next in edges[node])
			{
				if (edges.ContainsKey(next))
					Visit(next);
			}

			visiting.Remove(node);
			visited.Add(node);
		}

		foreach (string node in edges.Keys)
			Visit(node);

		return cyclic;
	}

	// The sample holds a cycle of two layers and a layer that only reaches into it.
	[TestMethod]
	public void FindCycles_NamesTheLayerThatClosesACycle()
	{
		var edges = new Dictionary<string, string[]>(StringComparer.Ordinal)
		{
			["Entry"] = ["Left"],
			["Left"] = ["Right"],
			["Right"] = ["Left"],
		};

		Assert.AreSequenceEqual(["Left"], FindCycles(edges));
	}

	[TestMethod]
	public void PublicTypes_AreTheDocumentedEmbeddingSurface()
	{
		string[] actual =
		[
			.. typeof(IrisScriptCompilerOptions)
				.Assembly.GetExportedTypes()
				.Concat(typeof(IrisScriptCompiler).Assembly.GetExportedTypes())
				.Select(type => type.FullName ?? type.Name)
				.Order(StringComparer.Ordinal),
		];

		string[] differences =
		[
			.. Differences(subject: "Public types", left: s_publicTypes, leftName: "the test", right: actual, rightName: "the assembly"),
		];

		Assert.IsEmpty(differences, "The public types must match the embedding surface in docs/ARCHITECTURE.md:\n" + string.Join("\n", differences));
	}

	/// <summary>
	/// Names each entry that one list holds and the other lacks, so a comparison reports every difference at once.
	/// </summary>
	internal static IEnumerable<string> Differences(
		string subject,
		IEnumerable<string> left,
		string leftName,
		IEnumerable<string> right,
		string rightName
	)
	{
		string[] leftOnly = [.. left.Except(right, StringComparer.Ordinal)];
		string[] rightOnly = [.. right.Except(left, StringComparer.Ordinal)];

		return
		[
			.. leftOnly.Select(entry => $"{subject}: '{entry}' is in {leftName} and not in {rightName}."),
			.. rightOnly.Select(entry => $"{subject}: '{entry}' is in {rightName} and not in {leftName}."),
		];
	}

	[TestMethod]
	public void Differences_NamesEachEntryOfOneListThatTheOtherLacks()
	{
		Assert.AreSequenceEqual(
			["Edges: 'Plugins' is in the guide and not in the test.", "Edges: 'Hosting' is in the test and not in the guide."],
			Differences(subject: "Edges", left: ["Model", "Plugins"], leftName: "the guide", right: ["Hosting", "Model"], rightName: "the test")
		);

		Assert.IsEmpty(
			Differences(subject: "Edges", left: ["Model", "Plugins"], leftName: "the guide", right: ["Plugins", "Model"], rightName: "the test")
		);
	}

	[TestMethod]
	[DataRow(typeof(IrisScriptCompilerOptions), new[] { "IrisScript.Compiler", "IrisScript.Tests", "IrisScript.LanguageService" })]
	[DataRow(typeof(IrisScriptCompiler), new[] { "IrisScript.Tests" })]
	[DataRow(typeof(CliApplication), new[] { "IrisScript.Tests" })]
	public void InternalsVisibleTo_GrantsOnlyTheAssembliesThatReadTheInternals(Type typeInAssembly, string[] expected)
	{
		string[] grants =
		[
			.. typeInAssembly
				.Assembly.GetCustomAttributes(typeof(System.Runtime.CompilerServices.InternalsVisibleToAttribute), inherit: false)
				.Cast<System.Runtime.CompilerServices.InternalsVisibleToAttribute>()
				.Select(attribute => attribute.AssemblyName),
		];

		// The console host builds against the library's public surface alone, so a grant to it would let it reach the machinery.
		// The core grants the compiler, which runs its layers, and the language service, which reads the tables that
		// LanguageServiceArchitectureTests lists. The compiler grants the tests alone, so the service cannot reach the pipeline.
		Assert.AreSequenceEqual(expected, grants);
	}

	// The language service shares the core and never the compiler, so the pipeline and the hosting stay out of its reach. The core, which
	// both read, references no project and no package: a reference back to the compiler or the service is a cycle that MSBuild rejects, so
	// the open directions are another project of the repository and a package, which the compiler and the service would inherit. A
	// reference that no code uses leaves no trace in an assembly, so the project file is read too.
	[TestMethod]
	public void Core_ReferencesNoProjectAndNoPackage()
	{
		string[] assemblyFindings =
		[
			.. typeof(IrisScriptCompilerOptions)
				.Assembly.GetReferencedAssemblies()
				.Select(reference => reference.Name ?? string.Empty)
				.Where(name => name.StartsWith("IrisScript", StringComparison.Ordinal)),
		];

		Assert.IsEmpty(assemblyFindings, "The core assembly references " + string.Join(", ", assemblyFindings));
		Assert.IsEmpty(ProjectReferences(CoreProject), "The core project references " + string.Join(", ", ProjectReferences(CoreProject)));
		Assert.IsEmpty(PackageReferences(CoreProject), "The core project takes the packages " + string.Join(", ", PackageReferences(CoreProject)));
	}

	[TestMethod]
	public void Compiler_ReferencesTheCore_AndTheServiceReferencesTheCoreAlone()
	{
		Assert.AreSequenceEqual(new[] { CoreProject }, ProjectReferences(CompilerProject));
		Assert.AreSequenceEqual(new[] { CoreProject }, ProjectReferences("IrisScript.LanguageService"));
	}

	[TestMethod]
	public void ProjectNames_NamesTheProjectOfEachReference()
	{
		// The first reference is the plain form, and the others carry another attribute, a forward slash and child metadata.
		const string project = """
			<Project Sdk="Microsoft.NET.Sdk">
				<ItemGroup>
					<ProjectReference Include="..\Core\Core.csproj" />
					<ProjectReference Include="../Other.Project/Other.Project.csproj" PrivateAssets="all" />
					<ProjectReference ReferenceOutputAssembly="false" Include="..\Third\Third.csproj"></ProjectReference>
					<ProjectReference Include="..\Fourth\Fourth.csproj">
						<Private>false</Private>
					</ProjectReference>
				</ItemGroup>
			</Project>
			""";

		Assert.AreSequenceEqual(new[] { "Core", "Other.Project", "Third", "Fourth" }, ProjectNames(project));
	}

	/// <summary>Lists the projects that a project of the repository references, by name.</summary>
	internal static string[] ProjectReferences(string project) => ProjectNames(File.ReadAllText(ProjectFile(project)));

	/// <summary>Lists the packages that a project of the repository references.</summary>
	internal static string[] PackageReferences(string project) =>
		[
			.. XDocument
				.Load(ProjectFile(project))
				.Descendants("PackageReference")
				.Select(reference => (string?)reference.Attribute("Include") ?? (string?)reference.Attribute("Update") ?? string.Empty),
		];

	private static string ProjectFile(string project) => RepositoryPaths.Below(project, project + ".csproj");

	// The project is read as XML, so an attribute before Include, a second attribute or a child element still names its reference.
	private static string[] ProjectNames(string projectFile) =>
		[
			.. XDocument
				.Parse(projectFile)
				.Descendants("ProjectReference")
				.Select(reference => (string?)reference.Attribute("Include") ?? string.Empty)
				.Select(path => Path.GetFileNameWithoutExtension(path.Replace('\\', '/'))),
		];

	[TestMethod]
	public void ConsoleHost_DeclaresNoPublicType()
	{
		Type[] publicTypes = typeof(CliApplication).Assembly.GetExportedTypes();
		Assert.IsEmpty(publicTypes, string.Join(", ", publicTypes.Select(type => type.FullName)));
	}

	[TestMethod]
	public void PublicationStage_NamesPathResolverOnlyAsUncached()
	{
		string libraryRoot = RepositoryPaths.Below("IrisScript.Compiler");

		string[] findings =
		[
			.. s_publicationFiles.SelectMany(file => FindCachedResolverUses(File.ReadAllText(Path.Combine(libraryRoot, file)), file)),
		];

		Assert.IsEmpty(
			findings,

			"The run's PathResolver keeps the folder listings of the analysis, which a publication's own writes make stale, so the publication stage resolves "
				+ "through PathResolver.Uncached (docs/ARCHITECTURE.md, Run state):\n"
				+ string.Join("\n", findings)
		);
	}

	// The sample holds the three ways a file reaches the cached resolver, and the one way it may not.
	[TestMethod]
	public void FindCachedResolverUses_ReportsEachNameOfTheResolverButUncached()
	{
		const string sample = """
			class Sample
			{
				readonly PathResolver _paths;

				void Publish(CompilationRun run)
				{
					string uncached = PathResolver.Uncached.ResolveFullPath("a");
					string cached = run.PathResolver.ResolveFullPath("b");
					var resolver = new PathResolver();
				}
			}
			""";

		Assert.AreSequenceEqual(
			[
				"Sample.cs:3: readonly PathResolver _paths;",
				"Sample.cs:8: string cached = run.PathResolver.ResolveFullPath(\"b\");",
				"Sample.cs:9: var resolver = new PathResolver();",
			],

			FindCachedResolverUses(sample, "Sample.cs")
		);
	}

	private static IEnumerable<string> FindCachedResolverUses(string text, string file)
	{
		string[] lines = text.Split('\n');

		for (int index = 0; index < lines.Length; index++)
		{
			if (CachedResolverRegex().IsMatch(lines[index]))
				yield return $"{file}:{index + 1}: {lines[index].Trim()}";
		}
	}

	[GeneratedRegex(@"\bPathResolver\b(?!\.Uncached\b)")]
	private static partial Regex CachedResolverRegex();

	[GeneratedRegex(@"(?m)^namespace\s+([\w\.]+);")]
	private static partial Regex NamespaceDeclarationRegex();

	[GeneratedRegex(@"IrisScript(?:\.[A-Za-z_]\w*)+")]
	private static partial Regex NamespaceReferenceRegex();

	[GeneratedRegex(
		@"(?m)^public\s+(?:(?:sealed|static|abstract|readonly|partial)\s+)*(?:class|record|struct|interface|enum)\s+(?:class\s+|struct\s+)?(\w+)"
	)]
	private static partial Regex PublicTypeRegex();
}
