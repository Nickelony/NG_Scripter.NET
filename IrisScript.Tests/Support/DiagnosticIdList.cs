using System.Reflection;

namespace IrisScript.Tests.Support;

/// <summary>Lists the named diagnostic codes of the compiler by reflection, so a test reads them without a copy.</summary>
internal static class DiagnosticIdList
{
	/// <summary>Gets the name and the code of each <see cref="DiagnosticIds"/> constant, in declaration order.</summary>
	internal static IReadOnlyList<(string Name, string Code)> All { get; } =
	[
		.. typeof(DiagnosticIds)
			.GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)
			.Where(field => field.IsLiteral && field.FieldType == typeof(string))
			.OrderBy(field => field.MetadataToken)
			.Select(field => (field.Name, (string)field.GetRawConstantValue()!)),
	];
}
