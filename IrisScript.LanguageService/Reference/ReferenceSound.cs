namespace IrisScript.LanguageService;

/// <summary>A sound effect of the stock sound map.</summary>
public sealed class ReferenceSound
{
	public ReferenceSound(int index, string name, IReadOnlyList<string> samples)
	{
		Index = index;
		Name = name;
		Samples = samples;
	}

	/// <summary>Gets the sound effect number.</summary>
	public int Index { get; init; }

	/// <summary>Gets the name of the sound effect.</summary>
	public string Name { get; init; }

	/// <summary>Gets the samples it plays, which may be none.</summary>
	public IReadOnlyList<string> Samples { get; init; }
}
