using System.Globalization;
using System.Text.RegularExpressions;
using IrisScript.Constants;
using IrisScript.Kernel.Diagnostics;

namespace IrisScript.LanguageService.Reference;

/// <summary>
/// Reads the reference facts of <c>scripter_constants.txt</c> and of a plugin script, which share one grammar, with the
/// compiler's own readers.
/// </summary>
/// <remarks>
/// The values come from the compiler's <c>ConstantsFileParser</c>, so a constant reads the value a compile gives it;
/// only the remarks and the sections the compiler skips are read here.
/// </remarks>
internal static partial class ConstantsReferenceReader
{
	private const string ConstantsMarker = "<START_CONSTANTS>";

	/// <summary>Reads the constants of a file in the order of their first definition, each with its remark.</summary>
	/// <remarks>
	/// The sink takes the compiler's diagnostics of the file, so a line the compiler skips is skipped here too.
	/// </remarks>
	internal static IReadOnlyList<ReferenceConstant> ReadConstants(IReadOnlyList<string> lines, string filePath, DiagnosticSink diagnostics)
	{
		IReadOnlyDictionary<string, ConstantDefinition> values = ConstantsFileParser.Parse(lines, filePath, diagnostics);
		var constants = new List<ReferenceConstant>(values.Count);

		foreach ((int lineNumber, string text) in ConstantsFileSectionReader.Read(lines, ConstantsMarker))
		{
			int remarkStart = text.IndexOf(';');
			string definition = remarkStart < 0 ? text : text[..remarkStart];
			int colon = definition.IndexOf(':');

			if (colon < 0)
				continue;

			string name = definition[..colon].Trim();

			// A later line of a name, or a line the parser rejected, defines nothing the compiler reads.
			if (values.TryGetValue(name, out ConstantDefinition value) && value.Line == lineNumber)
				constants.Add(new ReferenceConstant(name, value.Value, remarkStart < 0 ? null : ReadRemark(text[(remarkStart + 1)..])));
		}

		return constants;
	}

	/// <summary>
	/// Reads the enemies of the <c>&lt;START_DAMAGE_ENEMY&gt;</c> section with their damage arguments.
	/// </summary>
	/// <remarks>
	/// A line that starts with an argument continues the enemy above it, and a line of another shape warns
	/// and is skipped.
	/// </remarks>
	internal static IReadOnlyList<EnemyDamage> ReadEnemyDamages(IReadOnlyList<string> lines, string filePath, DiagnosticSink diagnostics)
	{
		var enemies = new List<(int Slot, string Name, List<EnemyDamageArgument> Arguments)>();

		foreach ((int lineNumber, string text) in ConstantsFileSectionReader.Read(lines, "<START_DAMAGE_ENEMY>"))
		{
			Match enemy = EnemyLine().Match(text);
			string argumentText = enemy.Success ? enemy.Groups["argument"].Value : text;

			if (enemy.Success)
				enemies.Add((int.Parse(enemy.Groups["slot"].Value, CultureInfo.InvariantCulture), enemy.Groups["name"].Value, []));

			Match argument = DamageArgument().Match(argumentText);

			if (!argument.Success || enemies.Count == 0)
			{
				diagnostics.Warning(
					DiagnosticIds.EnemyDamageLineSkipped,
					$"The enemy damage line '{text}' is skipped, because it does not read SLOT: NAME ArgN: Range=[MIN / MAX] Default=VALUE",
					new SourceLocation(lineNumber, File: filePath)
				);
				continue;
			}

			enemies[^1].Arguments.Add(ReadArgument(argument));
		}

		return [.. enemies.Select(enemy => new EnemyDamage(enemy.Slot, enemy.Name, enemy.Arguments))];
	}

