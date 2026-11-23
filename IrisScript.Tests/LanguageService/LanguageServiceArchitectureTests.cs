using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using IrisScript.LanguageService;
using IrisScript.Tests.Repository;

namespace IrisScript.Tests.LanguageService;

/// <summary>
/// Holds the language service to the rules that <c>docs/LANGUAGE-SERVICE.md</c> owns: the compiler internals it may
/// read, its public surface and its references.
/// </summary>
[TestClass]
[TestCategory("Fast")]
public sealed partial class LanguageServiceArchitectureTests
{
	/// <summary>
	/// The compiler internals the language service reads, by full name: read-only tables, pure readers and the sink
	/// they report to.
	/// </summary>
	internal static readonly string[] s_compilerInternals =
	[
		"IrisScript.Constants.ConstantDefinition",
		"IrisScript.Constants.ConstantsFile",
		"IrisScript.Constants.ConstantsFileReader",
		"IrisScript.Constants.ConstantsFileReader+ConstantsFileRead",
		"IrisScript.Constants.ConstantsFileParser",
		"IrisScript.Constants.ConstantsFileSectionReader",
		"IrisScript.Constants.ObjectsHCatalog",
		"IrisScript.Kernel.Diagnostics.CompilerLog",
		"IrisScript.Kernel.Diagnostics.DiagnosticSink",
		"IrisScript.Kernel.Diagnostics.SourceLocation",
		"IrisScript.Kernel.Infrastructure.EncodingNote",
		"IrisScript.Kernel.Infrastructure.ExceptionExtensions",
		"IrisScript.Kernel.Infrastructure.PathResolver",
		"IrisScript.Kernel.Infrastructure.PathUtilities",
		"IrisScript.Kernel.Numerics.NumericLiteral",
		"IrisScript.Kernel.Runtime.ClassicRules",
		"IrisScript.Kernel.Runtime.DialectFeature",
		"IrisScript.Kernel.Runtime.DialectProfile",
		"IrisScript.Kernel.Syntax.EndOfFileMark",
		"IrisScript.Kernel.Syntax.IncludeLimits",
		"IrisScript.Kernel.Syntax.IncludeLocator",
		"IrisScript.Kernel.Syntax.IncludeLocator+IncludeCandidates",
		"IrisScript.Kernel.Syntax.IncludeName",
		"IrisScript.Kernel.Syntax.IncludeNameForm",
		"IrisScript.Kernel.Syntax.LanguageFileLines",
		"IrisScript.Kernel.Syntax.LanguageFileLines+ExtraNgLine",
		"IrisScript.Kernel.Syntax.LanguageFileLines+ExtraNgLineKind",
		"IrisScript.Kernel.Syntax.ScriptDirective",
		"IrisScript.Kernel.Syntax.ScriptDirectives",
		"IrisScript.Kernel.Syntax.ScriptLineLexer",
		"IrisScript.Kernel.Syntax.ScriptLineLexer+ArgumentSpan",
		"IrisScript.Kernel.Syntax.ScriptLineLexer+CommandParts",
		"IrisScript.Kernel.Syntax.ScriptLineText",
		"IrisScript.Kernel.Syntax.ScriptSectionHeaders",
		"IrisScript.Kernel.Syntax.ScriptSectionType",
		"IrisScript.Kernel.Syntax.SourceLines",
		"IrisScript.Kernel.Syntax.SourceLines+Enumerator",
		"IrisScript.Kernel.Syntax.SourceLines+LineRanges",
		"IrisScript.Model.NgArgumentType",
		"IrisScript.Model.NgArgumentTypeExtensions",
		"IrisScript.Ng.NgCommandCatalog",
		"IrisScript.Ng.NgCommandDefinition",
		"IrisScript.Plugins.PluginScript",
		"IrisScript.Project.EnvironmentStep",
		"IrisScript.Script.ClassicCommandCatalog",
		"IrisScript.Script.ClassicCommandInfo",
		"IrisScript.Script.ClassicHandler",
	];

