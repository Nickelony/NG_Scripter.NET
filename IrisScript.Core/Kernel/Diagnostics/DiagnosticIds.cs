namespace IrisScript;

/// <summary>
/// Names the stable code of each message the compiler reports, so a host filters and groups diagnostics by the
/// code and never by the wording of a message.
/// </summary>
/// <remarks>
/// A code names the message, not its arguments: every unknown command takes <see cref="UnknownCommand"/>. The first digit
/// names the step that reports it, as the groups below show, and a code never changes once assigned. A new message takes
/// the next free number of its group. The compiler reports every group but <c>IRIS8xxx</c>, which the language service
/// reserves for the problems it finds itself. A code is a <see cref="string"/>, which a host compares, filters and
/// serializes as it reads it, and the guards keep every code unique and well formed.
/// </remarks>
public static class DiagnosticIds
{
	// IRIS1xxx: The options, Script.txt and the constants file, checked first; an error ends the analysis.

	/// <summary>A default script folder was guessed because neither candidate exists.</summary>
	public const string ScriptFolderGuessed = "IRIS1001";

	/// <summary>The default constants file does not exist next to the application.</summary>
	public const string DefaultConstantsFileMissing = "IRIS1002";

	/// <summary>A required option path is blank.</summary>
	public const string OptionPathNotSet = "IRIS1003";

	/// <summary>An option path names a file where a folder belongs, or the reverse.</summary>
	public const string OptionPathWrongKind = "IRIS1004";

	/// <summary>An option path does not exist.</summary>
	public const string OptionPathNotFound = "IRIS1005";

	/// <summary>The constants file cannot be read.</summary>
	public const string ConstantsFileUnreadable = "IRIS1006";

	/// <summary>The constants file holds no NG command definitions.</summary>
	public const string NgCommandDefinitionsMissing = "IRIS1007";

	/// <summary>The script folder holds no <c>Script.txt</c>.</summary>
	public const string ScriptTxtMissing = "IRIS1008";

	// IRIS2xxx: The constants file, Objects.h and the plugins, whose problems the analysis reports and goes on.

	/// <summary>A plugin constant has another value than the TRNG constant of the same name.</summary>
	public const string PluginConstantShadowsBuiltIn = "IRIS2001";

	/// <summary>A constants line lacks the colon between its name and its value.</summary>
	public const string ConstantLineMalformed = "IRIS2002";

	/// <summary>A constant name breaks the naming rule and is skipped.</summary>
	public const string ConstantNameInvalid = "IRIS2003";

	/// <summary>A constant value is not a number.</summary>
	public const string ConstantValueInvalid = "IRIS2004";

	/// <summary>A constant repeats an earlier line.</summary>
	public const string ConstantRepeated = "IRIS2005";

	/// <summary>The <c>Objects.h</c> file was not found.</summary>
	public const string ObjectsHNotFound = "IRIS2006";

	/// <summary>The <c>Objects.h</c> file cannot be read.</summary>
	public const string ObjectsHUnreadable = "IRIS2007";

	/// <summary>An enum the compiler reads is missing from <c>Objects.h</c>.</summary>
	public const string ObjectsHEnumMissing = "IRIS2008";

	/// <summary>An <c>Objects.h</c> item assigns a value, so its name does not resolve.</summary>
	public const string ObjectsHItemAssignsValue = "IRIS2009";

	/// <summary>An <c>Objects.h</c> enum lists an item twice.</summary>
	public const string ObjectsHItemRepeated = "IRIS2010";

	/// <summary>A file has a byte-order mark and is decoded as the mark says.</summary>
	public const string ByteOrderMarkDecoded = "IRIS2011";

	/// <summary>A file looks like UTF-8 without a byte-order mark and is read as Windows-1252.</summary>
	public const string Utf8WithoutByteOrderMark = "IRIS2012";

	/// <summary>A command definition repeats an earlier line.</summary>
	public const string CommandDefinitionRepeated = "IRIS2013";

	/// <summary>A command definition has an empty argument type.</summary>
	public const string CommandArgumentTypeEmpty = "IRIS2014";

	/// <summary>A command definition names an unknown argument type.</summary>
	public const string CommandArgumentTypeUnknown = "IRIS2015";

