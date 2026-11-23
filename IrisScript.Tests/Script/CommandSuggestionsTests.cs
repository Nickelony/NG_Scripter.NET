using IrisScript.Kernel.Runtime;
using IrisScript.Script;

namespace IrisScript.Tests.Script;

[TestClass]
[TestCategory("Fast")]
public sealed class CommandSuggestionsTests
{
	private static readonly string[] s_candidates = ["Horizon=", "Lightning=", "Key=", "KeyCombo=", "Fog=", "Cut=", "Pulse="];

	[TestMethod]
	[DataRow("Horizn=", "Horizon=")]
	[DataRow("HORIZONE=", "Horizon=")]
	[DataRow("Lightnng=", "Lightning=")]
	[DataRow("Kay=", "Key=")]
	public void Suggest_OneNearestCandidateWithinTwoEdits_IsTheSuggestion(string typo, string expected) =>
		Assert.AreEqual(expected, CommandSuggestions.Suggest(typo, ClassicRules.Tr4, s_candidates));

	[TestMethod]
	public void Suggest_TwoCandidatesAtTheSameDistance_IsNull() =>
		Assert.IsNull(CommandSuggestions.Suggest("Fox=", ClassicRules.Tr4, ["Fog=", "Foo="]));

	[TestMethod]
	public void Suggest_NothingWithinTwoEdits_IsNull() =>
		Assert.IsNull(CommandSuggestions.Suggest("Customize=", ClassicRules.Tr4, s_candidates));

	[TestMethod]
	public void Suggest_AWrongNameOfTheDelta_IsItsCommand_EvenWhenAnotherCandidateIsNearer() =>
		Assert.AreEqual("TakeItem=", CommandSuggestions.Suggest("LoseItem=", ClassicRules.Tr5, ["LoseIt=", "TakeItem="]));

	// TakeItem= is a command of [Level] and [Title], so the section that does not take it cannot be sent there.
	[TestMethod]
	public void Suggest_AWrongNameOfTheDelta_IsNotSuggested_WhenTheSectionDoesNotTakeItsCommand() =>
		Assert.IsNull(CommandSuggestions.Suggest("LoseItem=", ClassicRules.Tr5, ["Security=", "LoadSave="]));

	[TestMethod]
	[DataRow("", "", 0)]
	[DataRow("Fog=", "fog=", 0)]
	[DataRow("Fog=", "Fogs=", 1)]
	[DataRow("Cut=", "Pulse=", 4)]
	[DataRow("abc", "", 3)]
	public void Distance_CountsTheEditsWithoutRegardToCase(string first, string second, int expected) =>
		Assert.AreEqual(expected, CommandSuggestions.Distance(first, second));
}
