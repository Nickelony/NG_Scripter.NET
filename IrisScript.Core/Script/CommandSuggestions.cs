using IrisScript.Kernel.Runtime;

namespace IrisScript.Script;

/// <summary>Finds the command that an unknown command most likely means, for the compiler and the editor alike.</summary>
internal static class CommandSuggestions
{
	/// <summary>The most edits between a wrong name and the command it may mean.</summary>
	private const int MaxEdits = 2;

	/// <summary>
	/// Suggests a command for an unknown one: the command that the delta of the rules names, when the section takes it, else the
	/// one nearest by edit distance among the candidates.
	/// </summary>
	/// <param name="command">The unknown command as the author wrote it.</param>
	/// <param name="rules">The rules of the dialect, whose delta lists the wrong names that authors are known to write.</param>
	/// <param name="candidates">The commands that the section of the line takes, which are the only commands the suggestion may name.</param>
	/// <returns>
	/// The suggestion, or <see langword="null"/> when no candidate lies within two edits or two candidates tie for the
	/// nearest.
	/// </returns>
	/// <remarks>
	/// A command that the delta names may belong to another section, such as <c>TakeItem=</c> of <c>[Level]</c>, and advice to write it
	/// in a section that does not take it only trades one error for another.
	/// </remarks>
	internal static string? Suggest(string command, ClassicRules rules, IEnumerable<string> candidates)
	{
		string[] distinct = [.. candidates.Distinct(StringComparer.OrdinalIgnoreCase)];

		if (ClassicCommandCatalog.For(rules).TryGetSuggestion(command, out string? known) && distinct.Contains(known, StringComparer.OrdinalIgnoreCase))
			return known;

		string? nearest = null;
		int nearestDistance = MaxEdits + 1;
		bool tied = false;

		foreach (string candidate in distinct)
		{
			int distance = Distance(command, candidate);

			if (distance > MaxEdits || distance > nearestDistance)
				continue;

			tied = distance == nearestDistance;
			nearest = candidate;
			nearestDistance = distance;
		}

		return tied ? null : nearest;
	}

	/// <summary>Counts the edits (insert, delete, substitute) that turn one name into another, without regard to case.</summary>
	/// <remarks>
	/// TODO: Nickelony.Toolkit.FuzzyMatching has no whole-string distance, because <c>ApproximateMatcher.Find</c> aligns the
	/// query with the best substring of the text. Replace this with such an API when the Toolkit offers one.
	/// </remarks>
	internal static int Distance(string first, string second)
	{
		int[] previous = new int[second.Length + 1];
		int[] current = new int[second.Length + 1];

		for (int j = 0; j <= second.Length; j++)
			previous[j] = j;

		for (int i = 1; i <= first.Length; i++)
		{
			current[0] = i;

			for (int j = 1; j <= second.Length; j++)
			{
				int substitution = previous[j - 1] + (char.ToUpperInvariant(first[i - 1]) == char.ToUpperInvariant(second[j - 1]) ? 0 : 1);
				current[j] = Math.Min(substitution, Math.Min(previous[j], current[j - 1]) + 1);
			}

			(previous, current) = (current, previous);
		}

		return previous[second.Length];
	}
}
