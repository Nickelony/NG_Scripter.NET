using IrisScript.Kernel.Syntax;

namespace IrisScript.Tests.Kernel.Syntax;

[TestClass]
[TestCategory("Fast")]
public sealed class SourceLinesTests
{
	[TestMethod]
	public void Split_EndsALineAtCrLfLfAndCr_AndAFinalTerminatorStartsNoLine()
	{
		string[] expectedLines = ["a", "b"];
		string[] expectedCrLines = ["a", "b", "c"];

		Assert.AreSequenceEqual(expectedLines, SourceLines.Split("a\nb\n"));
		Assert.AreSequenceEqual(expectedCrLines, SourceLines.Split("a\r\nb\rc"));

		Assert.IsEmpty(SourceLines.Split(string.Empty));
	}

	// The rule that File.ReadAllLines applies, written the long way: every terminator becomes LF, and the empty piece after a
	// final LF is no line. The ranges must give the same lines for every text of a few characters.
	[TestMethod]
	public void Ranges_GiveTheLinesOfTheReplaceAndSplitRule_ForEveryShortText()
	{
		char[] alphabet = ['a', '\r', '\n', ' '];
		int checkedTexts = 0;

		for (int length = 0; length <= 6; length++)
		{
			int combinations = (int)Math.Pow(alphabet.Length, length);

			for (int combination = 0; combination < combinations; combination++)
			{
				char[] characters = new char[length];
				int rest = combination;

				for (int index = 0; index < length; index++)
				{
					characters[index] = alphabet[rest % alphabet.Length];
					rest /= alphabet.Length;
				}

				string text = new(characters);

				Assert.AreSequenceEqual(ReplaceAndSplit(text), SourceLines.Split(text), $"text {text.Replace("\r", "\\r").Replace("\n", "\\n")}");
				checkedTexts++;
			}
		}

		Assert.AreEqual(5461, checkedTexts);
	}

	[TestMethod]
	public void Ranges_NameTheLinesWithoutCopyingTheText()
	{
		const string text = "ab\r\n\r\ncd\ref";
		var lines = new List<string>();

		foreach (Range range in SourceLines.Ranges(text))
			lines.Add(text[range]);

		Assert.AreSequenceEqual(new[] { "ab", string.Empty, "cd", "ef" }, lines);
	}

	private static string[] ReplaceAndSplit(string text)
	{
		if (text.Length == 0)
			return [];

		string[] parts = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
		return parts[^1].Length == 0 ? parts[..^1] : parts;
	}
}
