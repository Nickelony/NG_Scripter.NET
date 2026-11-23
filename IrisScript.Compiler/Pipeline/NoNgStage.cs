using System.Collections.Frozen;
using IrisScript.Constants;
using IrisScript.Model;
using IrisScript.Ng;

namespace IrisScript.Pipeline;

/// <summary>
/// The stage of a dialect without NG: it reads no constants file, <c>Objects.h</c> or plugin, collects no NG command and
/// appends no NG header.
/// </summary>
/// <remarks>
/// Its evaluator resolves no name, so a classic argument takes a decimal or a <c>$</c> hexadecimal number alone.
/// </remarks>
internal sealed class NoNgStage : INgStage
{
	private NoNgStage() { }

	/// <summary>Gets the stage, which holds no state.</summary>
	internal static NoNgStage Instance { get; } = new();

	public ExpressionEvaluator Evaluator { get; } = new((_, _) => default);

	public IReadOnlySet<string> CommandNames => FrozenSet<string>.Empty;

	public void DeclarePlugins(IEnumerable<NgLine> pluginLines) { }

	public NgScriptModel Compile(ParsedScript parsed, LanguageData firstLanguage, CancellationToken token) => new();

	public NgHeaderEncodingResult? EncodeHeader(ScriptModel scriptModel) => new();
}
