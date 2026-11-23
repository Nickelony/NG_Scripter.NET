using System.Text.Json;
using IrisScript.LanguageService.Catalog;

namespace IrisScript.LanguageService.Reference;

/// <summary>
/// Reads the datasets that the assembly embeds from <c>ReferenceData</c>, the facts the constants file lacks, which every dialect
/// shares: the catalogs, the OCBs, the sounds and the default slots.
/// </summary>
/// <remarks>
/// A dataset that does not read is a defect of the build, which the dataset tests catch, so a failure throws. The documentation of a
/// dialect is the job of <see cref="CommandDocsReader"/>.
/// </remarks>
internal static class ReferenceDataReader
{
	private static readonly JsonSerializerOptions s_options = new()
	{
		PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
		ReadCommentHandling = JsonCommentHandling.Disallow,
		UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Skip,
	};

	private static readonly Lazy<ReferenceData> s_shared = new(Read, LazyThreadSafetyMode.ExecutionAndPublication);

	/// <summary>Gets the datasets that every dialect shares, read once on first use.</summary>
	internal static ReferenceData Shared => s_shared.Value;

	/// <summary>Opens the text of an embedded dataset, such as <c>catalogs.json</c>.</summary>
	/// <exception cref="InvalidOperationException">The assembly embeds no dataset of that name.</exception>
	internal static string ReadText(string fileName)
	{
		using Stream stream =
			typeof(ReferenceDataReader).Assembly.GetManifestResourceStream("ReferenceData." + fileName)
			?? throw new InvalidOperationException($"The assembly embeds no dataset named {fileName}.");

		using var reader = new StreamReader(stream);
		return reader.ReadToEnd();
	}

	/// <summary>Lists the file names of the embedded datasets.</summary>
	internal static IEnumerable<string> FileNames() =>
		typeof(ReferenceDataReader)
			.Assembly.GetManifestResourceNames()
			.Where(name => name.StartsWith("ReferenceData.", StringComparison.Ordinal))
			.Select(name => name["ReferenceData.".Length..]);

	private static ReferenceData Read()
	{
		OcbsFile ocbs = Deserialize<OcbsFile>("ocbs.json");
		SoundsFile sounds = Deserialize<SoundsFile>("sounds.json");
		SlotsFile slots = Deserialize<SlotsFile>("default-slots.json");
		CatalogsFile catalogs = Deserialize<CatalogsFile>("catalogs.json");

		return new ReferenceData(
			Ocbs: [.. ocbs.Ocbs.Select(ocb => new ReferenceOcb(ocb.Name, ocb.Description))],
			Sounds: [.. sounds.Sounds.Select(sound => new ReferenceSound(sound.Index, sound.Name, sound.Samples))],
			Moveables: [.. slots.Moveables.Select(slot => new ReferenceSlot(slot.Index, slot.Name))],
			Statics: [.. slots.Statics.Select(slot => new ReferenceSlot(slot.Index, slot.Name))],
			Catalogs: [.. catalogs.Catalogs.Select(ToCatalog)]
		);
	}

	/// <summary>Reads an embedded dataset as a model.</summary>
	/// <exception cref="InvalidOperationException">The assembly embeds no such dataset, or the dataset is empty.</exception>
	internal static T Deserialize<T>(string fileName) =>
		JsonSerializer.Deserialize<T>(ReadText(fileName), s_options) ?? throw new InvalidOperationException($"The dataset {fileName} is empty.");

	private static CatalogInfo ToCatalog(CatalogEntry entry)
	{
		return new CatalogInfo(
			entry.Id,
			entry.Title,
			NeedsNgLayer: entry.NeedsNgLayer,
			entry.CopyColumn,
			entry.HasDescriptions,
			Columns:
			[
				.. entry.Columns.Select(column => new ReferenceCatalogColumn(column.Id, column.Header, ToColumnKind(column.Kind), column.Priority)),
			]
		);
	}

	private static ReferenceCatalogColumnKind ToColumnKind(string kind)
	{
		return kind switch
		{
			"identity" => ReferenceCatalogColumnKind.Identity,
			"number" => ReferenceCatalogColumnKind.Number,
			"shortText" => ReferenceCatalogColumnKind.ShortText,
			"longText" => ReferenceCatalogColumnKind.LongText,
			_ => throw new InvalidOperationException($"The column kind '{kind}' is unknown."),
		};
	}

	private sealed record OcbsFile(OcbEntry[] Ocbs);

	private sealed record OcbEntry(string Name, string Description);

	private sealed record SoundsFile(SoundEntry[] Sounds);

	private sealed record SoundEntry(int Index, string Name, string[] Samples);

	private sealed record SlotsFile(SlotEntry[] Moveables, SlotEntry[] Statics);

	private sealed record SlotEntry(int Index, string Name);

	private sealed record CatalogsFile(CatalogEntry[] Catalogs);

	private sealed record CatalogEntry(string Id, string Title, bool NeedsNgLayer, string CopyColumn, bool HasDescriptions, ColumnEntry[] Columns);

	private sealed record ColumnEntry(string Id, string Header, string Kind, int Priority);
}
