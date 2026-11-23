using System.Globalization;
using IrisScript.Constants;
using IrisScript.Kernel.Diagnostics;
using IrisScript.Kernel.Infrastructure;
using IrisScript.Kernel.Runtime;
using IrisScript.Kernel.Syntax;
using IrisScript.Kernel.Text;
using IrisScript.Model;

namespace IrisScript.Script;

/// <summary>
/// Collects the classic options, the <c>ImportFile=</c> files and the NG lines of every <c>[Options]</c> section
/// of a script.
/// </summary>
/// <remarks>
/// Every <c>[Options]</c> section adds to one set, as VB6 does (<c>Module1.bas:5448-5456</c>).
/// </remarks>
internal sealed class OptionsSectionBuilder
{
	private readonly DiagnosticSink _diagnostics;
	private readonly DialectGate _gate;
	private readonly ExpressionEvaluator _evaluator;
	private readonly IReadOnlySet<string> _ngCommandNames;
	private readonly Func<string, ScriptSectionType, bool>? _takesNgCommand;
	private readonly ImportFileLoader _importFileLoader;
	private readonly SettingRecorder _settings;
	private readonly List<NgImportFile> _importFiles = [];
	private readonly List<NgLine> _ngLines = [];

	private ScriptMainFlags _flags;

	private int _inputTimeOut;
	private int _security;

	/// <remarks>
	/// The NG command names carry their <c>=</c>, and an <c>ImportFile=</c> path resolves in the engine folder. A dialect without
	/// the NG layer gives <paramref name="takesNgCommand"/>, which tells the error for an unknown command whether a dialect that has
	/// the layer takes it.
	/// </remarks>
	internal OptionsSectionBuilder(
		CompilationRun run,
		ExpressionEvaluator evaluator,
		IReadOnlySet<string> ngCommandNames,
		string engineDirectoryPath,
		Func<string, ScriptSectionType, bool>? takesNgCommand = null
	)
	{
		_diagnostics = run.Diagnostics;
		_gate = run.Gate;
		_evaluator = evaluator;
		_ngCommandNames = ngCommandNames;
		_takesNgCommand = takesNgCommand;
		_settings = new SettingRecorder(run.Diagnostics);
		_inputTimeOut = run.Dialect.Classic.DefaultInputTimeOut;
		_importFileLoader = new ImportFileLoader(run, expressionEvaluator: evaluator, engineDirectoryPath, importFiles: _importFiles);
	}

	/// <summary>Gets the classic options the lines set.</summary>
	internal ScriptOptions Options =>
		new()
		{
			Flags = _flags,
			InputTimeOut = _inputTimeOut,
			Security = _security,
		};

	/// <summary>Gets the files the <c>ImportFile=</c> lines read.</summary>
	internal IReadOnlyList<NgImportFile> ImportFiles => _importFiles;

	/// <summary>Gets the NG lines in source order.</summary>
	internal IReadOnlyList<NgLine> NgLines => _ngLines;

	/// <summary>
	/// Adds a command line of an <c>[Options]</c> section, returning <see langword="false"/> after an error
	/// for an invalid line.
	/// </summary>
	/// <remarks>
	/// Classic options win over a same-named NG command, as in VB6's <c>Select Case</c>, and any other command
	/// fails (<c>Module1.bas:5401-5463</c>).
	/// </remarks>
	internal bool TryAdd(ScriptCommandLine line)
	{
		string command = line.Command;

		if (command.IgnoreCaseEquals("ImportFile="))
			return _gate.Require(DialectFeature.ImportFiles, "The command ImportFile=", line.CommandLocation) && _importFileLoader.TryLoad(line);

		// A dialect without plugins words Plugin= as it words ImportFile=, in [Options] alone, where the command stands.
		if (command.IgnoreCaseEquals("Plugin=") && !_gate.Require(DialectFeature.Plugins, "The command Plugin=", line.CommandLocation))
			return false;

		if (ClassicCommandCatalog.TryGet(command, ScriptSectionType.Options, _gate.Classic, out ClassicCommandInfo? option))
			return TryAddOption(line, option);

		if (_ngCommandNames.Contains(command))
		{
			_ngLines.Add(new NgLine(line));
			return true;
		}

		UnknownCommands.Report(
			_gate,
			_diagnostics,
			ScriptSectionType.Options,
			command,
			line.CommandLocation,
			candidates: [.. ClassicCommandCatalog.NamesOf(ScriptSectionType.Options, _gate.Classic), .. _ngCommandNames],
			_takesNgCommand
		);
		return false;
	}