	/// <summary>
	/// The internal members of the compiler's public types that the language service reads, as <c>Type.Member</c>: the
	/// project environment's replay of the steps that it read, and the overlay's file reads.
	/// </summary>
	internal static readonly string[] s_compilerInternalMembers =
	[
		"IrisScript.ProjectEnvironment.Replay",
		"IrisScript.ProjectEnvironment.get_Commands",
		"IrisScript.ProjectEnvironment.get_ConstantsFile",
		"IrisScript.ProjectEnvironment.get_ObjectsH",
		"IrisScript.ProjectEnvironment.get_PluginScripts",
		"IrisScript.VirtualFileSystem.FileExists",
		"IrisScript.VirtualFileSystem.ReadAllText",
	];

	/// <summary>The public types of the language service, by full name.</summary>
	internal static readonly string[] s_publicTypes =
	[
		"IrisScript.LanguageService.IrisScriptAnalysis",
		"IrisScript.LanguageService.IrisScriptDocument",
		"IrisScript.LanguageService.IrisScriptDocumentKind",
		"IrisScript.LanguageService.IrisScriptDocumentLink",
		"IrisScript.LanguageService.IrisScriptEnvironment",
		"IrisScript.LanguageService.IrisScriptEnvironmentCache",
		"IrisScript.LanguageService.IrisScriptFoldingKind",
		"IrisScript.LanguageService.IrisScriptFoldingRange",
		"IrisScript.LanguageService.IrisScriptGrammar",
		"IrisScript.LanguageService.IrisScriptInclude",
		"IrisScript.LanguageService.IrisScriptLanguageService",
		"IrisScript.LanguageService.IrisScriptProjectFiles",
		"IrisScript.LanguageService.IrisScriptReference",
		"IrisScript.LanguageService.IrisScriptSemanticToken",
		"IrisScript.LanguageService.IrisScriptSemanticTokenLegend",
		"IrisScript.LanguageService.IrisScriptSymbol",
		"IrisScript.LanguageService.IrisScriptSymbolKind",
		"IrisScript.LanguageService.IrisScriptTokenModifiers",
		"IrisScript.LanguageService.IrisScriptTokenType",
		"IrisScript.LanguageService.EnemyDamage",
		"IrisScript.LanguageService.EnemyDamageArgument",
		"IrisScript.LanguageService.ReferenceCatalog",
		"IrisScript.LanguageService.ReferenceCatalogColumn",
		"IrisScript.LanguageService.ReferenceCatalogColumnKind",
		"IrisScript.LanguageService.ReferenceCatalogRow",
		"IrisScript.LanguageService.ReferenceCommand",
		"IrisScript.LanguageService.ReferenceCommandKind",
		"IrisScript.LanguageService.ReferenceConstant",
		"IrisScript.LanguageService.ReferenceOcb",
		"IrisScript.LanguageService.ReferenceParameter",
		"IrisScript.LanguageService.ReferencePlaceholder",
		"IrisScript.LanguageService.ReferencePluginConstant",
		"IrisScript.LanguageService.ReferenceScancode",
		"IrisScript.LanguageService.ReferenceSection",
		"IrisScript.LanguageService.ReferenceSlot",
		"IrisScript.LanguageService.ReferenceSound",
		"IrisScript.LanguageService.ReferenceSubcommand",
		"IrisScript.LanguageService.ReferenceSyntax",
		"IrisScript.LanguageService.ReferenceTopic",
		"IrisScript.LanguageService.ScriptPosition",
		"IrisScript.LanguageService.ScriptRange",
		"IrisScript.LanguageService.ScriptSectionKind",
		"IrisScript.LanguageService.SyntaxArgument",
		"IrisScript.LanguageService.SyntaxLine",
		"IrisScript.LanguageService.SyntaxLineKind",
		"IrisScript.LanguageService.SyntaxSection",
		"IrisScript.LanguageService.SyntaxToken",
		"IrisScript.LanguageService.SyntaxTokenKind",
	];

	private static Assembly ServiceAssembly => typeof(IrisScriptReference).Assembly;

