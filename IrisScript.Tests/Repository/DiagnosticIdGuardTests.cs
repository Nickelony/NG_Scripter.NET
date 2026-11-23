using System.Text.RegularExpressions;
using IrisScript.Tests.Support;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace IrisScript.Tests.Repository;

/// <summary>
/// Holds the diagnostic codes of the compiler to their rules: each constant is unique, well formed and in the group of its
/// first digit, no code ever changes, every constant is used, and every sink call names its code by a constant.
/// </summary>
/// <remarks>
/// The scans read the sources of the compiler and the language service, so a message needs a named code and a bare
/// <c>IRIS</c> text never stands in for one.
/// </remarks>
[TestClass]
[TestCategory("Repository")]
public sealed partial class DiagnosticIdGuardTests
{
	private const string IdsFile = "Kernel/Diagnostics/DiagnosticIds.cs";

	private static readonly string[] s_sourceFolders = ["IrisScript.Compiler", "IrisScript.Core", "IrisScript.LanguageService"];

	// The codes by constant name. The set frozen at e7443fc is the 196 codes up to IRIS9010, and IRIS8001 to IRIS8003, the warnings of
	// the constants file reader of the language service, joined it when the compiler began to emit its codes. A renumbered or renamed
	// code fails here, and a new one needs its line.
	private static readonly Dictionary<string, string> s_pinned = new(StringComparer.Ordinal)
	{
		["ScriptFolderGuessed"] = "IRIS1001",
		["DefaultConstantsFileMissing"] = "IRIS1002",
		["OptionPathNotSet"] = "IRIS1003",
		["OptionPathWrongKind"] = "IRIS1004",
		["OptionPathNotFound"] = "IRIS1005",
		["ConstantsFileUnreadable"] = "IRIS1006",
		["NgCommandDefinitionsMissing"] = "IRIS1007",
		["ScriptTxtMissing"] = "IRIS1008",
		["PluginConstantShadowsBuiltIn"] = "IRIS2001",
		["ConstantLineMalformed"] = "IRIS2002",
		["ConstantNameInvalid"] = "IRIS2003",
		["ConstantValueInvalid"] = "IRIS2004",
		["ConstantRepeated"] = "IRIS2005",
		["ObjectsHNotFound"] = "IRIS2006",
		["ObjectsHUnreadable"] = "IRIS2007",
		["ObjectsHEnumMissing"] = "IRIS2008",
		["ObjectsHItemAssignsValue"] = "IRIS2009",
		["ObjectsHItemRepeated"] = "IRIS2010",
		["ByteOrderMarkDecoded"] = "IRIS2011",
		["Utf8WithoutByteOrderMark"] = "IRIS2012",
		["CommandDefinitionRepeated"] = "IRIS2013",
		["CommandArgumentTypeEmpty"] = "IRIS2014",
		["CommandArgumentTypeUnknown"] = "IRIS2015",
		["CommandDefinitionMalformed"] = "IRIS2016",
		["CommandDefinitionNameMissing"] = "IRIS2017",
		["BoolDefinitionHasOtherArguments"] = "IRIS2018",
		["BoolDefinitionSetsNothing"] = "IRIS2019",
		["CommandCodeOutOfRange"] = "IRIS2020",
		["CommandLimitBelowMinimum"] = "IRIS2021",
		["CommandDefinitionManyArrays"] = "IRIS2022",
		["CommandArrayNotLast"] = "IRIS2023",
		["CommandDefinitionFieldInvalid"] = "IRIS2024",
		["ScriptFolderUnlistable"] = "IRIS2025",
		["StaleLanguageDatFiles"] = "IRIS2026",
		["PluginFolderUnreadable"] = "IRIS2027",
		["PluginSubfoldersUnlistable"] = "IRIS2028",
		["PluginScriptUnreadable"] = "IRIS2029",
		["PluginIdNotNumber"] = "IRIS2030",
		["PluginIdInvalid"] = "IRIS2031",
		["PluginIdConflict"] = "IRIS2032",
		["PluginDllMissing"] = "IRIS2033",
		["TextAfterEndOfFileMark"] = "IRIS2034",
		["EnemyDamageLineSkipped"] = "IRIS8001",
		["ScancodeLineSkipped"] = "IRIS8002",
		["PlaceholderLineSkipped"] = "IRIS8003",
		["DefineValueInvalid"] = "IRIS3001",
		["DefineReusesName"] = "IRIS3002",
		["DefineValueDiffers"] = "IRIS3003",
		["DefineRepeated"] = "IRIS3004",
		["LanguageFilesMissing"] = "IRIS3005",
		["ImportModeOutOfRange"] = "IRIS3006",
		["ImportFileUnreadable"] = "IRIS3007",
		["ImportPathAbsolute"] = "IRIS3008",
		["ImportPathTooLong"] = "IRIS3009",
		["ImportFileNotFound"] = "IRIS3010",
		["ImportFieldInvalid"] = "IRIS3011",
		["ImportLineInvalid"] = "IRIS3012",
		["LanguageIndexInvalid"] = "IRIS3013",
		["LanguageIndexUnexpected"] = "IRIS3014",
		["LanguageFileExtensionMissing"] = "IRIS3015",
		["LanguageFilePathNotAlone"] = "IRIS3016",
		["LanguageFilesTooMany"] = "IRIS3017",
		["ScriptValueInvalid"] = "IRIS3018",
		["ScriptFileNotFound"] = "IRIS3019",
		["StartSectionMissing"] = "IRIS3020",
		["PluginDefineOutsideSection"] = "IRIS3021",
		["LineAboveFirstSection"] = "IRIS3022",
		["CommandMissing"] = "IRIS3023",
		["DirectiveNotRecognized"] = "IRIS3024",
		["ExtensionCountUnexpected"] = "IRIS3025",
		["CommentSwallowsContinuation"] = "IRIS3026",
		["ContinuationTextDropped"] = "IRIS3027",
		["ContinuationAtEndOfFile"] = "IRIS3028",
		["ContinuationSplitsValue"] = "IRIS3029",
		["FileUnreadable"] = "IRIS3030",
		["IncludeNestingTooDeep"] = "IRIS3031",
		["IncludeCountTooHigh"] = "IRIS3032",
		["IncludeNameHoldsComment"] = "IRIS3033",
		["IncludeQuoteUnclosed"] = "IRIS3034",
		["IncludeLineContinues"] = "IRIS3035",
		["IncludeNameMissing"] = "IRIS3036",
		["IncludeNameHoldsSpace"] = "IRIS3037",
		["IncludeFileNotFound"] = "IRIS3038",
		["IncludeCaseConflict"] = "IRIS3039",
		["UnknownCommand"] = "IRIS3040",
		["ImportIdDeclared"] = "IRIS3041",
		["ImportIdAliased"] = "IRIS3042",
		["ScriptFeatureNotInDialect"] = "IRIS3045",
		["LanguageFileUnreadable"] = "IRIS4001",
		["SectionHeaderRepeated"] = "IRIS4002",
		["LineAboveFirstHeader"] = "IRIS4003",
		["HeaderFollowedByComment"] = "IRIS4004",
		["HeaderPadded"] = "IRIS4005",
		["CommentIndented"] = "IRIS4006",
		["HeaderInsideExtraNg"] = "IRIS4007",
		["ExtraNgLineMalformed"] = "IRIS4008",
		["ExtraNgIndexInvalid"] = "IRIS4009",
		["ExtraNgIndexOutOfRange"] = "IRIS4010",
		["ExtraNgIndexShared"] = "IRIS4011",
		["ExtraNgStringRepeated"] = "IRIS4012",
		["TagRemovedFromText"] = "IRIS4013",
		["EmptyStringLine"] = "IRIS4014",
		["NonHeaderLineIsString"] = "IRIS4015",
		["LanguageFileMissing"] = "IRIS4016",
		["MainLanguageNotSelected"] = "IRIS4017",
		["MainLanguageIndexOutOfRange"] = "IRIS4018",
		["MainLanguageNotListed"] = "IRIS4019",
		["StringCountsDiffer"] = "IRIS4020",
		["MainLanguageExtraNgMissing"] = "IRIS4021",
		["LanguageFeatureNotInDialect"] = "IRIS4022",
		["LanguageStringCountWrong"] = "IRIS4024",
		["FileNumberOverflow"] = "IRIS5001",
		["ExtraNgIndexInClassicCommand"] = "IRIS5002",
		["ExtraNgStringNotFound"] = "IRIS5003",
		["BinaryStringInvalid"] = "IRIS5004",
		["StringMatchesLooselyOne"] = "IRIS5005",
		["StringMatchesLooselyMany"] = "IRIS5006",
		["ArrayTooLong"] = "IRIS5007",
		["ArrayPartialGroup"] = "IRIS5008",
		["IgnoreReplacedByDiscard"] = "IRIS5009",
		["ArgumentTypeUnsupported"] = "IRIS5010",
		["SlotOutOfRange"] = "IRIS5011",
		["SlotBeyondObjectsH"] = "IRIS5012",
		["StringNotInFirstLanguage"] = "IRIS5013",
		["PluginNameNotExtraNgString"] = "IRIS5014",
		["CommandDuplicated"] = "IRIS5015",
		["CommandTooManyWords"] = "IRIS5016",
		["TriggerGroupNotCommand"] = "IRIS5017",
		["CommandOnlyInOptions"] = "IRIS5018",
		["CommandOnlyInTitle"] = "IRIS5019",
		["CommandOnlyInLevelOrTitle"] = "IRIS5020",
		["CommandsTooMany"] = "IRIS5021",
		["ImportIdUndeclared"] = "IRIS5022",
		["TriggerGroupWordFormMissing"] = "IRIS5023",
		["TriggerGroupLongFormOnly"] = "IRIS5024",
		["PluginClearSyntaxWrong"] = "IRIS5025",
		["PluginDefineSyntaxWrong"] = "IRIS5026",
		["PluginNameRepeated"] = "IRIS5027",
		["PluginIdRepeated"] = "IRIS5028",
		["SlotArgumentNotSlot"] = "IRIS5029",
		["SlotHexadecimalForm"] = "IRIS5030",
		["TriggerGroupPluginIdTooHigh"] = "IRIS5031",
		["TriggerPluginUndeclared"] = "IRIS5032",
		["ClassicStringsTooLarge"] = "IRIS6001",
		["ReferencedFileNotFound"] = "IRIS6002",
		["ReferencedFileHoldsSemicolon"] = "IRIS6003",
		["ExtraNgStringTooLong"] = "IRIS6004",
		["NgOptionsSectionTooLarge"] = "IRIS6005",
		["NgLevelSectionTooLarge"] = "IRIS6006",
		["NgHeaderBoundariesCorrupt"] = "IRIS6007",
		["NgHeaderMiniTagOverrun"] = "IRIS6008",
		["NgHeaderMiniTagCountMismatch"] = "IRIS6009",
		["ImageUnreadable"] = "IRIS6010",
		["ImageEncryptionFailed"] = "IRIS6011",
		["ImageToEncryptNotFound"] = "IRIS6012",
		["ImageTooSmall"] = "IRIS6013",
		["ImageCrypticMissing"] = "IRIS6014",
		["OutputNameCollision"] = "IRIS6015",
		["MainLanguageNotCompiled"] = "IRIS6016",
		["ReferencedFileUnreadable"] = "IRIS6017",
		["ScriptDatTooSmallToEncrypt"] = "IRIS6018",
		["FmvIndexOutOfRange"] = "IRIS6019",
		["FmvTriggerInvalid"] = "IRIS6020",
		["LegendTextNotFound"] = "IRIS6021",
		["LensFlareCoordinateOutOfRange"] = "IRIS6022",
		["StringNotInLanguageFile"] = "IRIS6023",
		["LoadCameraRepeated"] = "IRIS6024",
		["LevelNameNotInLanguageFile"] = "IRIS6025",
		["LoadCameraRequired"] = "IRIS6026",
		["LoadCameraRequiredInSection"] = "IRIS6027",
		["LevelCommandMissing"] = "IRIS6028",
		["LevelPathEmpty"] = "IRIS6029",
		["NameCommandMissing"] = "IRIS6030",
		["LevelNameEmpty"] = "IRIS6031",
		["StringIndexBeyondByte"] = "IRIS6032",
		["SectionsTooMany"] = "IRIS6033",
		["LevelNamesTableTooLarge"] = "IRIS6034",
		["SectionDataTooLarge"] = "IRIS6035",
		["SlotCompanionMissing"] = "IRIS6036",
		["ExtensionListTooLong"] = "IRIS6037",
		["StringNotRepresentable"] = "IRIS6038",
		["CommandLinesTooMany"] = "IRIS6042",
		["AnalysisDataMissing"] = "IRIS7001",
		["StaleFolderUnlistable"] = "IRIS7002",
		["DeleteFailed"] = "IRIS7003",
		["StagingFailed"] = "IRIS7004",
		["OldOutputSetAsideFailed"] = "IRIS7005",
		["WriteFailed"] = "IRIS7006",
		["RestoreFailed"] = "IRIS7007",
		["CleanupDeleteFailed"] = "IRIS7008",
		["TemporaryFileDeleteFailed"] = "IRIS7009",
		["ExistingScriptDatListsNoLanguage"] = "IRIS7010",
		["ExistingScriptDatUnreadable"] = "IRIS7011",
		["ArgumentInvalid"] = "IRIS9001",
		["ValueOutOfByteRange"] = "IRIS9002",
		["ArgumentCountWrong"] = "IRIS9003",
		["SettingValueDiffers"] = "IRIS9004",
		["SettingRepeated"] = "IRIS9005",
		["SecondLevelPath"] = "IRIS9006",
		["ArgumentOutOfRange"] = "IRIS9007",
		["StringEndCharacter"] = "IRIS9008",
		["HexEscapeInvalid"] = "IRIS9009",
		["SwitchValueInvalid"] = "IRIS9010",
	};

