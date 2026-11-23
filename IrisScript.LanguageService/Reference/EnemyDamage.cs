namespace IrisScript.LanguageService;

/// <summary>An enemy whose damage <c>Enemy=</c> sets, with the range and default of each damage argument.</summary>
public sealed class EnemyDamage
{
	public EnemyDamage(int slot, string name, IReadOnlyList<EnemyDamageArgument> arguments)
	{
		Slot = slot;
		Name = name;
		Arguments = arguments;
	}

	/// <summary>Gets the moveable slot of the enemy.</summary>
	public int Slot { get; init; }

	/// <summary>Gets the slot name.</summary>
	public string Name { get; init; }

	/// <summary>Gets the damage arguments in order.</summary>
	public IReadOnlyList<EnemyDamageArgument> Arguments { get; init; }
}