	[TestMethod]
	public void CompilerInternals_ThatTheServiceNames_AreTheListedOnes()
	{
		Assembly core = typeof(IrisScriptCompilerOptions).Assembly;

		CompilerReferences references = ReadCompilerReferences(ServiceAssembly.Location);

		string[] used =
		[
			.. references
				.Types.Where(name => core.GetType(name) is { IsVisible: false })
				.Distinct(StringComparer.Ordinal)
				.Order(StringComparer.Ordinal),
		];

		string[] differences =
		[
			.. ArchitectureTests.Differences(
				subject: "Compiler internals",
				left: s_compilerInternals,
				leftName: "the list",
				right: used,
				rightName: "the language service"
			),
		];

		Assert.IsEmpty(differences, "The language service reads only the compiler internals its list names:\n" + string.Join("\n", differences));
	}

	// The types a list names may be read whole, and a public type may be read only through its public members, except the ones the
	// second list names, so the service cannot call an internal method of IrisScriptCompiler, CompilationHost or the options unseen.
	[TestMethod]
	public void InternalMembersOfPublicCompilerTypes_ThatTheServiceNames_AreTheListedOnes()
	{
		Assembly core = typeof(IrisScriptCompilerOptions).Assembly;
		CompilerReferences references = ReadCompilerReferences(ServiceAssembly.Location);

		string[] used =
		[
			.. references
				.Members.Where(member => core.GetType(member.Type) is { IsVisible: true } type && NonPublicMembers(type, member.Name).Any())
				.Select(member => member.Type + "." + member.Name)
				.Distinct(StringComparer.Ordinal)
				.Order(StringComparer.Ordinal),
		];

		string[] differences =
		[
			.. ArchitectureTests.Differences(
				subject: "Internal members of public compiler types",
				left: s_compilerInternalMembers,
				leftName: "the list",
				right: used,
				rightName: "the language service"
			),
		];

		Assert.IsEmpty(differences, "The language service reads only the internal members its list names:\n" + string.Join("\n", differences));
	}

	[TestMethod]
	public void CompilerReferences_NameTheMembersTheServiceCalls()
	{
		CompilerReferences references = ReadCompilerReferences(ServiceAssembly.Location);

		Assert.Contains("IrisScript.VirtualFileSystem", references.Types);
		Assert.IsTrue(references.Members.Any(member => member is { Type: "IrisScript.VirtualFileSystem", Name: "FileExists" }));
	}

	// The sample assembly names a nested type of the core library in a signature and calls a method of a type of it, which is how the
	// reader finds a nested internal type and an internal member of a public type of the compiler.
	[TestMethod]
	public void ReadReferences_FollowANestedTypeToItsOuterTypeAndAMemberToItsParent()
	{
		const string source = """
			public static class Sample
			{
				public static System.Environment.SpecialFolder Folder() => default;

				public static string Path() => System.IO.Path.GetTempPath();
			}
			""";

		var compilation = Microsoft.CodeAnalysis.CSharp.CSharpCompilation.Create(
			"Sample",
			[Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(source)],
			[Microsoft.CodeAnalysis.MetadataReference.CreateFromFile(typeof(object).Assembly.Location)],
			new Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions(Microsoft.CodeAnalysis.OutputKind.DynamicallyLinkedLibrary)
		);

		using var stream = new MemoryStream();
		Assert.IsTrue(compilation.Emit(stream).Success);

		stream.Position = 0;
		CompilerReferences references = ReadReferences(stream, assemblyName: "System.Private.CoreLib");

		Assert.Contains("System.Environment+SpecialFolder", references.Types);
		Assert.IsTrue(references.Members.Any(member => member is { Type: "System.IO.Path", Name: "GetTempPath" }));
	}

	[TestMethod]
	public void NonPublicMembers_FindsAnInternalOverloadByName()
	{
		Type fileSystem = typeof(VirtualFileSystem);

		Assert.IsNotEmpty(NonPublicMembers(fileSystem, "FileExists"));
		Assert.IsEmpty(NonPublicMembers(fileSystem, ".ctor"));
		Assert.IsEmpty(NonPublicMembers(typeof(IrisScriptCompilerOptions), "CreateDefaults"));
	}

