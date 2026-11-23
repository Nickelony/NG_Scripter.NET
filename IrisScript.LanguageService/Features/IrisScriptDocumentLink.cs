namespace IrisScript.LanguageService;

/// <summary>The file an <c>#INCLUDE</c> line opens, shaped as the document link of LSP and CodeKit.</summary>
public sealed record IrisScriptDocumentLink
{
	public IrisScriptDocumentLink(ScriptRange range, string targetPath, bool targetExists)
	{
		Range = range;
		TargetPath = targetPath;
		TargetExists = targetExists;
	}

	/// <summary>Gets the file name in the line, without its quotes.</summary>
	public ScriptRange Range { get; init; }

	/// <summary>
	/// Gets the full path the compiler opens, or the path beside the including file when neither of the
	/// compiler's paths exists.
	/// </summary>
	public string TargetPath { get; init; }

	/// <summary>Gets a value indicating whether the target exists on disk or in the overlay.</summary>
	public bool TargetExists { get; init; }
}
