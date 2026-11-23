using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace IrisScript.Tests.LanguageService;

/// <summary>
/// Checks a JSON value against a JSON Schema written with the keywords the dataset schemas use, and fails on any other.
/// </summary>
/// <remarks>
/// A keyword it does not know is a finding rather than a pass, wherever the schema holds it, whether or not any value reaches
/// it, and so is a form of a keyword that it only half checks: an <c>additionalProperties</c> that is no boolean, and
/// keywords beside a <c>$ref</c>. A schema therefore cannot hold a rule that no test checks.
/// </remarks>
internal static class JsonSchemaSubset
{
	private static readonly HashSet<string> s_annotations = ["$schema", "$id", "title", "description", "$defs"];

	private static readonly HashSet<string> s_keywords =
	[
		"type",
		"properties",
		"required",
		"additionalProperties",
		"items",
		"minItems",
		"enum",
		"minLength",
		"minimum",
		"pattern",
		"$ref",
	];

	/// <summary>Lists each place where the value breaks the schema, as <c>path: finding</c>.</summary>
	internal static IReadOnlyList<string> Validate(JsonElement schema, JsonElement value)
	{
		var findings = new List<string>();

		CheckSchema(schema, "$", findings);
		Check(schema, schema, value, "$", findings);

		return findings;
	}