	/// <summary>A command definition does not have the expected form.</summary>
	public const string CommandDefinitionMalformed = "IRIS2016";

	/// <summary>A command definition names no command.</summary>
	public const string CommandDefinitionNameMissing = "IRIS2017";

	/// <summary>A Bool definition gives other arguments next to the Bool.</summary>
	public const string BoolDefinitionHasOtherArguments = "IRIS2018";

	/// <summary>A Bool definition gives 0 for both values, so the flag sets nothing.</summary>
	public const string BoolDefinitionSetsNothing = "IRIS2019";

	/// <summary>The code of a command definition lies outside the range the command word holds.</summary>
	public const string CommandCodeOutOfRange = "IRIS2020";

	/// <summary>The limit of a command definition is below -1.</summary>
	public const string CommandLimitBelowMinimum = "IRIS2021";

	/// <summary>A command definition gives more than one array type.</summary>
	public const string CommandDefinitionManyArrays = "IRIS2022";

	/// <summary>A command definition gives an array type before its last argument type.</summary>
	public const string CommandArrayNotLast = "IRIS2023";

	/// <summary>A field of a command definition is invalid.</summary>
	public const string CommandDefinitionFieldInvalid = "IRIS2024";

	/// <summary>The script folder cannot be listed for language <c>.dat</c> files.</summary>
	public const string ScriptFolderUnlistable = "IRIS2025";

	/// <summary>The script folder holds language <c>.dat</c> files a language switch would copy.</summary>
	public const string StaleLanguageDatFiles = "IRIS2026";

	/// <summary>The plugin folder cannot be read.</summary>
	public const string PluginFolderUnreadable = "IRIS2027";

	/// <summary>The subfolders of the plugin folder cannot be listed.</summary>
	public const string PluginSubfoldersUnlistable = "IRIS2028";

	/// <summary>A plugin script cannot be read.</summary>
	public const string PluginScriptUnreadable = "IRIS2029";

	/// <summary>A plugin ID is not a number.</summary>
	public const string PluginIdNotNumber = "IRIS2030";

	/// <summary>A plugin ID is invalid.</summary>
	public const string PluginIdInvalid = "IRIS2031";

	/// <summary>Two lines declare one plugin with different IDs.</summary>
	public const string PluginIdConflict = "IRIS2032";

	/// <summary>A plugin is declared but its DLL is missing.</summary>
	public const string PluginDllMissing = "IRIS2033";

	/// <summary>Text follows a Ctrl-Z byte, which ends the file.</summary>
	public const string TextAfterEndOfFileMark = "IRIS2034";

	// IRIS3xxx: The read and the parse of the script and its includes, and the #DEFINE scan of the parse.

	/// <summary>The value of a <c>#DEFINE</c> is invalid.</summary>
	public const string DefineValueInvalid = "IRIS3001";

	/// <summary>A <c>#DEFINE</c> reuses the name of another definition.</summary>
	public const string DefineReusesName = "IRIS3002";

	/// <summary>A <c>#DEFINE</c> repeats a name with a different value.</summary>
	public const string DefineValueDiffers = "IRIS3003";

	/// <summary>A <c>#DEFINE</c> repeats an earlier line with the same value.</summary>
	public const string DefineRepeated = "IRIS3004";

	/// <summary><c>Script.txt</c> lists no language file.</summary>
	public const string LanguageFilesMissing = "IRIS3005";

	/// <summary>The mode of an <c>ImportFile=</c> lies outside 0 to 2.</summary>
	public const string ImportModeOutOfRange = "IRIS3006";

	/// <summary>An import file cannot be read.</summary>
	public const string ImportFileUnreadable = "IRIS3007";

	/// <summary>An <c>ImportFile=</c> path is absolute.</summary>
	public const string ImportPathAbsolute = "IRIS3008";

	/// <summary>An <c>ImportFile=</c> path is longer than its field.</summary>
	public const string ImportPathTooLong = "IRIS3009";

	/// <summary>An import file was not found.</summary>
	public const string ImportFileNotFound = "IRIS3010";

	/// <summary>A field of an <c>ImportFile=</c> line is invalid.</summary>
	public const string ImportFieldInvalid = "IRIS3011";

