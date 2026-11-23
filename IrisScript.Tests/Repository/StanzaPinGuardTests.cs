using System.Reflection;
using System.Text.RegularExpressions;

namespace IrisScript.Tests.Repository;

/// <summary>
/// Holds the <c>ZA</c> severity pins of <c>.editorconfig</c> to the rules of the Stanza checkout, because an ID
/// that names no rule is ignored without a report.
/// </summary>
/// <remarks>
/// The checkout is the one the build loaded its analyzers from. The test project bakes the evaluated
/// <c>StanzaRepoRoot</c> property into the assembly, so a <c>-p:StanzaRepoRoot</c> argument and an environment
/// variable of that name move the guard together with the analyzers. The guard is inconclusive when the checkout
/// is absent, and when <c>-p:StanzaRepoRoot=none</c> dropped the Stanza rules.
/// </remarks>
[TestClass]
[TestCategory("Repository")]
public sealed class StanzaPinGuardTests
{
	private const string CheckoutMetadataKey = "StanzaRepoRoot";
	private const string PinnedSection = "*.cs";

	private static readonly Regex s_pinLine = new(@"^dotnet_diagnostic\.(ZA\d{4})\.severity\s*=", RegexOptions.Multiline);
	private static readonly Regex s_ruleFile = new(@"^(ZA\d{4})-", RegexOptions.None);

	[TestMethod]
	public void EditorConfig_PinsEachRuleOfTheStanzaCheckoutOnce()
	{
		string configured = BuiltCheckout();

		if (configured.Equals("none", StringComparison.OrdinalIgnoreCase))
			Assert.Inconclusive("The build dropped the Stanza rules with StanzaRepoRoot=none, so the pins have no rules to be compared with.");

		string rules = Path.Combine(Path.GetFullPath(configured, RepositoryPaths.Root()), "docs", "rules");

		if (!Directory.Exists(rules))
			Assert.Inconclusive($"No Stanza checkout holds '{rules}', so the pins cannot be compared with its rules.");

		string[] ruleIds = [.. Directory.EnumerateFiles(rules, "ZA*.md").Select(file => s_ruleFile.Match(Path.GetFileName(file)).Groups[1].Value)];

		Assert.IsNotEmpty(ruleIds, "The checkout holds no rule page.");

		string[] drift = [.. FindDrift(PinsBySection(File.ReadAllText(RepositoryPaths.Below(".editorconfig"))), ruleIds)];

		Assert.IsEmpty(
			drift,

			"Each rule of the Stanza checkout needs one pin in the [*.cs] section of .editorconfig, and a pin in any section names a rule:\n"
				+ string.Join("\n", drift)
		);
	}

	// The sample pins one rule twice, one that no rule has, leaves one rule unpinned, and holds a later section that pins again and
	// pins a rule that does not exist.
	[TestMethod]
	public void FindDrift_ReportsAnUnpinnedRuleAnUnknownPinAndARepeatedPin()
	{
		const string sample = """
			root = true

			[*.cs]
			dotnet_diagnostic.ZA0001.severity = warning
			dotnet_diagnostic.ZA0001.severity = none
			dotnet_diagnostic.ZA0002.severity = warning
			dotnet_diagnostic.ZA9999.severity = warning
			dotnet_diagnostic.IDE0005.severity = warning

			[Tests/**.cs]
			dotnet_diagnostic.ZA0003.severity = none
			dotnet_diagnostic.ZA8888.severity = none
			""";

		string[] drift = [.. FindDrift(PinsBySection(sample), ["ZA0001", "ZA0002", "ZA0003"])];

		CollectionAssert.AreEqual(
			new[] { "ZA0001 is pinned 2 times.", "ZA0003 has no pin.", "ZA8888 names no rule in [Tests/**.cs].", "ZA9999 names no rule in [*.cs]." },
			drift,
			string.Join("\n", drift)
		);
	}

	private static string BuiltCheckout()
	{
		string? configured = typeof(StanzaPinGuardTests)
			.Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
			.FirstOrDefault(attribute => attribute.Key == CheckoutMetadataKey)
			?.Value;

		if (string.IsNullOrWhiteSpace(configured))
			Assert.Fail($"The test project bakes no '{CheckoutMetadataKey}' metadata, so the guard cannot tell which checkout the build used.");

		return configured;
	}

	// A section runs from its header to the next one, and the preamble before the first header holds no pin.
	private static (string Section, string[] Pins)[] PinsBySection(string editorConfig)
	{
		return
		[
			.. Regex
				.Split(editorConfig, @"^\[", RegexOptions.Multiline)
				.Skip(1)
				.Select(text => (Section: text[..text.IndexOf(']')], Pins: PinIds(text))),
		];
	}

	private static string[] PinIds(string section) => [.. s_pinLine.Matches(section).Select(match => match.Groups[1].Value)];

	// Only the [*.cs] section holds one pin for each rule; a later section only overrides them for some files, so it needs no pin for a rule.
	private static IEnumerable<string> FindDrift((string Section, string[] Pins)[] sections, string[] ruleIds)
	{
		string[] pins = [.. sections.Where(section => section.Section == PinnedSection).SelectMany(section => section.Pins)];

		foreach (string id in ruleIds.Order(StringComparer.Ordinal))
		{
			int count = pins.Count(pin => pin == id);

			if (count == 0)
				yield return id + " has no pin.";
			else if (count > 1)
				yield return id + " is pinned " + count + " times.";
		}

		IEnumerable<string> unknown = sections
			.SelectMany(section => section.Pins.Distinct().Where(pin => !ruleIds.Contains(pin)).Select(pin => (section.Section, Pin: pin)))
			.Distinct()
			.OrderBy(entry => entry.Pin, StringComparer.Ordinal)
			.ThenBy(entry => entry.Section, StringComparer.Ordinal)
			.Select(entry => $"{entry.Pin} names no rule in [{entry.Section}].");

		foreach (string message in unknown)
			yield return message;
	}
}
