namespace IrisScript.LanguageService;

/// <summary>
/// Keeps the environment of a project across requests and reads it again only when one of its inputs changed, on disk
/// or in the overlay.
/// </summary>
/// <remarks>
/// A request compares the stamps of the inputs, which costs a few file checks, where a new environment reads the
/// constants file, <c>Objects.h</c> and every plugin script. Any thread may call it.
/// </remarks>
public sealed class IrisScriptEnvironmentCache
{
	private readonly object _lock = new();

	private IrisScriptEnvironment? _current;

	/// <summary>Gets the environment of the options, the one it gave last when its inputs are unchanged.</summary>
	public IrisScriptEnvironment GetEnvironment(IrisScriptCompilerOptions options, VirtualFileSystem? overlay = null)
	{
		ArgumentNullException.ThrowIfNull(options);

		lock (_lock)
		{
			if (_current is null || !_current.IsCurrent(options, overlay))
				_current = IrisScriptEnvironment.Load(options, overlay);

			return _current;
		}
	}
}