	/// <summary>Adds the line of a classic option that the catalog lists: a switch of the main flags, or one of the two numbers.</summary>
	private bool TryAddOption(ScriptCommandLine line, ClassicCommandInfo option)
	{
		if (option.MainFlag != ScriptMainFlags.None)
			return TrySetFlag(line, option.MainFlag);

		if (option.Name.Equals(ClassicCommandCatalog.InputTimeOutCommand, StringComparison.OrdinalIgnoreCase))
			return TrySetInputTimeOut(line);

		if (option.Name.Equals(ClassicCommandCatalog.SecurityCommand, StringComparison.OrdinalIgnoreCase))
			return TrySetSecurity(line);

		// A new option of the catalog needs its handler here, and storing it as another option would hide the missing one.
		throw new InvalidOperationException($"The catalog lists the option {option.Name} of [Options], and the builder reads no such option.");
	}

	private bool TrySetFlag(ScriptCommandLine line, ScriptMainFlags flag)
	{
		if (!TryReadEnabledState(line, out bool enabled) || !_settings.TryRecord(key: flag.ToString(), value: enabled.ToString(), line))
			return false;

		if (enabled)
			_flags |= flag;

		return true;
	}

	private bool TryReadEnabledState(ScriptCommandLine line, out bool enabled)
	{
		enabled = false;

		if (
			!ScriptArgumentResolver.CheckArgumentCount(
				diagnostics: _diagnostics,
				args: line.Arguments,
				expected: 1,
				command: line.Command,
				location: line.CommandLocation
			)
		)
		{
			return false;
		}

		if (EnabledState.TryParse(line.Arguments[0], out enabled))
			return true;

		_diagnostics.Error(DiagnosticIds.SwitchValueInvalid, EnabledState.InvalidValueError(1, line.Command, line.Arguments[0]), line.CommandLocation);
		return false;
	}

	private bool TrySetInputTimeOut(ScriptCommandLine line)
	{
		if (
			!TryEvaluateSingleArgument(line, out int timeout)
			|| !_settings.TryRecord(key: ClassicCommandCatalog.InputTimeOutCommand, value: timeout.ToString(CultureInfo.InvariantCulture), line)
		)
		{
			return false;
		}

		_inputTimeOut = timeout;
		return true;
	}

	private bool TrySetSecurity(ScriptCommandLine line)
	{
		if (!TryEvaluateSingleArgument(line, out int security))
			return false;

		// Script.dat stores Security= in a VB6 Byte, which overflows outside 0-255 (Module1.bas:5430, 6671).
		if (security is < 0 or > 255)
		{
			_diagnostics.Error(
				DiagnosticIds.ValueOutOfByteRange,
				FormattableString.Invariant($"The value of '{line.Command}' must be between 0 and 255: {security}"),
				line.CommandLocation
			);

			return false;
		}

		if (!_settings.TryRecord(key: ClassicCommandCatalog.SecurityCommand, value: security.ToString(CultureInfo.InvariantCulture), line))
			return false;

		_security = security;
		return true;
	}

	/// <summary>Reads the one numeric argument of <c>InputTimeOut=</c> or <c>Security=</c>.</summary>
	/// <remarks>
	/// VB6 aborts when the first argument does not parse (<c>Module1.bas:5426-5430</c>); extra arguments,
	/// which VB6 ignores, fail too (PD-57).
	/// </remarks>
	private bool TryEvaluateSingleArgument(ScriptCommandLine line, out int value)
	{
		value = 0;

		if (
			!ScriptArgumentResolver.CheckArgumentCount(
				diagnostics: _diagnostics,
				args: line.Arguments,
				expected: 1,
				command: line.Command,
				location: line.CommandLocation
			)
		)
		{
			return false;
		}

		NumericEvaluation evaluation = _evaluator.Evaluate(line.Arguments[0], line.Location.File);
		value = evaluation.Value;

		if (evaluation.Success)
			return true;

		_diagnostics.Error(DiagnosticIds.ScriptValueInvalid, $"The value of '{line.Command}' is invalid: {evaluation.Error}", line.CommandLocation);
		return false;
	}
}