	[TestMethod]
	public void Codes_AreUniqueAndWellFormed()
	{
		string[] codes = [.. DiagnosticIdList.All.Select(id => id.Code)];
		string[] names = [.. DiagnosticIdList.All.Select(id => id.Name)];

		Assert.IsGreaterThan(150, codes.Length, "The reflection found too few codes to prove anything.");
		Assert.AreSequenceEqual(codes.Distinct(StringComparer.Ordinal), codes);
		Assert.AreSequenceEqual(names.Distinct(StringComparer.Ordinal), names);

		string[] malformed = [.. codes.Where(code => !CodePattern().IsMatch(code))];

		Assert.IsEmpty(malformed, "These codes are not IRIS and four digits that start 1 to 9: " + string.Join(", ", malformed));
	}

	// The first digit names the step that reports the message, and the constants stand in groups that a comment names, in order.
	[TestMethod]
	public void Codes_StandInTheGroupOfTheirFirstDigit_InAscendingOrder()
	{
		string source = File.ReadAllText(RepositoryPaths.Below("IrisScript.Core", "Kernel", "Diagnostics", "DiagnosticIds.cs"));

		(string Name, string Code, char? Group)[] fields = ReadFields(source);
		string[] findings =
		[
			.. fields
				.Where(field => field.Group is null || field.Code[4] != field.Group)
				.Select(field => $"{field.Name} = {field.Code} stands in the group of {(field.Group is { } group ? $"IRIS{group}xxx" : "no comment")}"),
			.. fields.Zip(fields.Skip(1)).Where(pair => string.CompareOrdinal(pair.First.Code, pair.Second.Code) >= 0).Select(pair => $"{pair.Second.Name} does not follow {pair.First.Name} in code order"),
		];

		Assert.IsGreaterThan(150, fields.Length, "The scan found too few constants to prove anything.");
		Assert.IsEmpty(findings, string.Join("\n", findings));
	}