	[TestMethod]
	public void PublicTypes_AreTheDocumentedSurface()
	{
		string[] actual = [.. ServiceAssembly.GetExportedTypes().Select(type => type.FullName ?? type.Name).Order(StringComparer.Ordinal)];

		string[] differences =
		[
			.. ArchitectureTests.Differences(
				subject: "Public types",
				left: s_publicTypes,
				leftName: "the test",
				right: actual,
				rightName: "the assembly"
			),
		];

		Assert.IsEmpty(differences, "The public types must match the surface in docs/LANGUAGE-SERVICE.md:\n" + string.Join("\n", differences));
	}

	// A positional record puts its fields in its constructor and its Deconstruct, so a field added later breaks every caller, and a record
	// that holds a list compares it by reference. A result type is a class or a record of init properties, and a type that holds a
	// collection is a class, so no two of its instances look equal by accident. The coordinates and the tokens, whose shape is fixed
	// and which an editor makes in the thousands, stay positional structs.
	[TestMethod]
	public void PublicResultTypes_ArePositionalNowhere_AndHoldNoCollectionInARecord()
	{
		string[] positionalStructs =
		[
			"IrisScript.LanguageService.ScriptPosition",
			"IrisScript.LanguageService.ScriptRange",
			"IrisScript.LanguageService.SyntaxToken",
			"IrisScript.LanguageService.IrisScriptSemanticToken",
		];

		var findings = new List<string>();
		int records = 0;

		foreach (Type type in ServiceAssembly.GetExportedTypes().Where(type => type.IsClass || (type.IsValueType && !type.IsEnum)))
		{
			string name = type.FullName ?? type.Name;
			bool isRecord = type.GetMethod("<Clone>$") is not null || (type.IsValueType && type.GetMethod("PrintMembers", BindingFlags.NonPublic | BindingFlags.Instance) is not null);

			if (isRecord)
				records++;

			if (isRecord && type.GetMethod("Deconstruct") is not null && !positionalStructs.Contains(name))
				findings.Add($"{name} is a positional record; give it init properties");

			bool holdsCollection = type.GetProperties()
				.Any(property => property.PropertyType != typeof(string) && typeof(System.Collections.IEnumerable).IsAssignableFrom(property.PropertyType));

			if (isRecord && holdsCollection)
				findings.Add($"{name} is a record that holds a collection, which compares by reference; make it a class");
		}

		Assert.IsGreaterThan(15, records, "The check found too few records to prove anything.");
		Assert.IsEmpty(findings, string.Join("\n", findings));
	}

	// A primary constructor of a class or a record has the same flaw as a positional record, and reflection cannot tell it from an
	// ordinary one, so the test reads the declarations.
	[TestMethod]
	public void PublicTypes_DeclareNoPrimaryConstructor_ExceptTheFourStructs()
	{
		string root = RepositoryPaths.Below("IrisScript.LanguageService");
		string[] allowed = ["ScriptPosition", "ScriptRange", "SyntaxToken", "IrisScriptSemanticToken"];

		string[] findings =
		[
			.. RepositoryPaths
				.SourceFilesBelow(root)
				.SelectMany(path => PrimaryConstructor().Matches(File.ReadAllText(path)).Select(match => match.Groups["name"].Value))
				.Where(name => !allowed.Contains(name))
				.Order(StringComparer.Ordinal),
		];

		Assert.IsEmpty(findings, "These public types take a primary constructor: " + string.Join(", ", findings));
		Assert.IsTrue(PrimaryConstructor().IsMatch("public sealed record Positional(int A);"));
		Assert.IsTrue(PrimaryConstructor().IsMatch("public class Captured(string name)\n{"));
		Assert.IsFalse(PrimaryConstructor().IsMatch("public sealed class Plain\n{\n\tpublic Plain(int a) { }"));
	}

