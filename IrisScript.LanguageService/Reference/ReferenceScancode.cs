namespace IrisScript.LanguageService;

/// <summary>A keyboard scancode, which a command such as <c>CUST_ESCAPE_FLY_CAMERA</c> takes.</summary>
public sealed record ReferenceScancode
{
	public ReferenceScancode(int value, string name)
	{
		Value = value;
		Name = name;
	}

	/// <summary>Gets the scancode.</summary>
	public int Value { get; init; }

	/// <summary>Gets the key, such as <c>ESCAPE</c>.</summary>
	public string Name { get; init; }
}