	[TestMethod]
	public void Codes_AreTheFrozenSet()
	{
		var actual = DiagnosticIdList.All.ToDictionary(id => id.Name, id => id.Code, StringComparer.Ordinal);

		string[] findings =
		[
			.. s_pinned.Where(pin => !actual.TryGetValue(pin.Key, out string? code) || code != pin.Value).Select(pin => $"{pin.Key} should be {pin.Value}, and is {actual.GetValueOrDefault(pin.Key) ?? "missing"}"),
			.. actual.Keys.Except(s_pinned.Keys).Select(name => $"{name} = {actual[name]} is not pinned; add it to s_pinned"),
		];

		Assert.IsEmpty(findings, string.Join("\n", findings));
	}

	[TestMethod]
	public void EveryCode_IsUsedBySomeSource()
	{
		HashSet<string> used = [];

		foreach ((string _, string source) in LoadSources())
			used.UnionWith(ReferencedNames(source));

		string[] unused = [.. DiagnosticIdList.All.Select(id => id.Name).Where(name => !used.Contains(name))];

		Assert.IsEmpty(unused, "No source reports these codes, so remove the constant or report it: " + string.Join(", ", unused));
	}

	// The IRIS8xxx group belongs to the language service, so no source of the compiler reports one.
	[TestMethod]
	public void ServiceCodes_AreNeverReferencedByTheCompiler()
	{
		HashSet<string> serviceNames = [.. DiagnosticIdList.All.Where(id => id.Code.StartsWith("IRIS8", StringComparison.Ordinal)).Select(id => id.Name)];

		string[] findings =
		[
			.. LoadSources()
				.Where(source => !source.File.StartsWith("IrisScript.LanguageService/", StringComparison.Ordinal))
				.SelectMany(source => ReferencedNames(source.Source).Where(serviceNames.Contains).Select(name => $"{source.File} reports {name}")),
		];

		Assert.IsNotEmpty(serviceNames, "The group of the service holds no code to guard.");
		Assert.IsEmpty(findings, string.Join("\n", findings));
	}