	[TestMethod]
	public void Compiler_NeverReferencesTheLanguageService()
	{
		AssemblyName[] references = typeof(IrisScriptCompiler).Assembly.GetReferencedAssemblies();
		Assert.IsFalse(
			references.Any(reference => reference.Name == ServiceAssembly.GetName().Name),
			"The compiler must build without the language service."
		);
	}

	// The service reads the core and never the compiler, so the pipeline and the hosting stay out of its reach. A reference that no code
	// uses leaves no trace in an assembly, so the project file is read too, as the architecture test does.
	[TestMethod]
	public void Service_NeverReferencesTheCompiler()
	{
		string compiler = typeof(IrisScriptCompiler).Assembly.GetName().Name ?? string.Empty;

		Assert.IsFalse(
			ServiceAssembly.GetReferencedAssemblies().Any(reference => reference.Name == compiler),
			"The service must build without the compiler, which holds the pipeline and the hosting."
		);

		Assert.DoesNotContain(compiler, ArchitectureTests.ProjectReferences("IrisScript.LanguageService"));
	}

	[TestMethod]
	public void InternalsVisibleTo_GrantsOnlyTheTestAssembly()
	{
		string[] grants = [.. ServiceAssembly.GetCustomAttributes<InternalsVisibleToAttribute>().Select(attribute => attribute.AssemblyName)];

		Assert.AreSequenceEqual(new[] { "IrisScript.Tests" }, grants);
	}

	[TestMethod]
	public void ProjectFile_HoldsNoPackageReference()
	{
		// The service ships beside the compiler into TombIDE and a language server, so it takes no package of its own.
		Assert.IsEmpty(ArchitectureTests.PackageReferences("IrisScript.LanguageService"));
	}

	[TestMethod]
	public void Sources_DeclareTheirFolderNamespace_OrTheRootForAPublicType()
	{
		string root = RepositoryPaths.Below("IrisScript.LanguageService");
		string[] findings =
		[
			.. RepositoryPaths.SourceFilesBelow(root).SelectMany(path => NamespaceFindings(Path.GetRelativePath(root, path), File.ReadAllText(path))),
		];

		Assert.IsEmpty(findings, string.Join("\n", findings));
	}

	// The sample holds an internal type in its folder's namespace, a public one in the root, and one of each that is wrong.
	[TestMethod]
	public void NamespaceFindings_ReportsEachFileOutsideItsNamespace()
	{
		string reference = Path.Combine("Reference", "Reader.cs");
		string publicType = Path.Combine("Reference", "Model.cs");

		Assert.IsEmpty(NamespaceFindings(reference, "namespace IrisScript.LanguageService.Reference;\n\ninternal sealed class Reader;"));
		Assert.IsEmpty(NamespaceFindings(publicType, "namespace IrisScript.LanguageService;\n\npublic sealed class Model;"));

		Assert.AreSequenceEqual(
			[$"{reference}: declared namespace 'IrisScript.LanguageService' must be 'IrisScript.LanguageService.Reference'."],
			NamespaceFindings(reference, "namespace IrisScript.LanguageService;\n\ninternal sealed class Reader;")
		);

		Assert.AreSequenceEqual(
			[$"{publicType}: declared namespace 'IrisScript.LanguageService.Reference' must be 'IrisScript.LanguageService'."],
			NamespaceFindings(publicType, "namespace IrisScript.LanguageService.Reference;\n\npublic sealed class Model;")
		);
	}

	private static IEnumerable<string> NamespaceFindings(string relativePath, string text)
	{
		string declared = NamespaceDeclaration().Match(text) is { Success: true } match ? match.Groups[1].Value : "?";
		string directory = Path.GetDirectoryName(relativePath) ?? string.Empty;

		string expected =
			PublicType().IsMatch(text) || directory.Length == 0
				? "IrisScript.LanguageService"
				: "IrisScript.LanguageService." + directory.Replace(Path.DirectorySeparatorChar, '.');

		if (declared != expected)
			yield return $"{relativePath}: declared namespace '{declared}' must be '{expected}'.";
	}

