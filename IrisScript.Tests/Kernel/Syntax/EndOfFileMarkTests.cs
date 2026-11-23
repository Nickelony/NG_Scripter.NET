using IrisScript.Kernel.Syntax;

namespace IrisScript.Tests.Kernel.Syntax;

[TestClass]
[TestCategory("Fast")]
public sealed class EndOfFileMarkTests
{
	[TestMethod]
	public void TryCut_WithoutAMark_GivesTheTextAsItIs()
	{
		Assert.IsTrue(EndOfFileMark.TryCut("a\r\nb", out string content, out int markLineNumber));
		Assert.AreEqual("a\r\nb", content);
		Assert.AreEqual(0, markLineNumber);
	}

	[TestMethod]
	[DataRow("a\u001A", "a", 1, true)]
	[DataRow("a\r\n\u001A", "a\r\n", 2, true)]
	[DataRow("a\u001A \r\n\t", "a", 1, true)]
	[DataRow("\u001A", "", 1, true)]
	[DataRow("a\nb\u001Ac", "a\nb", 2, false)]
	[DataRow("a\u001A\u001A", "a", 1, false)]
	public void TryCut_CutsAtTheFirstMark_AndRejectsTextAfterIt(string text, string expected, int line, bool accepted)
	{
		Assert.AreEqual(accepted, EndOfFileMark.TryCut(text, out string content, out int markLineNumber));
		Assert.AreEqual(expected, content);
		Assert.AreEqual(line, markLineNumber);
	}

	// The line of the mark, counted the long way the compiler once counted it: every terminator becomes LF and each piece is a line.
	[TestMethod]
	public void TryCut_NamesTheLineOfTheMarkAsTheReplaceAndSplitRuleDoes_ForEveryShortText()
	{
		char[] alphabet = ['a', '\r', '\n', '\u001A'];

		for (int length = 1; length <= 6; length++)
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

				EndOfFileMark.TryCut(text, out string content, out int markLineNumber);

				int expected = text.Contains('\u001A') ? content.Replace("\r\n", "\n").Split('\n', '\r').Length : 0;

				Assert.AreEqual(expected, markLineNumber, text.Replace("\r", "\\r").Replace("\n", "\\n").Replace("\u001A", "^Z"));
			}
		}
	}
}