	[TestMethod]
	public void EverySinkCall_NamesItsCodeByAConstant()
	{
		var findings = new List<string>();
		int calls = 0;

		foreach ((string file, string source) in LoadSources())
		{
			Scan scan = Read(source);

			calls += scan.SinkCalls;
			findings.AddRange(scan.Findings.Select(finding => $"{file}, {finding}"));
		}

		Assert.IsGreaterThan(150, calls, "The scan found too few sink calls to prove anything.");
		Assert.IsEmpty(findings, string.Join("\n", findings));
	}

	// The sample holds a call of each kind: a constant, a variable named as a code, a literal and an interpolated string, a code
	// assignment with a literal, and a bare IRIS text.
	[TestMethod]
	public void Read_ReportsEachCodeThatIsNoConstant()
	{
		const string sample = """
			class Sample
			{
				void Run(string errorCode, Result finding)
				{
					_diagnostics.Error(DiagnosticIds.UnknownCommand, "Fine");
					run.Diagnostics.Warning(errorCode, "Fine");
					diagnostics.Hint(finding.Code, "Fine");
					_diagnostics.Error("IRIS3040", "Literal");
					_diagnostics.Error($"Unknown {errorCode}", location);
					_diagnostics.Warning(message, location);
					var made = new Diagnostic { Code = "IRIS3040" };
					errorCode = "IRIS3040";
					errorCode = DiagnosticIds.UnknownCommand;
					Log.Error("Not a sink");
				}
			}
			""";

		Scan scan = Read(sample);

		Assert.AreEqual(6, scan.SinkCalls);

		Assert.AreSequenceEqual(
			[
				"line 8: the first argument of Error is a literal",
				"line 9: the first argument of Error is an interpolated string",
				"line 10: the first argument of Warning is message, which is no code",
				"line 11: Code is assigned \"IRIS3040\", which is no constant",
				"line 12: errorCode is assigned \"IRIS3040\", which is no constant",
				"line 8: the bare code \"IRIS3040\"",
				"line 11: the bare code \"IRIS3040\"",
				"line 12: the bare code \"IRIS3040\"",
			],
			scan.Findings
		);
	}