	/// <summary>An <c>ImportFile=</c> line is invalid.</summary>
	public const string ImportLineInvalid = "IRIS3012";

	/// <summary>The index of a language file is invalid.</summary>
	public const string LanguageIndexInvalid = "IRIS3013";

	/// <summary>A <c>File=</c> line has an index other than the next one.</summary>
	public const string LanguageIndexUnexpected = "IRIS3014";

	/// <summary>A language file lacks the <c>.txt</c> extension.</summary>
	public const string LanguageFileExtensionMissing = "IRIS3015";

	/// <summary>A language file name holds a folder.</summary>
	public const string LanguageFilePathNotAlone = "IRIS3016";

	/// <summary>The script lists more language files than a script holds.</summary>
	public const string LanguageFilesTooMany = "IRIS3017";

	/// <summary>A value in the script is invalid.</summary>
	public const string ScriptValueInvalid = "IRIS3018";

	/// <summary>The script file was not found.</summary>
	public const string ScriptFileNotFound = "IRIS3019";

	/// <summary>The script has no <c>[Title]</c> or <c>[Level]</c> section.</summary>
	public const string StartSectionMissing = "IRIS3020";

	/// <summary>A <c>#DEFINE @plugin</c> line stands outside a level or title section.</summary>
	public const string PluginDefineOutsideSection = "IRIS3021";

	/// <summary>A line stands above the first section.</summary>
	public const string LineAboveFirstSection = "IRIS3022";

	/// <summary>A line has no <c>=</c> character, so it names no command.</summary>
	public const string CommandMissing = "IRIS3023";

	/// <summary>A word is not a directive.</summary>
	public const string DirectiveNotRecognized = "IRIS3024";

	/// <summary>A section has an unexpected number of extensions.</summary>
	public const string ExtensionCountUnexpected = "IRIS3025";

	/// <summary>A <c>&gt;</c> inside a <c>//</c> comment continues the line.</summary>
	public const string CommentSwallowsContinuation = "IRIS3026";

	/// <summary>Text after a <c>&gt;</c> continuation would be dropped.</summary>
	public const string ContinuationTextDropped = "IRIS3027";

	/// <summary>A <c>&gt;</c> continuation ends the file.</summary>
	public const string ContinuationAtEndOfFile = "IRIS3028";

	/// <summary>A <c>&gt;</c> continuation splits a value or a word.</summary>
	public const string ContinuationSplitsValue = "IRIS3029";

	/// <summary>A script file cannot be read.</summary>
	public const string FileUnreadable = "IRIS3030";

	/// <summary><c>#INCLUDE</c> files nest too deeply.</summary>
	public const string IncludeNestingTooDeep = "IRIS3031";

	/// <summary>A run includes too many files.</summary>
	public const string IncludeCountTooHigh = "IRIS3032";

	/// <summary>An <c>#INCLUDE</c> name holds a <c>;</c> or a <c>//</c>.</summary>
	public const string IncludeNameHoldsComment = "IRIS3033";

	/// <summary>An <c>#INCLUDE</c> name opens a double quote it never closes.</summary>
	public const string IncludeQuoteUnclosed = "IRIS3034";

	/// <summary>An <c>#INCLUDE</c> line goes on after the quoted name.</summary>
	public const string IncludeLineContinues = "IRIS3035";

	/// <summary>An <c>#INCLUDE</c> directive names no file.</summary>
	public const string IncludeNameMissing = "IRIS3036";

	/// <summary>An <c>#INCLUDE</c> name holds a space outside quotes.</summary>
	public const string IncludeNameHoldsSpace = "IRIS3037";

	/// <summary>An include file was not found.</summary>
	public const string IncludeFileNotFound = "IRIS3038";

	/// <summary>An include file exists under two spellings that differ.</summary>
	public const string IncludeCaseConflict = "IRIS3039";

	/// <summary>A section does not know a command.</summary>
	public const string UnknownCommand = "IRIS3040";

	/// <summary>An <c>ImportFile=</c> ID is already declared.</summary>
	public const string ImportIdDeclared = "IRIS3041";

