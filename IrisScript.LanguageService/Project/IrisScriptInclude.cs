namespace IrisScript.LanguageService;

/// <summary>An edge of the include graph: an <c>#INCLUDE</c> line and the file it opens.</summary>
public sealed record IrisScriptInclude
{
	public IrisScriptInclude(string includingFile, ScriptRange range, string targetPath, bool targetExists)
	{
		IncludingFile = includingFile;
		Range = range;
		TargetPath = targetPath;
		TargetExists = targetExists;
	}

	/// <summary>Gets the full path of the file that holds the line.</summary>
	public string IncludingFile { get; init; }

	/// <summary>Gets the file name in the line, without its quotes.</summary>
	public ScriptRange Range { get; init; }

	/// <summary>
	/// Gets the full path the compiler opens, as <see cref="IrisScriptDocumentLink.TargetPath"/> gives it.
	/// </summary>
	public string TargetPath { get; init; }

	/// <summary>Gets a value indicating whether the target exists on disk or in the overlay.</summary>
	public bool TargetExists { get; init; }
}