	// The escapes of a code built from parts: a local declared with a built text, a code that a call gives, a sink that a field of
	// another name holds, and a record that takes a built code.
	[TestMethod]
	public void Read_ReportsACodeBuiltFromParts_WhereverItIsDeclared()
	{
		const string sample = """
			class Sample
			{
				private readonly DiagnosticSink _sink;

				void Run(DiagnosticSink collector, int number)
				{
					string interpolatedCode = $"IRIS{1008}";
					string joinedCode = "IRIS" + "1008";
					string lookedUpCode = Lookup(number);
					string fineCode = DiagnosticIds.UnknownCommand;
					string? emptyCode = null;
					string chosenCode = number > 1 ? DiagnosticIds.UnknownCommand : DiagnosticIds.ArgumentInvalid;
					_sink.Error(interpolatedCode, "A");
					collector.Warning(joinedCode, "B");
					collector.Hint(lookedUpCode, "C");
					_sink.Error(fineCode, "D");
					_sink.Error(emptyCode, "E");
					_sink.Error(chosenCode, "F");
					var made = new ScriptReadError(joinedCode, "G");
				}
			}
			""";

		Scan scan = Read(sample);

		Assert.AreEqual(6, scan.SinkCalls);

		Assert.AreSequenceEqual(
			[
				"line 7: interpolatedCode starts as $\"IRIS{1008}\", which is no constant",
				"line 8: joinedCode starts as \"IRIS\" + \"1008\", which is no constant",
				"line 9: lookedUpCode starts as Lookup(number), which is no constant",
				"line 7: the code $\"IRIS{1008}\" is built from parts",
				"line 8: the bare code \"IRIS\"",
			],
			scan.Findings
		);
	}

	// The escapes of a code that no single expression shows: a deconstruction, a loop, and a code that Report takes in a finding.
	[TestMethod]
	public void Read_ReportsADeconstructedOrLoopedCode_AndAComputedCodeOfAReportedFinding()
	{
		const string sample = """
			class Sample
			{
				void Run(DiagnosticSink diagnostics, string[] codes, int index)
				{
					(string pickedCode, string pickedText) = Pick(index);
					var (otherCode, otherText) = Pick(index);
					foreach (string loopCode in codes)
						diagnostics.Error(loopCode, "A");
					foreach ((string pairCode, string pairText) in Pairs())
						diagnostics.Error(pairCode, "B");
					diagnostics.Error(pickedCode, "C");
					diagnostics.Warning(otherCode, "D");
					diagnostics.Report(new CompilerDiagnostic { Code = index.ToString(), Message = "E" });
					diagnostics.Report(new CompilerDiagnostic { Code = DiagnosticIds.UnknownCommand, Message = "F" });
					diagnostics.Report(finding);
				}
			}
			""";

		Scan scan = Read(sample);

		Assert.AreEqual(7, scan.SinkCalls);

		Assert.AreSequenceEqual(
			[
				"line 13: the Code of the finding that Report takes is index.ToString(), which is no code",
				"line 5: pickedCode is deconstructed, so its value is no constant",
				"line 6: otherCode is deconstructed, so its value is no constant",
				"line 7: loopCode is a loop variable, so its value is no constant",
				"line 9: pairCode is a loop variable, so its value is no constant",
			],
			scan.Findings
		);
	}

