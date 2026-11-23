using System.Text.Json;

namespace IrisScript.Tests.LanguageService;

[TestClass]
[TestCategory("Fast")]
public sealed class JsonSchemaSubsetTests
{
	private const string Schema = """
		{
		  "type": "object",
		  "required": ["items"],
		  "additionalProperties": false,
		  "properties": {
		    "items": { "type": "array", "minItems": 1, "items": { "$ref": "#/$defs/item" } }
		  },
		  "$defs": {
		    "item": {
		      "type": "object",
		      "required": ["name"],
		      "additionalProperties": false,
		      "properties": {
		        "name": { "type": "string", "pattern": "^[A-Z]+$", "minLength": 2 },
		        "kind": { "enum": ["a", "b"] },
		        "index": { "type": "integer", "minimum": 0 }
		      }
		    }
		  }
		}
		""";

	[TestMethod]
	public void Validate_ValueThatKeepsTheSchema_HasNoFinding()
	{
		Assert.IsEmpty(Validate(Schema, """{ "items": [ { "name": "AB", "kind": "a", "index": 0 } ] }"""));
	}

	// The sample breaks each keyword once: a missing property, an extra one, a pattern, a length, an enum, a type and a minimum.
	[TestMethod]
	public void Validate_ReportsEachBrokenKeyword()
	{
		const string value = """
			{ "items": [ { "kind": "c", "extra": 1 }, { "name": "a" }, { "name": "ABC", "index": -1 }, { "name": 5 } ], "other": true }
			""";

		Assert.AreSequenceEqual(
			[
				"$.items[0]: the property 'name' is missing",
				"$.items[0].kind: \"c\" is not one of [\"a\", \"b\"]",
				"$.items[0]: the property 'extra' is not allowed",
				"$.items[1].name: 'a' is shorter than 2",
				"$.items[1].name: 'a' does not match ^[A-Z]+$",
				"$.items[2].index: -1 is below 0",
				"$.items[3].name: expected string, found Number",
				"$: the property 'other' is not allowed",
			],
			Validate(Schema, value)
		);
	}

	[TestMethod]
	public void Validate_SchemaWithAKeywordItDoesNotKnow_ReportsIt()
	{
		Assert.AreSequenceEqual(
			["$: the schema keyword 'uniqueItems' is not supported"],
			Validate("""{ "type": "array", "uniqueItems": true }""", "[]")
		);
	}

	// The keyword stands in a subschema that no value reaches, and a property of a definition that nothing references.
	[TestMethod]
	public void Validate_ReportsAnUnknownKeywordOfASubschemaNoValueVisits()
	{
		const string schema = """
			{
			  "type": "object",
			  "properties": { "never": { "type": "string", "format": "date" } },
			  "$defs": { "unused": { "type": "array", "items": { "uniqueItems": true } } }
			}
			""";

		Assert.AreSequenceEqual(
			[
				"$.properties.never: the schema keyword 'format' is not supported",
				"$.$defs.unused.items: the schema keyword 'uniqueItems' is not supported",
			],
			Validate(schema, "{}")
		);
	}

	[TestMethod]
	public void Validate_ReportsAnAdditionalPropertiesThatIsNoBoolean_AndKeywordsBesideARef()
	{
		const string schema = """
			{
			  "type": "object",
			  "additionalProperties": { "type": "string" },
			  "properties": { "name": { "$ref": "#/$defs/name", "minLength": 2, "description": "kept" } },
			  "$defs": { "name": { "type": "string" } }
			}
			""";

		Assert.AreSequenceEqual(
			["$: 'additionalProperties' takes true or false only", "$.properties.name: the keywords minLength beside '$ref' are not supported"],
			Validate(schema, "{}")
		);
	}

	private static IReadOnlyList<string> Validate(string schema, string value)
	{
		using var schemaDocument = JsonDocument.Parse(schema);
		using var valueDocument = JsonDocument.Parse(value);

		return JsonSchemaSubset.Validate(schemaDocument.RootElement, valueDocument.RootElement);
	}
}
