namespace IrisScript.LanguageService;

/// <summary>One damage argument of an enemy, as <c>scripter_constants.txt</c> writes it.</summary>
public sealed record EnemyDamageArgument
{
	public EnemyDamageArgument(int number, string minimum, string maximum, string defaultValue, string? note)
	{
		Number = number;
		Minimum = minimum;
		Maximum = maximum;
		Default = defaultValue;
		Note = note;
	}

	/// <summary>Gets the 1-based number of the argument.</summary>
	public int Number { get; init; }

	/// <summary>Gets the lowest value as written, such as <c>-1000</c>.</summary>
	public string Minimum { get; init; }

	/// <summary>Gets the highest value as written, such as <c>+1000</c>.</summary>
	public string Maximum { get; init; }

	/// <summary>
	/// Gets the default as written, which may be a remark such as <c>&lt;Formula&gt; ExtraFlame=ENABLED</c>.
	/// </summary>
	public string Default { get; init; }

	/// <summary>
	/// Gets the remark in angle brackets after the default, without them, or <see langword="null"/>.
	/// </summary>
	public string? Note { get; init; }

	/// <summary>
	/// Formats the argument as the Script Catalog shows it, such as <c>-128 to +127 (Default: 80)</c>.
	/// </summary>
	public override string ToString() =>
		Note is null ? $"{Minimum} to {Maximum} (Default: {Default})" : $"{Minimum} to {Maximum} (Default: {Default}) <{Note}>";
}