	[TestMethod]
	public void ReferencedNames_ListsTheConstantsASourceNames()
	{
		const string sample = "class Sample { void Run() { _d.Error(DiagnosticIds.One, \"a\"); var x = DiagnosticIds.Two; Other.Three(); } }";

		Assert.AreSequenceEqual(["One", "Two"], ReferencedNames(sample).Order(StringComparer.Ordinal));
	}

	[TestMethod]
	public void ReferencedNames_ReadsTheQualifiedFormsToo()
	{
		const string sample = "class Sample { void Run() { var a = DiagnosticIds.One; var b = IrisScript.DiagnosticIds.Two; var c = global::IrisScript.DiagnosticIds.Three; var d = Other.Four; } }";

		Assert.AreSequenceEqual(["One", "Three", "Two"], ReferencedNames(sample).Order(StringComparer.Ordinal));
	}

	[TestMethod]
	public void ReadFields_PairsEachConstantWithItsGroupComment()
	{
		const string sample = """
			public static class Ids
			{
				// IRIS1xxx: One.

				/// <summary>Doc.</summary>
				public const string A = "IRIS1001";

				// IRIS2xxx: Two.

				public const string B = "IRIS2001";
				public const string C = "IRIS1002";
			}
			""";

		Assert.AreSequenceEqual([("A", "IRIS1001", '1'), ("B", "IRIS2001", '2'), ("C", "IRIS1002", '2')], ReadFields(sample).Select(field => (field.Name, field.Code, field.Group!.Value)));
	}

	private static (string Name, string Code, char? Group)[] ReadFields(string source)
	{
		SyntaxNode root = CSharpSyntaxTree.ParseText(source).GetRoot();

		var fields = new List<(string, string, char?)>();
		char? group = null;

		foreach (FieldDeclarationSyntax field in root.DescendantNodes().OfType<FieldDeclarationSyntax>())
		{
			foreach (SyntaxTrivia trivia in field.GetLeadingTrivia().Where(trivia => trivia.IsKind(SyntaxKind.SingleLineCommentTrivia)))
			{
				Match match = GroupComment().Match(trivia.ToString());

				if (match.Success)
					group = match.Groups[1].Value[0];
			}

			VariableDeclaratorSyntax variable = field.Declaration.Variables[0];

			if (variable.Initializer?.Value is LiteralExpressionSyntax literal)
				fields.Add((variable.Identifier.Text, literal.Token.ValueText, group));
		}

		return [.. fields];
	}

	private static IEnumerable<string> ReferencedNames(string source)
	{
		return CSharpSyntaxTree
			.ParseText(source)
			.GetRoot()
			.DescendantNodes()
			.OfType<MemberAccessExpressionSyntax>()
			.Where(access => IsDiagnosticIds(access.Expression))
			.Select(access => access.Name.Identifier.Text);
	}

	// The class by its plain name or qualified, as in IrisScript.DiagnosticIds or global::IrisScript.DiagnosticIds.
	private static bool IsDiagnosticIds(ExpressionSyntax expression) =>
		expression is IdentifierNameSyntax { Identifier.Text: "DiagnosticIds" } or MemberAccessExpressionSyntax { Name.Identifier.Text: "DiagnosticIds" };

	private static IEnumerable<(string File, string Source)> LoadSources()
	{
		foreach (string folder in s_sourceFolders)
		{
			string root = RepositoryPaths.Below(folder);

			foreach (string path in RepositoryPaths.SourceFilesBelow(root))
			{
				string file = Path.GetRelativePath(root, path).Replace('\\', '/');

				if (folder == "IrisScript.Core" && file == IdsFile)
					continue;

				yield return ($"{folder}/{file}", File.ReadAllText(path));
			}
		}
	}

