using IrisScript.Kernel.Runtime;
using IrisScript.LanguageService.Catalog;
using IrisScript.LanguageService.Features;

namespace IrisScript.LanguageService;

/// <summary>
/// Answers an editor's requests on IrisScript documents for one dialect, with results shaped as the LSP and CodeKit
/// requests they answer.
/// </summary>
/// <remarks>
/// It holds no document and no project, so one instance serves every document of a binding from any thread. A request
/// reads the parsed document it gets, and those that need the project read the environment it gets.
/// </remarks>
public sealed class IrisScriptLanguageService
{
	/// <summary>Initializes a service for a dialect.</summary>
	/// <exception cref="ArgumentOutOfRangeException"><paramref name="dialect"/> is not a defined dialect.</exception>
	public IrisScriptLanguageService(IrisScriptDialect dialect = IrisScriptDialect.Trng)
	{
		Dialect = dialect;
		_profile = DialectProfile.For(dialect);
	}

	private readonly DialectProfile _profile;

	/// <summary>Gets the dialect, which decides the commands and directives the results offer and mark.</summary>
	public IrisScriptDialect Dialect { get; }

	/// <summary>Gets the outline of a document: its sections, each with its includes and defines.</summary>
	/// <remarks>
	/// A level is named by its <c>Name=</c> text, and an include or define above the first header is an entry of its
	/// own. The TR4 dialect has no directive, so its outline holds the sections alone.
	/// </remarks>
	public IReadOnlyList<IrisScriptSymbol> GetDocumentSymbols(IrisScriptDocument document)
	{
		ArgumentNullException.ThrowIfNull(document);
		return SymbolProvider.GetSymbols(document, _profile);
	}

	/// <summary>
	/// Gets the folding ranges of a document: its sections, runs of comments and includes, and continued commands.
	/// </summary>
	/// <remarks>
	/// The TR4 dialect has no <c>#INCLUDE</c>, so it folds no run of includes.
	/// </remarks>
	public IReadOnlyList<IrisScriptFoldingRange> GetFoldingRanges(IrisScriptDocument document)
	{
		ArgumentNullException.ThrowIfNull(document);
		return FoldingProvider.GetRanges(document, _profile);
	}

	/// <summary>
	/// Gets the file each <c>#INCLUDE</c> of a script document opens, with the compiler's include rules.
	/// </summary>
	/// <param name="document">The parsed document.</param>
	/// <param name="documentPath">The full path of the document, whose folder the compiler looks in first.</param>
	/// <param name="scriptDirectory">The script folder, which the compiler looks in by the bare file name.</param>
	/// <param name="overlay">
	/// The unsaved files of the editor, which count as existing, or <see langword="null"/>.
	/// </param>
	/// <remarks>
	/// The TR4 dialect has no <c>#INCLUDE</c>, so it gives no link.
	/// </remarks>
	public IReadOnlyList<IrisScriptDocumentLink> GetDocumentLinks(
		IrisScriptDocument document,
		string documentPath,
		string scriptDirectory,
		VirtualFileSystem? overlay = null
	)
	{
		ArgumentNullException.ThrowIfNull(document);
		ArgumentNullException.ThrowIfNull(documentPath);
		ArgumentNullException.ThrowIfNull(scriptDirectory);

		return _profile.Supports(DialectFeature.Directives) ? LinkProvider.GetLinks(document, documentPath, scriptDirectory, overlay) : [];
	}

	/// <summary>
	/// Gets the semantic tokens of a document, which color each command, name and text by its meaning.
	/// </summary>
	/// <remarks>
	/// The TR4 dialect marks the NG commands and the directives <see cref="IrisScriptTokenModifiers.NotInDialect"/>.
	/// </remarks>
	public IReadOnlyList<IrisScriptSemanticToken> GetSemanticTokens(IrisScriptDocument document, IrisScriptEnvironment environment)
	{
		ArgumentNullException.ThrowIfNull(document);
		ArgumentNullException.ThrowIfNull(environment);

		return SemanticTokenProvider.GetTokens(document, environment, _profile);
	}

	/// <summary>
	/// Gets the commands and directives the dialect takes, as the compiler of the dialect knows them.
	/// </summary>
	/// <remarks>
	/// A classic command of a <c>[Level]</c> or <c>[Title]</c> section is offered where the compiler's command table lists
	/// it for the dialect, so the TR4 dialect has <c>Weather=</c> and the TRNG dialect has not. The NG commands and the
	/// directives need the features that the dialect has.
	/// </remarks>
	/// <exception cref="ArgumentException">
	/// The reference documents another dialect than <see cref="Dialect"/>, whose documentation lacks commands of this one or has
	/// commands that it lacks. Load it with <see cref="IrisScriptReference.Load(string, IrisScriptDialect)"/> and this dialect.
	/// </exception>
	public IReadOnlyList<ReferenceCommand> GetCommands(IrisScriptReference reference)
	{
		ArgumentNullException.ThrowIfNull(reference);

		if (reference.Dialect != Dialect)
		{
			throw new ArgumentException(
				$"The reference documents the {reference.Dialect} dialect, and this service reads the {Dialect} dialect; load the reference with {Dialect}.",
				nameof(reference)
			);
		}

		return [.. reference.Commands.Where(command => CommandScopes.IsOffered(command, _profile))];
	}

	/// <summary>
	/// Gets the Script Catalog categories of the dialect, in their order, with the rows of a project.
	/// </summary>
	/// <remarks>
	/// The mnemonic constants hold the plugin constants after the constants file's, and the slot and static categories
	/// list the project's <c>Objects.h</c>, or the stock one when the project has none.
	/// </remarks>
	public IReadOnlyList<ReferenceCatalog> GetCatalogs(IrisScriptEnvironment environment)
	{
		ArgumentNullException.ThrowIfNull(environment);
		return CatalogBuilder.Build(environment, _profile);
	}
}