	/// <summary>Reports each keyword of the schema and of its subschemas that this validator does not check.</summary>
	private static void CheckSchema(JsonElement schema, string path, List<string> findings)
	{
		foreach (JsonProperty keyword in schema.EnumerateObject())
		{
			if (!s_annotations.Contains(keyword.Name) && !s_keywords.Contains(keyword.Name))
				findings.Add($"{path}: the schema keyword '{keyword.Name}' is not supported");
		}

		if (schema.TryGetProperty("$ref", out _))
		{
			string[] beside = [.. schema.EnumerateObject().Select(keyword => keyword.Name).Where(name => name != "$ref" && !s_annotations.Contains(name))];

			if (beside.Length > 0)
				findings.Add($"{path}: the keywords {string.Join(", ", beside)} beside '$ref' are not supported");
		}

		if (schema.TryGetProperty("additionalProperties", out JsonElement additional) && additional.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
			findings.Add($"{path}: 'additionalProperties' takes true or false only");

		if (schema.TryGetProperty("properties", out JsonElement properties))
		{
			foreach (JsonProperty property in properties.EnumerateObject())
				CheckSchema(property.Value, $"{path}.properties.{property.Name}", findings);
		}

		if (schema.TryGetProperty("$defs", out JsonElement definitions))
		{
			foreach (JsonProperty definition in definitions.EnumerateObject())
				CheckSchema(definition.Value, $"{path}.$defs.{definition.Name}", findings);
		}

		if (schema.TryGetProperty("items", out JsonElement items))
			CheckSchema(items, $"{path}.items", findings);
	}

	private static void Check(JsonElement root, JsonElement schema, JsonElement value, string path, List<string> findings)
	{
		if (schema.TryGetProperty("$ref", out JsonElement reference))
		{
			Check(root, Resolve(root, reference.GetString() ?? string.Empty), value, path, findings);
			return;
		}

		if (schema.TryGetProperty("type", out JsonElement type) && !HasType(value, type.GetString() ?? string.Empty))
		{
			findings.Add($"{path}: expected {type.GetString()}, found {value.ValueKind}");
			return;
		}

		if (schema.TryGetProperty("enum", out JsonElement options) && !options.EnumerateArray().Any(option => SameValue(option, value)))
			findings.Add($"{path}: {value.GetRawText()} is not one of {options.GetRawText()}");

		switch (value.ValueKind)
		{
			case JsonValueKind.Object:
				CheckObject(root, schema, value, path, findings);
				break;

			case JsonValueKind.Array:
				CheckArray(root, schema, value, path, findings);
				break;

			case JsonValueKind.String:
				CheckString(schema, value.GetString() ?? string.Empty, path, findings);
				break;

			case JsonValueKind.Number:
				if (schema.TryGetProperty("minimum", out JsonElement minimum) && value.GetDouble() < minimum.GetDouble())
					findings.Add($"{path}: {value.GetRawText()} is below {minimum.GetRawText()}");

				break;
		}
	}

	private static void CheckObject(JsonElement root, JsonElement schema, JsonElement value, string path, List<string> findings)
	{
		if (schema.TryGetProperty("required", out JsonElement required))
		{
			foreach (JsonElement name in required.EnumerateArray())
			{
				if (!value.TryGetProperty(name.GetString() ?? string.Empty, out _))
					findings.Add($"{path}: the property '{name.GetString()}' is missing");
			}
		}

		bool closed = schema.TryGetProperty("additionalProperties", out JsonElement additional) && additional.ValueKind == JsonValueKind.False;
		bool hasProperties = schema.TryGetProperty("properties", out JsonElement properties);

		foreach (JsonProperty property in value.EnumerateObject())
		{
			if (hasProperties && properties.TryGetProperty(property.Name, out JsonElement propertySchema))
				Check(root, propertySchema, property.Value, $"{path}.{property.Name}", findings);
			else if (closed)
				findings.Add($"{path}: the property '{property.Name}' is not allowed");
		}
	}

	private static void CheckArray(JsonElement root, JsonElement schema, JsonElement value, string path, List<string> findings)
	{
		if (schema.TryGetProperty("minItems", out JsonElement minItems) && value.GetArrayLength() < minItems.GetInt32())
			findings.Add($"{path}: {value.GetArrayLength()} items, fewer than {minItems.GetInt32()}");

		if (!schema.TryGetProperty("items", out JsonElement items))
			return;

		int index = 0;

		foreach (JsonElement item in value.EnumerateArray())
			Check(root, items, item, $"{path}[{index++}]", findings);
	}

	private static void CheckString(JsonElement schema, string text, string path, List<string> findings)
	{
		if (schema.TryGetProperty("minLength", out JsonElement minLength) && text.Length < minLength.GetInt32())
			findings.Add($"{path}: '{text}' is shorter than {minLength.GetInt32()}");

		if (
			schema.TryGetProperty("pattern", out JsonElement pattern)
			&& !Regex.IsMatch(text, pattern.GetString() ?? string.Empty, RegexOptions.CultureInvariant)
		)
		{
			findings.Add($"{path}: '{text}' does not match {pattern.GetString()}");
		}
	}

	private static bool SameValue(JsonElement option, JsonElement value)
	{
		if (option.ValueKind != value.ValueKind)
			return false;

		return option.ValueKind switch
		{
			JsonValueKind.String => option.GetString() == value.GetString(),
			JsonValueKind.Number => option.GetRawText() == value.GetRawText(),
			_ => option.ValueKind is JsonValueKind.True or JsonValueKind.False or JsonValueKind.Null,
		};
	}

	private static bool HasType(JsonElement value, string type)
	{
		return type switch
		{
			"object" => value.ValueKind == JsonValueKind.Object,
			"array" => value.ValueKind == JsonValueKind.Array,
			"string" => value.ValueKind == JsonValueKind.String,
			"boolean" => value.ValueKind is JsonValueKind.True or JsonValueKind.False,
			"integer" => value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out _),
			"number" => value.ValueKind == JsonValueKind.Number,
			_ => false,
		};
	}

	private static JsonElement Resolve(JsonElement root, string reference)
	{
		const string prefix = "#/$defs/";

		if (
			!reference.StartsWith(prefix, StringComparison.Ordinal)
			|| !root.GetProperty("$defs").TryGetProperty(reference[prefix.Length..], out JsonElement target)
		)
		{
			throw new InvalidOperationException(
				string.Create(CultureInfo.InvariantCulture, $"The reference '{reference}' names no definition of the schema.")
			);
		}

		return target;
	}
}