	/// <summary>An <c>ImportFile=</c> ID is the same word as another ID.</summary>
	public const string ImportIdAliased = "IRIS3042";

	/// <summary>A script line uses a feature, or a command of the section that another dialect has, which the dialect of the run leaves out.</summary>
	public const string ScriptFeatureNotInDialect = "IRIS3045";

	// IRIS4xxx: The language files, whose error skips the composition of the outputs.

	/// <summary>A language file cannot be read.</summary>
	public const string LanguageFileUnreadable = "IRIS4001";

	/// <summary>A section header appears twice.</summary>
	public const string SectionHeaderRepeated = "IRIS4002";

	/// <summary>A line stands above the first section header.</summary>
	public const string LineAboveFirstHeader = "IRIS4003";

	/// <summary>A section header is followed by a comment.</summary>
	public const string HeaderFollowedByComment = "IRIS4004";

	/// <summary>A section header has spaces or tabs around it.</summary>
	public const string HeaderPadded = "IRIS4005";

	/// <summary>An indented line counts as a string, not a comment.</summary>
	public const string CommentIndented = "IRIS4006";

	/// <summary>A section header sits inside <c>[ExtraNG]</c>.</summary>
	public const string HeaderInsideExtraNg = "IRIS4007";

	/// <summary>An <c>[ExtraNG]</c> line lacks its colon.</summary>
	public const string ExtraNgLineMalformed = "IRIS4008";

	/// <summary>An <c>[ExtraNG]</c> index is invalid.</summary>
	public const string ExtraNgIndexInvalid = "IRIS4009";

	/// <summary>An <c>[ExtraNG]</c> index lies outside 0 to 32767.</summary>
	public const string ExtraNgIndexOutOfRange = "IRIS4010";

	/// <summary>An <c>[ExtraNG]</c> index holds two texts.</summary>
	public const string ExtraNgIndexShared = "IRIS4011";

	/// <summary>An <c>[ExtraNG]</c> string is listed twice.</summary>
	public const string ExtraNgStringRepeated = "IRIS4012";

	/// <summary>A tag at the start of a text is removed from it.</summary>
	public const string TagRemovedFromText = "IRIS4013";

	/// <summary>A line counts as an empty string.</summary>
	public const string EmptyStringLine = "IRIS4014";

	/// <summary>A line that is not a section header counts as a string.</summary>
	public const string NonHeaderLineIsString = "IRIS4015";

	/// <summary>A listed language file is missing.</summary>
	public const string LanguageFileMissing = "IRIS4016";

	/// <summary>No main language is selected, so the first language ships.</summary>
	public const string MainLanguageNotSelected = "IRIS4017";

	/// <summary>The main language index lies outside the listed languages.</summary>
	public const string MainLanguageIndexOutOfRange = "IRIS4018";

	/// <summary>The main language is not one of the listed languages.</summary>
	public const string MainLanguageNotListed = "IRIS4019";

	/// <summary>Two language files hold different numbers of strings.</summary>
	public const string StringCountsDiffer = "IRIS4020";

	/// <summary>The main language lacks an <c>[ExtraNG]</c> string index.</summary>
	public const string MainLanguageExtraNgMissing = "IRIS4021";

	/// <summary>A language file uses a feature that the dialect of the run leaves out.</summary>
	public const string LanguageFeatureNotInDialect = "IRIS4022";

	/// <summary>A language file holds another number of strings than the engine of the dialect reads from it.</summary>
	public const string LanguageStringCountWrong = "IRIS4024";

	// IRIS5xxx: The NG compile and the string lookups, which report every error.

	/// <summary>A file number exceeds the 16-bit range.</summary>
	public const string FileNumberOverflow = "IRIS5001";

	/// <summary>A classic command uses an index for extra NG strings.</summary>
	public const string ExtraNgIndexInClassicCommand = "IRIS5002";

	/// <summary>An extra NG string with the index was not found.</summary>
	public const string ExtraNgStringNotFound = "IRIS5003";

	/// <summary>A binary string is malformed.</summary>
	public const string BinaryStringInvalid = "IRIS5004";

	/// <summary>A string matches one language line only when spaces and comments are ignored.</summary>
	public const string StringMatchesLooselyOne = "IRIS5005";