	private static Scan Read(string source)
	{
		SyntaxNode root = CSharpSyntaxTree.ParseText(source).GetRoot();

		HashSet<string> sinkNames = SinkNames(root);
		List<InvocationExpressionSyntax> sinkCalls = [.. root.DescendantNodes().OfType<InvocationExpressionSyntax>().Where(call => IsSinkCall(call, sinkNames))];

		// A variable that a sink call or a code-carrying record takes as its code may hold nothing but a constant.
		HashSet<string> tracked = TrackedNames(root, sinkCalls);

		var findings = new List<string>();

		foreach (InvocationExpressionSyntax call in sinkCalls)
			ReadSinkCall(call, tracked, findings);

		// A name that a deconstruction or a loop gives its value holds a value that no single expression shows.

		foreach (SyntaxNode node in root.DescendantNodes())
		{
			switch (node)
			{
				case AssignmentExpressionSyntax { Left: var left, Right: var right } when IsText(right) && IsCodeName(left):
					findings.Add($"line {Line(node)}: {LastName(left)} is assigned {right}, which is no constant");
					break;

				case AssignmentExpressionSyntax { Left: IdentifierNameSyntax { Identifier.Text: var name }, Right: var value } when tracked.Contains(name) && !IsCodeValue(value, tracked):
					findings.Add($"line {Line(node)}: {name} is assigned {value}, which is no constant");
					break;

				case VariableDeclaratorSyntax { Identifier.Text: var declared, Initializer.Value: var initial } when tracked.Contains(declared) && !IsCodeValue(initial, tracked):
					findings.Add($"line {Line(node)}: {declared} starts as {initial}, which is no constant");
					break;

				case AssignmentExpressionSyntax { Left: TupleExpressionSyntax or DeclarationExpressionSyntax { Designation: ParenthesizedVariableDesignationSyntax } } deconstruction:
					findings.AddRange(DeconstructedNames(deconstruction.Left).Where(tracked.Contains).Select(name => $"line {Line(node)}: {name} is deconstructed, so its value is no constant"));
					break;

				case ForEachStatementSyntax { Identifier.Text: var item } when tracked.Contains(item):
					findings.Add($"line {Line(node)}: {item} is a loop variable, so its value is no constant");
					break;

				case ForEachVariableStatementSyntax { Variable: var variable } loop:
					findings.AddRange(DeconstructedNames(variable).Where(tracked.Contains).Select(name => $"line {Line(loop)}: {name} is a loop variable, so its value is no constant"));
					break;
			}
		}

		foreach (LiteralExpressionSyntax literal in root.DescendantNodes().OfType<LiteralExpressionSyntax>())
		{
			if (literal.IsKind(SyntaxKind.StringLiteralExpression) && BareCode().IsMatch(literal.Token.ValueText))
				findings.Add($"line {Line(literal)}: the bare code {literal}");
		}

		foreach (InterpolatedStringExpressionSyntax interpolated in root.DescendantNodes().OfType<InterpolatedStringExpressionSyntax>())
		{
			if (BuildsACode(interpolated))
				findings.Add($"line {Line(interpolated)}: the code {interpolated} is built from parts");
		}

		return new Scan(sinkCalls.Count, [.. findings.OrderBy(finding => finding.Contains("the bare code", StringComparison.Ordinal) ? 1 : 0)]);
	}

	private static IEnumerable<string> DeconstructedNames(SyntaxNode left) =>
		left.DescendantNodesAndSelf()
			.Select(node => node switch
			{
				IdentifierNameSyntax identifier => identifier.Identifier.Text,
				SingleVariableDesignationSyntax designation => designation.Identifier.Text,
				_ => null,
			})
			.OfType<string>();

	// An interpolated string that spells IRIS and then a hole or a digit builds a code, where a message never does.
	private static bool BuildsACode(InterpolatedStringExpressionSyntax interpolated)
	{
		for (int index = 0; index < interpolated.Contents.Count; index++)
		{
			if (interpolated.Contents[index] is not InterpolatedStringTextSyntax text)
				continue;

			string value = text.TextToken.ValueText;
			bool holeFollows = index + 1 < interpolated.Contents.Count;

			if (BuiltCode().IsMatch(value) || (holeFollows && value.EndsWith("IRIS", StringComparison.Ordinal)))
				return true;
		}

		return false;
	}

	// The names that hold a DiagnosticSink, so a sink named in another way than the usual ones is found by its declared type.
	private static HashSet<string> SinkNames(SyntaxNode root)
	{
		HashSet<string> names = [];

		foreach (SyntaxNode node in root.DescendantNodes())
		{
			string? name = node switch
			{
				VariableDeclaratorSyntax { Parent: VariableDeclarationSyntax { Type: var type } } variable when type.ToString() == "DiagnosticSink" => variable.Identifier.Text,
				ParameterSyntax { Type: var type } parameter when type?.ToString() == "DiagnosticSink" => parameter.Identifier.Text,
				PropertyDeclarationSyntax { Type: var type } property when type.ToString() == "DiagnosticSink" => property.Identifier.Text,
				_ => null,
			};

			if (name is not null)
				names.Add(name);
		}

		return names;
	}

	private static HashSet<string> TrackedNames(SyntaxNode root, List<InvocationExpressionSyntax> sinkCalls)
	{
		HashSet<string> tracked = [];

		IEnumerable<ExpressionSyntax?> firsts =
		[
			.. sinkCalls.Where(call => MethodOf(call) != "Report").Select(call => call.ArgumentList.Arguments.FirstOrDefault()?.Expression),
			.. root
				.DescendantNodes()
				.OfType<ObjectCreationExpressionSyntax>()
				.Where(creation => creation.Type.ToString() is "ScriptReadError" or "EncodingNote")
				.Select(creation => creation.ArgumentList?.Arguments.FirstOrDefault()?.Expression),
		];

		foreach (ExpressionSyntax? first in firsts)
		{
			if (first is IdentifierNameSyntax identifier)
				tracked.Add(identifier.Identifier.Text);
		}

		return tracked;
	}

