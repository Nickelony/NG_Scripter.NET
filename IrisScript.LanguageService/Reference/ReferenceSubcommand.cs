namespace IrisScript.LanguageService;

/// <summary>
/// A form of <c>Customize=</c> or <c>Parameters=</c> that its first argument, a constant such as <c>CUST_AMMO</c>,
/// selects.
/// </summary>
public sealed class ReferenceSubcommand
{
	public ReferenceSubcommand(string name, string text, IReadOnlyList<ReferenceParameter> parameters)
	{
		Name = name;
		Text = text;
		Parameters = parameters;
	}

	/// <summary>Gets the constant that selects the form.</summary>
	public string Name { get; init; }

	/// <summary>Gets the syntax line of the form.</summary>
	public string Text { get; init; }

	/// <summary>Gets the arguments of the line in order, which may be none when the help gives no syntax.</summary>
	public IReadOnlyList<ReferenceParameter> Parameters { get; init; }
}
