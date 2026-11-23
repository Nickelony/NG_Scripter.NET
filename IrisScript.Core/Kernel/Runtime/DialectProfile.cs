namespace IrisScript.Kernel.Runtime;

/// <summary>What a script dialect takes, so a step asks the profile instead of the dialect.</summary>
/// <remarks>
/// The classic commands are the base of every dialect, and the profile lists the layers above them. A dialect
/// that differs by a layer is a new entry of <see cref="For"/>, and no step of the compile changes.
/// </remarks>
internal sealed record DialectProfile
{
	/// <summary>Gets the profile of the TRNG compiler, which takes the classic commands and every NG feature.</summary>
	internal static DialectProfile Trng { get; } =
		new(
			IrisScriptDialect.Trng,
			name: nameof(IrisScriptDialect.Trng).ToUpperInvariant(),
			takes: "the classic commands, the NG commands and the directives",
			DialectFeature.NgCommands | DialectFeature.Plugins | DialectFeature.ImportFiles | DialectFeature.Directives | DialectFeature.ExtraNgStrings,
			ClassicRules.Trng
		);

	/// <summary>Gets the profile of the TR4 <c>script.exe</c>, which takes the classic commands alone.</summary>
	internal static DialectProfile Tr4 { get; } =
		new(IrisScriptDialect.Tr4, name: nameof(IrisScriptDialect.Tr4).ToUpperInvariant(), takes: "the classic commands alone", DialectFeature.None, ClassicRules.Tr4);

	/// <summary>Gets the profile of the TR5 script, which takes the classic commands alone.</summary>
	internal static DialectProfile Tr5 { get; } =
		new(IrisScriptDialect.Tr5, name: nameof(IrisScriptDialect.Tr5).ToUpperInvariant(), takes: "the classic commands alone", DialectFeature.None, ClassicRules.Tr5);

	/// <summary>Gets every profile, which a diagnostic searches for the dialect that has a command.</summary>
	internal static IReadOnlyList<DialectProfile> All { get; } = [Tr4, Tr5, Trng];

	private DialectProfile(IrisScriptDialect dialect, string name, string takes, DialectFeature features, ClassicRules classic)
	{
		Dialect = dialect;
		Name = name;
		Takes = takes;
		Classic = classic;
		Features = features;
	}

	/// <summary>Gets the dialect this profile describes.</summary>
	internal IrisScriptDialect Dialect { get; }

	/// <summary>Gets the name a diagnostic gives the dialect, such as <c>TR4</c>.</summary>
	internal string Name { get; }

	/// <summary>Gets the words that say what the dialect takes, which a diagnostic gives after <see cref="Name"/>.</summary>
	internal string Takes { get; }

	/// <summary>Gets the rules the dialect reads the classic commands by.</summary>
	internal ClassicRules Classic { get; }

	/// <summary>Gets the features of the layers above the classic commands that the dialect takes.</summary>
	internal DialectFeature Features { get; }

	/// <summary>Gets the profile of a dialect.</summary>
	/// <exception cref="ArgumentOutOfRangeException"><paramref name="dialect"/> is not a defined dialect.</exception>
	internal static DialectProfile For(IrisScriptDialect dialect)
	{
		return dialect switch
		{
			IrisScriptDialect.Trng => Trng,
			IrisScriptDialect.Tr4 => Tr4,
			IrisScriptDialect.Tr5 => Tr5,
			_ => throw new ArgumentOutOfRangeException(nameof(dialect), dialect, "The dialect is not defined."),
		};
	}

	/// <summary>Tells whether the dialect takes a feature.</summary>
	internal bool Supports(DialectFeature feature) => (Features & feature) == feature;
}
