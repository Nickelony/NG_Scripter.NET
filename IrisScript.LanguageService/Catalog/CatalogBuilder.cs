using System.Globalization;
using IrisScript.Kernel.Runtime;
using IrisScript.LanguageService.Features;
using IrisScript.LanguageService.Reference;

namespace IrisScript.LanguageService.Catalog;

/// <summary>Fills the categories of <c>catalogs.json</c> with the rows of an environment.</summary>
/// <remarks>
/// Each category's rows are built here by column identity, and the category's column list orders them, so the data
/// and the code agree by name; the dataset tests check that each side fills what the other names.
/// </remarks>
internal static class CatalogBuilder
{
	internal static IReadOnlyList<ReferenceCatalog> Build(IrisScriptEnvironment environment, DialectProfile profile)
	{
		var catalogs = new List<ReferenceCatalog>();

		foreach (CatalogInfo info in ReferenceDataReader.Shared.Catalogs.Where(catalog => !catalog.NeedsNgLayer || profile.Supports(DialectFeature.NgCommands)))
		{
			ReferenceCatalogRow[] rows =
			[
				.. RowsOf(info.Id, environment, profile)
					.Select(row => new ReferenceCatalogRow(
						[.. info.Columns.Select(column => row.Values.GetValueOrDefault(column.Id, string.Empty))],
						row.Description
					)),
			];

			catalogs.Add(new ReferenceCatalog(info.Id, info.Title, info.Columns, info.CopyColumnId, info.HasDescriptions, rows));
		}

		return catalogs;
	}

	/// <summary>
	/// Builds the rows of a category by column identity, or throws for a category the code does not know.
	/// </summary>
	/// <exception cref="InvalidOperationException">No code builds the rows of <paramref name="id"/>.</exception>
	internal static IEnumerable<(Dictionary<string, string> Values, string? Description)> RowsOf(
		string id,
		IrisScriptEnvironment environment,
		DialectProfile profile
	)
	{
		IrisScriptReference reference = environment.Reference;

		return id switch
		{
			"mnemonicConstants" =>
			[
				.. reference.Constants.Select(constant =>
					Row(constant.Description, ("decimal", Decimal(constant.Value)), ("hex", Hexadecimal(constant.Value)), ("macro", constant.Name))
				),
				.. environment.PluginConstants.Select(constant =>
					Row(constant.Description, ("decimal", Decimal(constant.Value)), ("hex", Hexadecimal(constant.Value)), ("macro", constant.Name))
				),
			],
			"enemyDamageValues" => reference.EnemyDamages.Select(EnemyRow),
			"keyboardScancodes" => reference.Scancodes.Select(code =>
				Row(
					null,
					("decimal", Decimal(code.Value)),
					("hex", "$" + code.Value.ToString("X2", CultureInfo.InvariantCulture)),
					("description", code.Name)
				)
			),
			"ocbList" => reference.Ocbs.Select(ocb => Row(ocb.Description, ("name", ocb.Name))),
			"oldCommandsList" => OldCommands(reference, profile),
			"newCommandsList" => NewCommands(reference, profile),
			"soundIndices" => reference.Sounds.Select(sound =>
				Row(
					null,
					("decimal", Decimal(sound.Index)),
					("hex", Hexadecimal(sound.Index)),
					("macro", sound.Name),
					("sounds", string.Join(' ', sound.Samples))
				)
			),
			"moveableSlotIndices" => SlotRows(environment.Moveables.Count > 0 ? environment.Moveables : reference.DefaultMoveables),
			"staticObjectIndices" => SlotRows(environment.Statics.Count > 0 ? environment.Statics : reference.DefaultStatics),
			"variablePlaceholders" => reference.Placeholders.Select(placeholder =>
				Row(null, ("variable", "#" + placeholder.Code), ("description", placeholder.Description))
			),
			_ => throw new InvalidOperationException($"No code builds the rows of the catalog {id}."),
		};
	}

	/// <summary>
	/// Lists the sections of a script, then the classic commands with their <c>=</c>, then the classic help topics, as
	/// the WinForms studio listed them.
	/// </summary>
	private static IEnumerable<(Dictionary<string, string>, string?)> OldCommands(IrisScriptReference reference, DialectProfile profile)
	{
		return
		[
			.. reference
				.Sections.Where(section => !section.IsLanguageSection)
				.Select(section => Row(section.Description, ("name", $"[{section.Name}]"))),
			.. reference
				.Commands.Where(command => command.Kind == ReferenceCommandKind.Classic && CommandScopes.IsOffered(command, profile))
				.Select(command => Row(command.Description, ("name", command.Name + "="))),
			.. reference
				.Topics.Where(topic => topic.Kind == ReferenceCommandKind.Classic)
				.Select(topic => Row(topic.Description, ("name", topic.Name))),
		];
	}

	/// <summary>
	/// Lists the directives, then the NG commands with their <c>=</c>, as the WinForms studio listed them.
	/// </summary>
	private static IEnumerable<(Dictionary<string, string>, string?)> NewCommands(IrisScriptReference reference, DialectProfile profile)
	{
		return
		[
			.. reference
				.Commands.Where(command => command.Kind == ReferenceCommandKind.Directive && CommandScopes.IsOffered(command, profile))
				.Select(command => Row(command.Description, ("name", command.Name))),
			.. reference
				.Commands.Where(command => command.Kind == ReferenceCommandKind.Ng && CommandScopes.IsOffered(command, profile))
				.Select(command => Row(command.Description, ("name", command.Name + "="))),
		];
	}

	private static (Dictionary<string, string>, string?) EnemyRow(EnemyDamage enemy)
	{
		(Dictionary<string, string> values, string? description) = Row(null, ("decimal", Decimal(enemy.Slot)), ("macro", enemy.Name));

		foreach (EnemyDamageArgument argument in enemy.Arguments)
			values["argument" + argument.Number.ToString(CultureInfo.InvariantCulture)] = argument.ToString();

		return (values, description);
	}

	private static IEnumerable<(Dictionary<string, string>, string?)> SlotRows(IReadOnlyList<ReferenceSlot> slots) =>
		slots.Select(slot => Row(null, ("decimal", Decimal(slot.Index)), ("hex", Hexadecimal(slot.Index)), ("macro", slot.Name)));

	private static (Dictionary<string, string> Values, string? Description) Row(string? description, params (string Column, string Value)[] values) =>
		(values.ToDictionary(value => value.Column, value => value.Value, StringComparer.Ordinal), description);

	private static string Decimal(int value) => value.ToString(CultureInfo.InvariantCulture);

	/// <summary>
	/// Writes a value as the WinForms studio wrote it: four hexadecimal digits, a negative value as its 16-bit pattern,
	/// and a wider value with every digit.
	/// </summary>
	internal static string Hexadecimal(int value)
	{
		string digits = value switch
		{
			>= short.MinValue and < 0 => ((ushort)value).ToString("X4", CultureInfo.InvariantCulture),
			>= 0 and <= ushort.MaxValue => value.ToString("X4", CultureInfo.InvariantCulture),
			_ => ((uint)value).ToString("X", CultureInfo.InvariantCulture),
		};

		return "$" + digits;
	}
}
