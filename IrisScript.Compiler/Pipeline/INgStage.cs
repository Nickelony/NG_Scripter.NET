using IrisScript.Constants;
using IrisScript.Model;
using IrisScript.Ng;

namespace IrisScript.Pipeline;

/// <summary>
/// The parts of the pipeline that depend on NG: the constants an expression may name, the NG commands of a script
/// and the NG header of <c>Script.dat</c>.
/// </summary>
/// <remarks>
/// The analysis composes its steps from one stage, so a dialect without NG supplies a stage that does nothing, and no
/// step branches on the dialect.
/// </remarks>
internal interface INgStage
{
	/// <summary>Gets the evaluator of every numeric argument and setting of the script.</summary>
	ExpressionEvaluator Evaluator { get; }

	/// <summary>Gets the names, with their <c>=</c>, of the commands the parser collects as NG lines.</summary>
	IReadOnlySet<string> CommandNames { get; }

	/// <summary>Declares the <c>Plugin=</c> lines of the script before any number is read.</summary>
	void DeclarePlugins(IEnumerable<NgLine> pluginLines);

	/// <summary>Compiles the NG lines of a parsed script against the first language.</summary>
	/// <returns>The NG commands of every section, which is empty for a script without NG.</returns>
	NgScriptModel Compile(ParsedScript parsed, LanguageData firstLanguage, CancellationToken token);

	/// <summary>Encodes the NG header that follows the classic payload of <c>Script.dat</c>.</summary>
	/// <returns>The header and its images, or <see langword="null"/> after an error.</returns>
	NgHeaderEncodingResult? EncodeHeader(ScriptModel scriptModel);
}
