using IrisScript.Kernel.Diagnostics;

namespace IrisScript.Kernel.Runtime;

/// <summary>Reports the script feature that the dialect of a run leaves out, in one wording.</summary>
/// <remarks>
/// A reader of the script asks the gate before it takes a feature of a layer above the classic commands, so no reader
/// branches on the dialect or words the error itself.
/// </remarks>
internal sealed class DialectGate
{
	private readonly DialectProfile _profile;
	private readonly DiagnosticSink _diagnostics;

	internal DialectGate(DialectProfile profile, DiagnosticSink diagnostics)
	{
		_profile = profile;
		_diagnostics = diagnostics;
	}

	/// <summary>Gets the rules the dialect reads the classic commands by.</summary>
	internal ClassicRules Classic => _profile.Classic;

	/// <summary>Gets the name a diagnostic gives the dialect.</summary>
	internal string DialectName => _profile.Name;

	/// <summary>Tells whether the dialect takes a feature, without reporting anything.</summary>
	internal bool Allows(DialectFeature feature) => _profile.Supports(feature);

	/// <summary>Takes a feature of a script line, or reports an error at the line when the dialect leaves it out.</summary>
	/// <param name="feature">The feature the line uses.</param>
	/// <param name="subject">The words that name the use, such as <c>The directive #INCLUDE</c>.</param>
	/// <param name="location">The line, with the term the error marks.</param>
	/// <param name="code">The code of the error, which the diagnostics of a language file replace.</param>
	/// <returns><see langword="true"/> when the dialect takes the feature; otherwise, <see langword="false"/>.</returns>
	internal bool Require(DialectFeature feature, string subject, SourceLocation location, string code = DiagnosticIds.ScriptFeatureNotInDialect)
	{
		if (_profile.Supports(feature))
			return true;

		_diagnostics.Error(code, $"{subject} is not available in {_profile.Name}, which takes {_profile.Takes}; remove it", location);
		return false;
	}
}
