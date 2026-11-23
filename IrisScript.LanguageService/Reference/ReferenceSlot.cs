namespace IrisScript.LanguageService;

/// <summary>A moveable slot or a static object, by its position in <c>Objects.h</c>.</summary>
public sealed record ReferenceSlot
{
	public ReferenceSlot(int index, string name)
	{
		Index = index;
		Name = name;
	}

	/// <summary>Gets the position, which a script may write in place of the name.</summary>
	public int Index { get; init; }

	/// <summary>Gets the name in <c>Objects.h</c>.</summary>
	public string Name { get; init; }
}