	/// <summary>
	/// Lists the non-public members of a type that carry a name, which an overload of that name that is not public makes a
	/// candidate for the service's use.
	/// </summary>
	/// <remarks>
	/// The metadata names a call by its name and signature, and the check reads the name alone, so a name that has a public and an
	/// internal overload counts as internal, and the list names it.
	/// </remarks>
	private static IEnumerable<MemberInfo> NonPublicMembers(Type type, string name)
	{
		const BindingFlags flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

		return type.GetMember(name, flags)
			.Where(member =>
				member switch
				{
					MethodBase method => !method.IsPublic,
					FieldInfo field => !field.IsPublic,
					PropertyInfo property => !(property.GetMethod?.IsPublic ?? property.SetMethod?.IsPublic ?? false),
					_ => false,
				}
			);
	}

	/// <summary>Reads what an assembly takes from the core assembly, as its metadata records it.</summary>
	private static CompilerReferences ReadCompilerReferences(string assemblyPath)
	{
		using FileStream stream = File.OpenRead(assemblyPath);
		return ReadReferences(stream, assemblyName: "IrisScript.Core");
	}

	/// <summary>
	/// Lists the full names of the types an assembly takes from another assembly, a nested type as <c>Outer+Nested</c>, and the
	/// members it calls on them, as its metadata records them.
	/// </summary>
	private static CompilerReferences ReadReferences(Stream stream, string assemblyName)
	{
		using var pe = new PEReader(stream);

		MetadataReader metadata = pe.GetMetadataReader();
		var types = new List<string>();
		var members = new List<(string Type, string Name)>();

		foreach (TypeReferenceHandle handle in metadata.TypeReferences)
		{
			if (TypeNameOf(metadata, handle, assemblyName) is { } name)
				types.Add(name);
		}

		foreach (MemberReferenceHandle handle in metadata.MemberReferences)
		{
			MemberReference member = metadata.GetMemberReference(handle);

			if (member.Parent.Kind == HandleKind.TypeReference && TypeNameOf(metadata, (TypeReferenceHandle)member.Parent, assemblyName) is { } type)
				members.Add((type, metadata.GetString(member.Name)));
		}

		return new CompilerReferences(types, members);
	}

	/// <summary>Names a type reference of an assembly, or gives <see langword="null"/> for a type of another one.</summary>
	private static string? TypeNameOf(MetadataReader metadata, TypeReferenceHandle handle, string assemblyName)
	{
		TypeReference reference = metadata.GetTypeReference(handle);
		string name = metadata.GetString(reference.Name);

		switch (reference.ResolutionScope.Kind)
		{
			case HandleKind.AssemblyReference:
				AssemblyReference assembly = metadata.GetAssemblyReference((AssemblyReferenceHandle)reference.ResolutionScope);
				string typeNamespace = metadata.GetString(reference.Namespace);

				if (metadata.GetString(assembly.Name) != assemblyName)
					return null;

				return typeNamespace.Length == 0 ? name : typeNamespace + "." + name;

			case HandleKind.TypeReference:
				return TypeNameOf(metadata, (TypeReferenceHandle)reference.ResolutionScope, assemblyName) is { } outer ? outer + "+" + name : null;

			default:
				return null;
		}
	}

	private sealed record CompilerReferences(IReadOnlyList<string> Types, IReadOnlyList<(string Type, string Name)> Members);

	[GeneratedRegex(@"(?m)^public\s+(?:(?:sealed|static|abstract|readonly|partial)\s+)*(?:class|record(?:\s+struct)?|struct)\s+(?<name>\w+)\s*\(")]
	private static partial Regex PrimaryConstructor();

	[GeneratedRegex(@"(?m)^namespace\s+([\w\.]+);")]
	private static partial Regex NamespaceDeclaration();

	[GeneratedRegex(@"(?m)^public\s+(?:(?:sealed|static|abstract|readonly|partial)\s+)*(?:class|record|struct|interface|enum)\b")]
	private static partial Regex PublicType();
}