	/// <summary>A string matches several language lines when spaces and comments are ignored.</summary>
	public const string StringMatchesLooselyMany = "IRIS5006";

	/// <summary>An array holds more values than its count byte allows.</summary>
	public const string ArrayTooLong = "IRIS5007";

	/// <summary>An array ends in a partial group.</summary>
	public const string ArrayPartialGroup = "IRIS5008";

	/// <summary><c>IGNORE</c> is replaced by the <c>_</c> discard.</summary>
	public const string IgnoreReplacedByDiscard = "IRIS5009";

	/// <summary>An argument type is unsupported.</summary>
	public const string ArgumentTypeUnsupported = "IRIS5010";

	/// <summary>A slot number lies outside the range of a slot.</summary>
	public const string SlotOutOfRange = "IRIS5011";

	/// <summary>A slot number lies beyond the slots of <c>Objects.h</c>.</summary>
	public const string SlotBeyondObjectsH = "IRIS5012";

	/// <summary>A string is missing from the first language file.</summary>
	public const string StringNotInFirstLanguage = "IRIS5013";

	/// <summary>A plugin name is not an ExtraNG string.</summary>
	public const string PluginNameNotExtraNgString = "IRIS5014";

	/// <summary>A command repeats within one section.</summary>
	public const string CommandDuplicated = "IRIS5015";

	/// <summary>A command writes more words of arguments than it holds.</summary>
	public const string CommandTooManyWords = "IRIS5016";

	/// <summary>A trigger group is not a script command.</summary>
	public const string TriggerGroupNotCommand = "IRIS5017";

	/// <summary>A command belongs to the <c>[Options]</c> section only.</summary>
	public const string CommandOnlyInOptions = "IRIS5018";

	/// <summary>A command belongs to the <c>[Title]</c> section only.</summary>
	public const string CommandOnlyInTitle = "IRIS5019";

	/// <summary>A command belongs to a <c>[Level]</c> or <c>[Title]</c> section only.</summary>
	public const string CommandOnlyInLevelOrTitle = "IRIS5020";

	/// <summary>A section holds more commands of a kind than it takes.</summary>
	public const string CommandsTooMany = "IRIS5021";

	/// <summary>An argument names an import ID no <c>ImportFile=</c> declares.</summary>
	public const string ImportIdUndeclared = "IRIS5022";

	/// <summary>The constants file defines no word form of <c>TriggerGroup=</c>.</summary>
	public const string TriggerGroupWordFormMissing = "IRIS5023";

	/// <summary><c>TriggerGroup=</c> keeps its long form only for a literal with a plugin ID.</summary>
	public const string TriggerGroupLongFormOnly = "IRIS5024";

	/// <summary>The syntax for clearing the plugin table is wrong.</summary>
	public const string PluginClearSyntaxWrong = "IRIS5025";

	/// <summary>A <c>@plugin</c> line defines something other than a plugin name.</summary>
	public const string PluginDefineSyntaxWrong = "IRIS5026";

	/// <summary>A plugin name was already defined.</summary>
	public const string PluginNameRepeated = "IRIS5027";

	/// <summary>A plugin ID is already defined for another plugin.</summary>
	public const string PluginIdRepeated = "IRIS5028";

	/// <summary>A slot argument names something that is not a slot.</summary>
	public const string SlotArgumentNotSlot = "IRIS5029";

	/// <summary>A slot argument writes a hexadecimal form a slot does not take.</summary>
	public const string SlotHexadecimalForm = "IRIS5030";

	/// <summary>A <c>TriggerGroup=</c> plugin ID passes the conversion limit.</summary>
	public const string TriggerGroupPluginIdTooHigh = "IRIS5031";

	/// <summary>An exported trigger references a plugin no <c>Plugin=</c> line declares.</summary>
	public const string TriggerPluginUndeclared = "IRIS5032";

	// IRIS6xxx: The classic compile and the composition of the outputs, which report every error.

	/// <summary>The classic strings take more bytes than a language <c>.dat</c> holds.</summary>
	public const string ClassicStringsTooLarge = "IRIS6001";

	/// <summary>A referenced file was not found.</summary>
	public const string ReferencedFileNotFound = "IRIS6002";