	/// <summary>
	/// Reads the keyboard scancodes of the <c>&lt;START_SCANCODES&gt;</c> section, each a decimal value and a key.
	/// </summary>
	internal static IReadOnlyList<ReferenceScancode> ReadScancodes(IReadOnlyList<string> lines, string filePath, DiagnosticSink diagnostics)
	{
		var scancodes = new List<ReferenceScancode>();

		foreach ((int lineNumber, string text) in ConstantsFileSectionReader.Read(lines, "<START_SCANCODES>"))
		{
			if (
				TrySplitPair(text, out string value, out string name)
				&& int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int code)
			)
			{
				scancodes.Add(new ReferenceScancode(code, name));
			}
			else
			{
				diagnostics.Warning(
					DiagnosticIds.ScancodeLineSkipped,
					$"The scancode line '{text}' is skipped, because it does not read VALUE:KEY",
					new SourceLocation(lineNumber, File: filePath)
				);
			}
		}

		return scancodes;
	}

	/// <summary>
	/// Reads the variable placeholders of the <c>&lt;START_PLACEFOLDERS&gt;</c> section, each four hexadecimal digits
	/// and a text.
	/// </summary>
	internal static IReadOnlyList<ReferencePlaceholder> ReadPlaceholders(IReadOnlyList<string> lines, string filePath, DiagnosticSink diagnostics)
	{
		var placeholders = new List<ReferencePlaceholder>();

		foreach ((int lineNumber, string text) in ConstantsFileSectionReader.Read(lines, "<START_PLACEFOLDERS>"))
		{
			if (TrySplitPair(text, out string code, out string description) && PlaceholderCode().IsMatch(code))
			{
				placeholders.Add(new ReferencePlaceholder(code, description));
			}
			else
			{
				diagnostics.Warning(
					DiagnosticIds.PlaceholderLineSkipped,
					$"The placeholder line '{text}' is skipped, because it does not read XXXX:TEXT",
					new SourceLocation(lineNumber, File: filePath)
				);
			}
		}

		return placeholders;
	}

	/// <summary>Reads a remark, a <c>&gt;</c> marking each line break, without the spaces that end its lines.</summary>
	/// <returns>The text, or <see langword="null"/> for a remark of blanks.</returns>
	private static string? ReadRemark(string remark)
	{
		string text = string.Join('\n', remark.Split('>').Select(line => line.TrimEnd())).Trim();
		return text.Length == 0 ? null : text;
	}

	private static EnemyDamageArgument ReadArgument(Match argument)
	{
		string rest = argument.Groups["rest"].Value.Trim();
		Match noted = NotedDefault().Match(rest);

		return new EnemyDamageArgument(
			number: int.Parse(argument.Groups["number"].Value, CultureInfo.InvariantCulture),
			minimum: argument.Groups["minimum"].Value,
			maximum: argument.Groups["maximum"].Value,
			defaultValue: noted.Success ? noted.Groups["default"].Value : rest,
			note: noted.Success && noted.Groups["note"].Success ? noted.Groups["note"].Value : null
		);
	}

	private static bool TrySplitPair(string text, out string key, out string value)
	{
		int colon = text.IndexOf(':');
		key = colon < 0 ? string.Empty : text[..colon].Trim();
		value = colon < 0 ? string.Empty : text[(colon + 1)..].Trim();

		return key.Length > 0 && value.Length > 0;
	}

	[GeneratedRegex(@"^(?<slot>\d+):\s*(?<name>\S+)\s+(?<argument>Arg\d+:.*)$")]
	private static partial Regex EnemyLine();

	[GeneratedRegex(@"^Arg(?<number>\d+):\s*Range=\[\s*(?<minimum>[-+]?\d+)\s*/\s*(?<maximum>[-+]?\d+)\s*\]\s*Default=(?<rest>.*)$")]
	private static partial Regex DamageArgument();

	[GeneratedRegex(@"^(?<default>\S+)(?:\s*<(?<note>[^>]*)>)?$")]
	private static partial Regex NotedDefault();

	[GeneratedRegex("^[0-9A-Fa-f]{4}$")]
	private static partial Regex PlaceholderCode();
}
