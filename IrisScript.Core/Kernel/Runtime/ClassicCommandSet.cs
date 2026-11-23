namespace IrisScript.Kernel.Runtime;

/// <summary>Names the table of classic <c>[Level]</c> and <c>[Title]</c> commands that a dialect has.</summary>
/// <remarks>
/// The catalog of the classic commands holds one base table, which is that of TR4, and a delta for each member, which says how
/// the table of that dialect differs from the base.
/// </remarks>
internal enum ClassicCommandSet
{
	/// <summary>The commands of TR4, which every other table starts from.</summary>
	Tr4,

	/// <summary>The commands of TR4 without <c>Weather=</c>, which TRNG adds its NG commands to.</summary>
	Trng,

	/// <summary>The commands of TR5, which are those of TR4 with a few differences.</summary>
	Tr5,
}