	/// <summary>The file of an ExtraNG string holds a semicolon.</summary>
	public const string ReferencedFileHoldsSemicolon = "IRIS6003";

	/// <summary>An ExtraNG string is longer than a string can hold.</summary>
	public const string ExtraNgStringTooLong = "IRIS6004";

	/// <summary>The NG options section holds more words than the format allows.</summary>
	public const string NgOptionsSectionTooLarge = "IRIS6005";

	/// <summary>An NG level section holds more words than the format allows.</summary>
	public const string NgLevelSectionTooLarge = "IRIS6006";

	/// <summary>The field boundaries of the NG header do not parse.</summary>
	public const string NgHeaderBoundariesCorrupt = "IRIS6007";

	/// <summary>A mini-tag of the NG header runs past the end of its section.</summary>
	public const string NgHeaderMiniTagOverrun = "IRIS6008";

	/// <summary>The NG header counts a different number of mini-tags than were written.</summary>
	public const string NgHeaderMiniTagCountMismatch = "IRIS6009";

	/// <summary>An image cannot be read.</summary>
	public const string ImageUnreadable = "IRIS6010";

	/// <summary>An image could not be encrypted.</summary>
	public const string ImageEncryptionFailed = "IRIS6011";

	/// <summary>An image to encrypt was not found.</summary>
	public const string ImageToEncryptNotFound = "IRIS6012";

	/// <summary>An image is too small to encrypt.</summary>
	public const string ImageTooSmall = "IRIS6013";

	/// <summary>The pix folder holds only the encrypted copy of an image, and no <c>IF_CRYPTIC</c> flag is set.</summary>
	public const string ImageCrypticMissing = "IRIS6014";

	/// <summary>Several outputs map to one file name.</summary>
	public const string OutputNameCollision = "IRIS6015";

	/// <summary>The selected main language was not compiled.</summary>
	public const string MainLanguageNotCompiled = "IRIS6016";

	/// <summary>A referenced file cannot be read.</summary>
	public const string ReferencedFileUnreadable = "IRIS6017";

	/// <summary><c>Script.dat</c> is too small to encrypt.</summary>
	public const string ScriptDatTooSmallToEncrypt = "IRIS6018";

	/// <summary>The <c>FMV=</c> index lies outside 0 to 127.</summary>
	public const string FmvIndexOutOfRange = "IRIS6019";

	/// <summary>The <c>FMV=</c> trigger is neither 0 nor 1.</summary>
	public const string FmvTriggerInvalid = "IRIS6020";

	/// <summary>The legend text is missing from the language file.</summary>
	public const string LegendTextNotFound = "IRIS6021";

	/// <summary>A <c>LensFlare=</c> coordinate is out of range.</summary>
	public const string LensFlareCoordinateOutOfRange = "IRIS6022";

	/// <summary>A string is missing from the language file.</summary>
	public const string StringNotInLanguageFile = "IRIS6023";

	/// <summary>A level has several <c>LoadCamera=</c> lines.</summary>
	public const string LoadCameraRepeated = "IRIS6024";

	/// <summary>The level name is missing from the language file.</summary>
	public const string LevelNameNotInLanguageFile = "IRIS6025";

	/// <summary>A section requires a <c>LoadCamera=</c> command.</summary>
	public const string LoadCameraRequired = "IRIS6026";

	/// <summary>A named section requires a <c>LoadCamera=</c> command.</summary>
	public const string LoadCameraRequiredInSection = "IRIS6027";

	/// <summary>A section lacks its <c>Level=</c> command.</summary>
	public const string LevelCommandMissing = "IRIS6028";

	/// <summary><c>Level=</c> gives an empty level path.</summary>
	public const string LevelPathEmpty = "IRIS6029";

	/// <summary>A level section lacks its <c>Name=</c> command.</summary>
	public const string NameCommandMissing = "IRIS6030";

	/// <summary><c>Name=</c> gives an empty level name.</summary>
	public const string LevelNameEmpty = "IRIS6031";

	/// <summary>A string index does not fit the byte that holds it.</summary>
	public const string StringIndexBeyondByte = "IRIS6032";

	/// <summary>The script holds more sections than the format supports.</summary>
	public const string SectionsTooMany = "IRIS6033";