	private static void ReadSinkCall(InvocationExpressionSyntax invocation, HashSet<string> tracked, List<string> findings)
	{
		string method = MethodOf(invocation);

		if (invocation.ArgumentList.Arguments.FirstOrDefault()?.Expression is not { } first)
			return;

		// Report takes a finding, whose Code initializer is the code, and a finding that is passed on is read where it is made.
		if (method == "Report")
		{
			InitializerExpressionSyntax? initializer = (first as BaseObjectCreationExpressionSyntax)?.Initializer;

			foreach (AssignmentExpressionSyntax assignment in initializer?.Expressions.OfType<AssignmentExpressionSyntax>() ?? [])
			{
				if (assignment.Left is IdentifierNameSyntax { Identifier.Text: "Code" } && !IsCodeValue(assignment.Right, tracked))
					findings.Add($"line {Line(invocation)}: the Code of the finding that Report takes is {assignment.Right}, which is no code");
			}

			return;
		}

		string? problem = first switch
		{
			LiteralExpressionSyntax => "a literal",
			InterpolatedStringExpressionSyntax => "an interpolated string",
			BinaryExpressionSyntax => "a concatenation",
			_ when IsCodeValue(first, tracked) => null,
			_ => $"{first}, which is no code",
		};

		if (problem is not null)
			findings.Add($"line {Line(invocation)}: the first argument of {method} is {problem}");
	}

	private static bool IsSinkCall(InvocationExpressionSyntax call, HashSet<string> sinkNames)
	{
		if (call.Expression is not MemberAccessExpressionSyntax access || access.Name.Identifier.Text is not ("Error" or "Warning" or "Hint" or "Report"))
			return false;

		string receiver = access.Expression.ToString();

		return SinkReceiver().IsMatch(receiver) || sinkNames.Contains(receiver.Split('.')[^1]);
	}

	private static string MethodOf(InvocationExpressionSyntax call) => ((MemberAccessExpressionSyntax)call.Expression).Name.Identifier.Text;

	private static string LastName(ExpressionSyntax expression) => expression.ToString().Split('.')[^1];

	private static bool IsCodeName(ExpressionSyntax expression) =>
		(expression is IdentifierNameSyntax identifier && identifier.Identifier.Text.EndsWith("Code", StringComparison.OrdinalIgnoreCase))
		|| expression is MemberAccessExpressionSyntax { Name.Identifier.Text: "Code" };

	private static bool IsText(ExpressionSyntax expression) =>
		(expression is LiteralExpressionSyntax literal && literal.IsKind(SyntaxKind.StringLiteralExpression))
		|| (expression is InterpolatedStringExpressionSyntax)
		|| expression.IsKind(SyntaxKind.AddExpression);

	// A code is a constant, nothing yet, a tracked variable, the code of another diagnostic, or a choice between those.
	private static bool IsCodeValue(ExpressionSyntax expression, HashSet<string> tracked) =>
		(expression is MemberAccessExpressionSyntax access && IsDiagnosticIds(access.Expression))
		|| expression.IsKind(SyntaxKind.NullLiteralExpression)
		|| (expression is IdentifierNameSyntax identifier && IsCodeName(identifier) && tracked.Contains(identifier.Identifier.Text))
		|| expression is MemberAccessExpressionSyntax { Name.Identifier.Text: "Code" }
		|| (expression is ConditionalExpressionSyntax conditional && IsCodeValue(conditional.WhenTrue, tracked) && IsCodeValue(conditional.WhenFalse, tracked));

	private static int Line(SyntaxNode node) => node.GetLocation().GetLineSpan().StartLinePosition.Line + 1;

	[GeneratedRegex("^IRIS[1-9][0-9]{3}$")]
	private static partial Regex CodePattern();

	[GeneratedRegex(@"^// IRIS([1-9])xxx:")]
	private static partial Regex GroupComment();

	[GeneratedRegex("^IRIS[0-9]{0,4}$")]
	private static partial Regex BareCode();

	[GeneratedRegex("IRIS[0-9]")]
	private static partial Regex BuiltCode();

	[GeneratedRegex(@"(^|\.)_?[dD]iagnostics$")]
	private static partial Regex SinkReceiver();

	private sealed record Scan(int SinkCalls, IReadOnlyList<string> Findings);
}
