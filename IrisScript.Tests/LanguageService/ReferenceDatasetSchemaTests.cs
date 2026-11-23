using System.Text.Json;
using IrisScript.LanguageService.Reference;
using IrisScript.Tests.Repository;

namespace IrisScript.Tests.LanguageService;

/// <summary>Holds each dataset of <c>ReferenceData</c> to the schema its <c>$schema</c> names.</summary>
[TestClass]
[TestCategory("Repository")]
public sealed class ReferenceDatasetSchemaTests
{
	private static string DataFolder => RepositoryPaths.Below("IrisScript.LanguageService", "ReferenceData");

	public static IEnumerable<object[]> Datasets =>
		Directory.EnumerateFiles(DataFolder, "*.json").Order(StringComparer.Ordinal).Select(path => new object[] { Path.GetFileName(path) });

	[TestMethod]
	[DynamicData(nameof(Datasets))]
	public void Dataset_KeepsItsSchema(string fileName)
	{
		using var dataset = JsonDocument.Parse(File.ReadAllText(Path.Combine(DataFolder, fileName)));

		string schemaPath = dataset.RootElement.GetProperty("$schema").GetString() ?? string.Empty;

		Assert.AreEqual(
			$"schemas/{SchemaStem(fileName)}.schema.json",
			schemaPath,
			"A dataset names the schema of its own name, and the overlay of a dialect, such as commands-overlay.tr5.json, the schema of the overlays."
		);

		using var schema = JsonDocument.Parse(File.ReadAllText(Path.Combine(DataFolder, schemaPath)));

		IReadOnlyList<string> findings = JsonSchemaSubset.Validate(schema.RootElement, dataset.RootElement);

		Assert.IsEmpty(findings, string.Join("\n", findings));
	}

	/// <summary>Gives the name of the schema of a dataset, which the overlay of every dialect shares: <c>commands-overlay.tr5.json</c> keeps <c>commands-overlay</c>.</summary>
	private static string SchemaStem(string fileName)
	{
		string stem = Path.GetFileNameWithoutExtension(fileName);
		int dialect = stem.IndexOf('.', StringComparison.Ordinal);

		return dialect < 0 ? stem : stem[..dialect];
	}

	[TestMethod]
	public void EverySchema_HasItsDataset_AndTheAssemblyEmbedsEachDataset()
	{
		string[] schemas =
		[
			.. Directory
				.EnumerateFiles(Path.Combine(DataFolder, "schemas"), "*.schema.json")
				.Select(path => Path.GetFileName(path).Replace(".schema.json", ".json", StringComparison.Ordinal))
				.Order(StringComparer.Ordinal),
		];

		string[] datasets =
		[
			.. Directory.EnumerateFiles(DataFolder, "*.json").Select(Path.GetFileName).OfType<string>().Order(StringComparer.Ordinal),
		];

		string[] families = [.. datasets.Select(dataset => SchemaStem(dataset) + ".json").Distinct(StringComparer.Ordinal)];

		Assert.AreSequenceEqual(families, schemas);
		Assert.AreSequenceEqual(datasets, ReferenceDataReader.FileNames().Order(StringComparer.Ordinal));
	}
}