	/// <summary>The level names table is larger than the format supports.</summary>
	public const string LevelNamesTableTooLarge = "IRIS6034";

	/// <summary>The section data is larger than the format supports.</summary>
	public const string SectionDataTooLarge = "IRIS6035";

	/// <summary>A section declares a slot without its companion line.</summary>
	public const string SlotCompanionMissing = "IRIS6036";

	/// <summary>An extension list is longer than its field.</summary>
	public const string ExtensionListTooLong = "IRIS6037";

	/// <summary>A string holds a character Windows-1252 cannot represent.</summary>
	public const string StringNotRepresentable = "IRIS6038";

	/// <summary>A section holds more lines of a command than the engine of the dialect takes.</summary>
	public const string CommandLinesTooMany = "IRIS6042";

	// IRIS7xxx: The publication of a compile, which an analysis never reaches.

	/// <summary>The analysis did not produce the data needed to write the outputs.</summary>
	public const string AnalysisDataMissing = "IRIS7001";

	/// <summary>A folder cannot be listed for stale <c>.dat</c> files.</summary>
	public const string StaleFolderUnlistable = "IRIS7002";

	/// <summary>A file could not be deleted.</summary>
	public const string DeleteFailed = "IRIS7003";

	/// <summary>An output could not be staged.</summary>
	public const string StagingFailed = "IRIS7004";

	/// <summary>The old output could not be set aside.</summary>
	public const string OldOutputSetAsideFailed = "IRIS7005";

	/// <summary>An output could not be written.</summary>
	public const string WriteFailed = "IRIS7006";

	/// <summary>An output could not be restored after a failed publication.</summary>
	public const string RestoreFailed = "IRIS7007";

	/// <summary>A file could not be deleted after the outputs were published.</summary>
	public const string CleanupDeleteFailed = "IRIS7008";

	/// <summary>A temporary file could not be deleted.</summary>
	public const string TemporaryFileDeleteFailed = "IRIS7009";

	/// <summary>The existing <c>Script.dat</c> lists no language file the compiler can read.</summary>
	public const string ExistingScriptDatListsNoLanguage = "IRIS7010";

	/// <summary>The existing <c>Script.dat</c> cannot be read.</summary>
	public const string ExistingScriptDatUnreadable = "IRIS7011";

	// IRIS8xxx: The language service alone, for a problem that no compile reports.

	/// <summary>An enemy damage line of the constants file does not read as expected and is skipped.</summary>
	public const string EnemyDamageLineSkipped = "IRIS8001";

	/// <summary>A scancode line of the constants file does not read as expected and is skipped.</summary>
	public const string ScancodeLineSkipped = "IRIS8002";

	/// <summary>A placeholder line of the constants file does not read as expected and is skipped.</summary>
	public const string PlaceholderLineSkipped = "IRIS8003";

	// IRIS9xxx: Messages that several steps write, such as an argument count.

	/// <summary>An argument is invalid.</summary>
	public const string ArgumentInvalid = "IRIS9001";

	/// <summary>A value lies outside 0 to 255.</summary>
	public const string ValueOutOfByteRange = "IRIS9002";

	/// <summary>A command gets a different number of arguments than it takes.</summary>
	public const string ArgumentCountWrong = "IRIS9003";

	/// <summary>A setting repeats with a different value.</summary>
	public const string SettingValueDiffers = "IRIS9004";

	/// <summary>A setting repeats with the same value.</summary>
	public const string SettingRepeated = "IRIS9005";

	/// <summary>A section gives <c>Level=</c> twice.</summary>
	public const string SecondLevelPath = "IRIS9006";

	/// <summary>An argument is out of range.</summary>
	public const string ArgumentOutOfRange = "IRIS9007";

	/// <summary>A text holds a character where the game would end the string.</summary>
	public const string StringEndCharacter = "IRIS9008";

	/// <summary>A text holds an invalid hexadecimal escape.</summary>
	public const string HexEscapeInvalid = "IRIS9009";

	/// <summary>A switch value is neither <c>ENABLED</c> nor <c>DISABLED</c>.</summary>
	public const string SwitchValueInvalid = "IRIS9010";
}
