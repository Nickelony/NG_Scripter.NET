# Language service

`IrisScript.LanguageService` gives an editor or a language server the IrisScript language: its syntax,
its outline, folding, links and semantic tokens, its reference data, its TextMate grammar, and the stop of the
compiler's diagnostics. It reads the tables of `IrisScript.Core`, the project that holds the compiler's
reusable layers, and references neither the compiler nor its pipeline and hosting, and the compiler never references
it, so nothing it does can change a compile's bytes or diagnostics. The compiler is the source of every diagnostic, but the
`IRIS8xxx` warnings that the service makes of the constants file lines that no compile reads.

```csharp
using IrisScript;
using IrisScript.LanguageService;

IrisScriptCompilerOptions options = IrisScriptCompilerOptions.CreateDefaults(IrisScriptDialect.Trng, @"C:\TRLE");
IrisScriptEnvironment environment = IrisScriptEnvironment.Load(options);

var service = new IrisScriptLanguageService(IrisScriptDialect.Trng);
var document = IrisScriptDocument.Parse("[Level]\r\nName= Coastal Ruins\r\nSnow= SNOW_ALL_OUTSIDE\r\n");

foreach (IrisScriptSemanticToken token in service.GetSemanticTokens(document, environment))
    Console.WriteLine($"{token.Line}:{token.Character} {token.Type}");
```

## Positions

- A line is 0-based, and a character is a 0-based UTF-16 unit of the line as the document holds it, as LSP and
  CodeKit count them.
- CRLF, LF and CR each end a line, as the compiler splits a file, and a final terminator starts no line, so
  `LineCount` of `a\r\n` is 1. An editor counts a line after that terminator, and `GetLineText` gives an empty
  text for it.
- A range is half-open, and a range of a command that `>` continues covers several lines. A token never leaves
  its line.

## Syntax model

`IrisScriptDocument.Parse` reads a script, an include file or a language file into a token stream, its logical
lines and its sections. It follows the compiler's line rules and never stops at an error, so a line the compiler
stops at is read as `SyntaxLineKind.Invalid` and the lines after it are read as usual.

The rules are the compiler's own, which [the syntax kernel](ARCHITECTURE.md#the-syntax-kernel) of the core owns. The service
splits lines, finds comments, tells directives, headers and commands, splits arguments and reads include names with the kernel.
It builds its tolerant tree on top, so a line never reads one way for the compiler and another for the editor.
`ScriptSectionKind` is the public mirror of the kernel's one section enum, and `ScriptSectionKinds` maps one to the other in one
place.

- A `;` starts a comment anywhere, and a `//` only in a line without `;`. The service finds the comment with the
  kernel's rule, `ScriptLineText.CommentStart`.
- A `>` before the comment joins the next line to the command, and a `>` after a `//` is part of the comment.
- A command line splits at every comma, quotes having no meaning, and `Name=` and `Legend=` keep their text after
  the `=` as one argument, commas included. The name and each argument are trimmed of any Unicode whitespace, as the
  compiler's `Trim` does, so a no-break space at an edge is no part of an argument.
- An `#INCLUDE` line gives the first quoted name, whatever stands before it, and the text after the closing quote is
  marked `Unknown`; a name without quotes is the rest of the line.
- An argument of numbers and names joined by `+` and `-` reads as `Number`, `Name` and `Operator` tokens, and any
  other argument as one `Text` token.
- A bracketed line is a header, and a header that names no section of the document's kind opens a section of
  kind `Unknown`.
- A line of an include file above its first header belongs to no section, because it takes the section of the line
  that includes it.
- A language file reads headers, `;` comments and strings, an `[ExtraNG]` string as its index and its text, and
  the lines after `THE LAST STRING ENTRY` as comments, because the compiler reads none of them. A header matches as the
  compiler matches it, without regard to case by the ordinal rule, and the service also takes one with spaces or tabs around it.
- A line of spaces or tabs under a classic header is an empty string, a `Text` line with one empty argument and no
  token, because the compiler stores it and every later index counts it. A line with no character is no string, and
  neither is a line of spaces above the first header. In `[ExtraNG]` the compiler trims spaces only, so a `;` after a
  tab is no comment there, a tab stays in an index and in a text, and a line of tabs, like any line without an index, is a
  `Text` line without arguments.

The document lists its includes, its defines and its `Plugin=` lines, so an editor finds them without a second
parse.

The lines, the syntax lines and the tokens of a document, and the semantic tokens of a request, sit in chunked lists
that never grow an array past about 40 KB, below the 85,000 bytes of the large object heap, so they stay off it whatever the length of the document, and
typing in a long one triggers no full collection for them. The lists of includes, defines and sections, and the results
of the outline and the folding, grow with their own counts, which a document keeps small. A semantic token request
costs a search of the syntax tokens for each argument, so a line of many arguments costs no more than the same
arguments on many lines.

## Features

`IrisScriptLanguageService` answers each request with a result shaped as the LSP and CodeKit request it
answers. It holds no document and no project, so one instance serves a binding from any thread.

| Request | Answer |
| --- | --- |
| `GetDocumentSymbols` | The sections, a level named by its `Name=` text, each with its includes and defines; an include or define above the first header stands alone. A section keeps its header as written, and an entry with a blank name or a `#DEFINE @plugin` line is left out |
| `GetFoldingRanges` | Each section, run of comment lines, run of `#INCLUDE` lines and command that `>` continues |
| `GetDocumentLinks` | The file each `#INCLUDE` opens: the name beside the including file, else in the script folder by the name after its last `\` or `:`, else the first path, marked absent |
| `GetSemanticTokens` | The meaning of each header, command, name and text argument, by the types and modifiers of `IrisScriptSemanticTokenLegend` |
| `GetCommands` | The documentation of each command and directive the dialect takes: a classic command where the compiler's catalog has it for the dialect, an NG command and a directive where the dialect has their features |
| `GetCatalogs` | The Script Catalog categories of the dialect with their rows |

A link takes the casing of the file on disk, and a file of the overlay counts as existing.

Every request is an instance method of `IrisScriptLanguageService`, so the dialect, and any option a later request
needs, reach each one without a change of a call site.

### Result types

A result type is a sealed class, or a sealed record of `init` properties when it holds no collection, and none is a
positional record, so a field added later breaks no caller. A type that holds a list, such as `SyntaxLine`,
`IrisScriptSymbol`, `ReferenceCommand` or `ReferenceCatalog`, is a class and compares by reference, and a record
compares its properties by value. `IrisScriptAnalysis` is a class, and two instances are never equal. The
coordinates and the tokens, `ScriptPosition`, `ScriptRange`, `SyntaxToken` and `IrisScriptSemanticToken`, stay
positional structs, because their shape is fixed and an editor makes thousands of them.
`LanguageServiceArchitectureTests.PublicResultTypes_ArePositionalNowhere_AndHoldNoCollectionInARecord` holds the rule.

### Folding kinds

`IrisScriptFoldingKind` tells a host what a range folds, and IrisScript has no region markers, so no value maps to the LSP kind `region`:

| Kind | Folds | LSP kind |
| --- | --- | --- |
| `Section` | A `[Header]` section up to the next header | The custom string `section`, which LSP 3.17 allows, and a client that does not know it reads an ordinary block |
| `Continuation` | One command that `>` continues over several lines | None |
| `Comment` | A run of comment lines | `comment` |
| `Imports` | A run of `#INCLUDE` lines | `imports` |

### Semantic tokens

A name of an expression resolves as the compiler resolves it: a `#DEFINE` of the same file, then a constant, a
plugin constant, a slot and a static. The `_` discard is a constant, because it stands for `IGNORE`.

- A command is classic when its section takes it as a classic command, which the `[Options]` builder tries first,
  then NG when the constants file defines it, and unknown otherwise.
- An NG `String` argument, a level path, an inventory name, the text of `Name=` and `Legend=` and every value of an
  extension section are text, whatever they hold.
- A line above the first header, or under a header that names no section, takes the classic commands of any section.

### Dialects

The compiler takes the same value as `IrisScriptCompilerOptions.Dialect`, and the service asks the `DialectProfile` of that
value which features the dialect takes, so a dialect that the compiler adds needs no check of its own here.
The service only filters and marks what it shows. Which classic command exists in which section comes from the compiler's
`ClassicCommandCatalog`, and the reference data documents the commands and decides none of their existence.

| Dialect | Effect |
| --- | --- |
| `Trng` | Every command, directive and category |
| `Tr4` | NG commands and directives are marked `NotInDialect`, no `#INCLUDE` gives a link, the outline holds the sections alone and the folding no run of includes, the commands are the classic ones of its table, and the categories are those that need no NG layer |
| `Tr5` | As `Tr4`, with the commands of the TR5 table |

## Environment

`IrisScriptEnvironment.Load` reads what a project gives the service besides its scripts, through the overlay of
unsaved files and with the compiler's own readers. It does so through `ProjectEnvironment`, the core's one loader of these
inputs ([The project environment](ARCHITECTURE.md#the-project-environment)), which a compile uses too, and replays what the
loader recorded in the order the service reports it:

- The constants file of the options, for the reference data and the NG command definitions.
- `Objects.h` of the engine folder, for the slot and static names, or the file of `IrisScriptCompilerOptions.DefaultObjectsHeaderPath`
  when the engine folder has none. The file in the engine folder wins, and the diagnostics of the read name the file that was read.
- The plugin scripts that the compiler's discovery finds in the plugin folder, with their remarks, so a plugin
  constant completes where it resolves.

A missing, blank or unreadable input leaves its part empty, and `Diagnostics` holds the warning or the error a
compile reports about it. The path checks are the compiler's own, `IrisScriptCompilerOptions.CheckEngineFolder`,
`CheckPluginFolder` and `CheckConstantsFile`, which `Validate` runs too, and `IrisScriptReference.Load` shares the
constants file read, so a finding carries the code and the wording of a compile. The loader keeps the findings of the three path
checks apart from the reads, because a compile reports them as its option checks and replays the reads alone. A folder that does not exist or that
names a file gives the compiler's finding as well as the read of what it should hold, and the environment never
words an option problem of its own. Neither `Load` nor the cache throws for a folder that cannot be listed or that vanishes
while it is read, for a blank path, or for a path that holds a character no path holds: the compiler's discovery warns
about the folder, and the other cases read as a path that is not set or a file that is not found. A line that the
constants parser skips, in the constants file or in a plugin script, carries the compiler's own code, `IRIS2002` to
`IRIS2005`. An enemy damage, scancode or placeholder line of the constants file that the service skips is a warning of the
service, which no compile reports and which takes an `IRIS8xxx` code, and the compile's note about a plugin constant that
the constants file also defines is not reproduced.

`IrisScriptEnvironment.Project` gives the loaded `ProjectEnvironment`. A host passes it to
`IrisScriptCompiler.Analyze(options, overlay, environment)` or to `CompilationHost.GetDiagnosticsAsync(options, dirtyFiles, environment)`,
so the analysis reads the constants file, `Objects.h` and the plugin scripts no second time. The analysis checks `IsCurrent`
first and loads its own environment when an input changed, so the result never depends on a stale environment.

On the fixture workspace of the tests, an analysis took about 8 ms, and about 3.5 ms with a loaded environment. On a
generated script of 8,800 lines it took about 42 ms against 36 ms, because the load costs a fixed 6 ms.

`IrisScriptEnvironmentCache` keeps the environment across requests and reads it again only when `IsCurrent`
fails. It fails when a path of the options differs, compared without regard to case, or when the constants file,
`Objects.h` or a plugin script changed its size or last write time on disk or its text in the overlay, or appeared
or went, or when a plugin folder became unreadable or readable again. The engine folder's `Objects.h` is stamped even while the
default header is read, so a file that appears there takes over from the default header.
A check stats the inputs through the resolved paths of the load, which took about half a millisecond on the test machine.
It resolves the paths again only when an input reads as missing, where a read parses every input. An engine `Objects.h`
that is missing while the default header is read does not count, so a project that ships none stays on the fast path.

- While the default header is read, on a file system that tells cases apart, the cache watches only the engine path
  that the load resolved. An engine `Objects.h` under another case, or one in an engine folder renamed only in case,
  is seen once another input changes, such as the default header or the constants file; touching the new file does
  not help. A compile always reads it.
- A file replaced by one of the same size and last write time, as a copy that keeps the time does, is not seen on
  disk. A host that edits files that way touches the file or passes its text through the overlay.
- The cache holds one environment, so a host that alternates between two projects keeps one cache for each.
- The links and the project files treat a name that no path can hold as a file that does not exist: the include gives
  no link, and a blank script folder gives an empty project.

## Project files

`IrisScriptProjectFiles.Read` follows `Script.txt` through its includes with the compiler's include rules, the kernel's
`IncludeLimits` and `IncludeLocator`, and through the overlay, and lists the language files its `File=` lines name. It never stops at an error, and it reads
each file once, so an include cycle ends. It reads each file as the compiler does: the name of an `#INCLUDE` collapses a run of
blanks, so `#INCLUDE "Levels  A.txt"` opens `Levels A.txt`, and the text after the first Ctrl-Z of a file is not read.

- `Includes` is the include graph: each `#INCLUDE` line, the file it opens and whether that file exists.
- `LanguageFiles` holds the `File=` lines of the `[Language]` section only. The lines of an include above its first
  header take the section of the line that includes it, so an include in `[Language]` adds its files, and a `File=` line
  above the first section of `Script.txt`, which the compiler rejects, adds none. The section that an include ends in
  carries on in the including file until its next header, so a `File=` line after an include that opens `[Language]`
  adds its file too.
- `KindOf` tells a host to parse a buffer as a script or as a language file, so the unsaved buffer of an include or
  of a language file is read on its own against the cached environment.

## Diagnostics

The compiler is the source of every diagnostic but the service's `IRIS8xxx` warnings, and it names each one: `CompilerDiagnostic.Code` is a stable code
that the compiler sets where it reports the message, as a `DiagnosticIds` constant, so a host filters and groups by
the code rather than by the wording. The service takes the diagnostics and the `ReachedComposition` flag of a
compiler result, never the result type itself, and `IrisScriptAnalysis.From(result.Diagnostics, result.ReachedComposition)`
adds whether the analysis stopped.

| Codes | Step of the analysis |
| --- | --- |
| `IRIS1xxx` | The options, `Script.txt` and the constants file, checked first |
| `IRIS2xxx` | The grammar of the constants file, `Objects.h`, the plugins and the text encodings |
| `IRIS3xxx` | The read and the parse of the script and its includes, and its `#DEFINE` values |
| `IRIS4xxx` | The language files |
| `IRIS5xxx` | The NG compile and the string lookups |
| `IRIS6xxx` | The classic compile and the composition of the outputs |
| `IRIS7xxx` | The publication of a compile |
| `IRIS8xxx` | The language service alone: a problem that no compile reports, such as a constants file line it skips |
| `IRIS9xxx` | A message that several steps write, such as an argument count |

The first digit of a code names the step that reports it.

- A code names a message, not its arguments, and never changes once assigned. A new message takes the next free
  number of its step's range, and every code is a named constant of `DiagnosticIds`, which the compiler's sink takes
  as its first argument.
- Every diagnostic has a code, so no code stands for an unnamed message. A message that no compile reports, such as the
  constants file line that the service skips, takes a code of the service's own `IRIS8xxx` group, which the compiler never emits.
- `DiagnosticIdGuardTests` holds each constant to its rules: it is unique and well formed, it stands in the group of its
  first digit, a frozen list pins every code, the compiler or the service uses it, and no sink call or code assignment
  names a code by a text.
- The compiler stops at the first error of the options, of the script and of the language files, which include the choice
  of the main language and the string counts, and checks nothing after it. A language stop comes after the NG compile,
  so the NG compile's diagnostics are in the list. `AnalysisResult.ReachedComposition`, which `CompileResult` and `DiagnosticsResult` carry too,
  says whether the analysis ran on to the composition, and `IrisScriptAnalysis.StoppedAt` is the last error of
  an analysis that did not, so a host shows the stop rather than read the missing problems as none. The stop never
  follows from a message: a script that is valid but for an unknown name reaches the composition.

## Reference data

`IrisScriptReference` holds the facts that a Script Catalog, a hover or a completion list shows. Each fact has one
source:

| Facts | Source |
| --- | --- |
| Constants with their remarks, enemy damages, keyboard scancodes, variable placeholders | `scripter_constants.txt`, the file the compile reads, through the compiler's section reader and constants parser |
| Sections, commands with their syntax and help text, help topics | `ReferenceData/commands.json`, the base that documents TR4, and an overlay for each other dialect, `commands-overlay.trng.json` and `commands-overlay.tr5.json` |
| OCB settings | `ReferenceData/ocbs.json` |
| Sound effects of the stock sound map | `ReferenceData/sounds.json` |
| Moveable slots and static objects of the stock TRLE `Objects.h`, as the compiler's catalog reads it | `ReferenceData/default-slots.json` |
| Categories and columns of the Script Catalog | `ReferenceData/catalogs.json` |

- No dataset repeats a fact of the constants file, so a constant reads the value a compile gives it, and an NG
  command takes its signature from the file alone.
- A constant's remark is the text after its `;`, each `>` read as a line break and the spaces that end a line dropped.
- The datasets keep the wording of the help as the help writes it. A wording fix is a data change of its own.
- The docs of a dialect are the base merged with its overlay, as the compiler's catalog is the base table with a delta.
  A command that several dialects share is written once, in the base. An overlay holds only what its dialect adds, removes or says
  differently.
- The TRNG overlay adds the NG commands, the directives and `[ExtraNG]`, and removes `Weather=`.
- The TR5 overlay adds its commands, removes `LoadCamera=` and `Train=`, and gives `Key=` and `Puzzle=` the range 1-8 and `Cut=` the
  range 0-44. An overlay entry that names a base command states the fields that differ and leaves the others to the base entry.
  Within a field it changes the part that differs: a syntax replaces the base syntax of its section alone, a subcommand the base
  subcommand of its name alone, and a parameter that carries `at` the base parameter at that index alone. So the TR5 `Cut=` entry
  states its `[Level]` syntax and leaves the extension syntaxes to the base, and its `Key=` entry states the text and the one label that differs.
- `IrisScriptReference.Load` takes the dialect, which has no default and which `IrisScriptEnvironment.Load` takes from the options.
  `IrisScriptReference.Dialect` tells which docs it holds, and `IrisScriptLanguageService.GetCommands` rejects a reference of another
  dialect than the service reads, because the docs of the wrong dialect would drop a command of this one from the completion.
- The assembly embeds the datasets, so a host needs no data folder. Each dataset names its JSON Schema in `$schema`,
  under `ReferenceData/schemas`, for a tool that edits it.
- A constants file that does not exist, which includes a device name such as `CON`, leaves its facts empty, and
  `IrisScriptReference.Diagnostics` holds the compiler's error, `Constants file was not found: <path>`. A file that
  cannot be read does the same with an error that keeps its exception.

### Script Catalog

`GetCatalogs` fills the categories of `catalogs.json` in their order. A category declares its columns, each with a
stable identity, an English header, a kind and a hiding priority, the column a copy takes, and whether its rows
carry help texts.

- The mnemonic constants list the constants file's constants, then the plugin constants.
- The slot and static categories list the project's `Objects.h`, or the stock one when the project has none. The compiler
  has no stock list of its own and resolves no slot name without an `Objects.h`, so the fallback is the compiler's
  reading of `IrisScript.Tests/Fixtures/Stock/Objects.h`, which `ReferenceDatasetConsistencyTests` compares with
  the dataset, including the sentinels `NUMBER_OBJECTS` and `NUMBER_STATIC_OBJECTS` that a catalog of a project lists too.
- The command lists name a section in brackets and a command with its `=`, as the WinForms studio did.

## Grammar

`IrisScriptGrammar` gives the TextMate grammar and the language configuration that an editor colors and edits a
document with before the semantic tokens arrive, and that a Visual Studio Code extension ships. The grammar is
generic, so it never lists a command and cannot drift from the constants file:

| Text | Scope |
| --- | --- |
| A comment, from the first `;`, or from a `//` in a line without one | `comment.line.semicolon.irisscript`, `comment.line.double-slash.irisscript` |
| A bracketed header | `entity.name.tag.section.irisscript` |
| `#DEFINE`, `#FIRST_ID`, `#INCLUDE` | `keyword.control.directive.irisscript` |
| Any name before an `=`, and the `=` | `support.function.command.irisscript`, `keyword.operator.assignment.irisscript` |
| Any UPPER_SNAKE name | `constant.language.mnemonic.irisscript` |
| A `$` number | `constant.numeric.hex.irisscript` |

- The grammar names no file type, so it never claims every `.txt` file. The host applies it to `Script.txt` and the
  include files of a project, which `IrisScriptProjectFiles.KindOf` tells.
- It fits scripts. A language file, where a `;` starts a comment only at the start of a line, takes its colors from the
  syntax model, and the grammar would color the rest of a string such as `Hello; world` as a comment.
- `IrisScriptGrammarTests` checks the patterns with the .NET regular expression engine, which is not Oniguruma, the
  engine of Visual Studio Code and TextMateSharp. The patterns keep to the syntax that both read, and a host that
  embeds the grammar checks it with its own engine.

## Public surface

The types below are the whole public surface, all in `IrisScript.LanguageService`.
`LanguageServiceArchitectureTests` holds the same list, and `LanguageServiceGuideTests` fails when the list and this
table differ.

| Area | Public types |
| --- | --- |
| Service | `IrisScriptLanguageService`, `IrisScriptEnvironment`, `IrisScriptEnvironmentCache`, `IrisScriptGrammar` |
| Project | `IrisScriptProjectFiles`, `IrisScriptInclude` |
| Diagnostics | `IrisScriptAnalysis` |
| Syntax | `IrisScriptDocument`, `IrisScriptDocumentKind`, `ScriptPosition`, `ScriptRange`, `ScriptSectionKind`, `SyntaxArgument`, `SyntaxLine`, `SyntaxLineKind`, `SyntaxSection`, `SyntaxToken`, `SyntaxTokenKind` |
| Features | `IrisScriptSymbol`, `IrisScriptSymbolKind`, `IrisScriptFoldingRange`, `IrisScriptFoldingKind`, `IrisScriptDocumentLink`, `IrisScriptSemanticToken`, `IrisScriptSemanticTokenLegend`, `IrisScriptTokenType`, `IrisScriptTokenModifiers` |
| Reference | `IrisScriptReference`, `ReferenceCommand`, `ReferenceCommandKind`, `ReferenceSyntax`, `ReferenceParameter`, `ReferenceSubcommand`, `ReferenceSection`, `ReferenceTopic`, `ReferenceConstant`, `ReferencePluginConstant`, `EnemyDamage`, `EnemyDamageArgument`, `ReferenceScancode`, `ReferencePlaceholder`, `ReferenceOcb`, `ReferenceSound`, `ReferenceSlot` |
| Catalog | `ReferenceCatalog`, `ReferenceCatalogColumn`, `ReferenceCatalogColumnKind`, `ReferenceCatalogRow` |

## Rules

| Rule | Kept by |
| --- | --- |
| The service reads only the core internals that its list names: read-only tables, pure readers and the sink they report to, including nested types | `LanguageServiceArchitectureTests.CompilerInternals_ThatTheServiceNames_AreTheListedOnes` |
| The service calls only the internal members of the core's public types that its second list names, the overlay's file reads of `VirtualFileSystem` and the replay of the project environment | `LanguageServiceArchitectureTests.InternalMembersOfPublicCompilerTypes_ThatTheServiceNames_AreTheListedOnes` |
| The compiler never references the service | `LanguageServiceArchitectureTests.Compiler_NeverReferencesTheLanguageService` |
| The service references the core and never the compiler, so the pipeline and the hosting are out of its reach, and the core references no project and no package | `LanguageServiceArchitectureTests.Service_NeverReferencesTheCompiler`, `ArchitectureTests.Core_ReferencesNoProjectAndNoPackage` |
| The service takes no package reference, so a host that builds the core builds the service | `LanguageServiceArchitectureTests.ProjectFile_HoldsNoPackageReference` |
| An internal type declares the namespace of its folder, and a public one the root | `LanguageServiceArchitectureTests.Sources_DeclareTheirFolderNamespace_OrTheRootForAPublicType` |
| Each dataset keeps its schema, and a schema holds no keyword that the test validator does not check, in any subschema | `ReferenceDatasetSchemaTests`, `JsonSchemaSubsetTests` |
| The commands of the datasets agree with the compiler's tables and the constants file | `ReferenceDatasetConsistencyTests` |
| Each dialect's documentation holds one entry for each classic command of its catalog, in each section, and none for a command the dialect lacks | `CommandDocsPerDialectTests` |
| The logical lines of every script file of the fixture workspaces, and of a script of the comment shapes `//` before `;`, `;` before `//` and a trailing `//`, equal the compiler's command lines: the command, the arguments with their whitespace collapsed, the include and define lines and the first physical line of each, so a service that reads a comment as text differs | `IrisScriptSyntaxOracleTests` |
| The sections and the argument ranges of every script file of the fixture workspaces equal the compiler's: the header lines with their kinds, and the line, column and length that `ScriptCommandLine.ArgumentLocation` gives each argument | `IrisScriptSyntaxOracleTests` |
| The service writes no rule that the syntax kernel owns: no directive, header or end mark as a literal outside `Kernel/Syntax`, and none of the types that the kernel replaced. Each parser asks the kernel for its rules, and the environment loader alone reads the project inputs | `SyntaxKernelGuardTests` |
| The service reads a line, a directive, a section header, an `[ExtraNG]` entry, an include chain and a command whose whitespace is any Unicode whitespace as the compiler reads it | `SyntaxKernelConsistencyTests` |
| The files that `IrisScriptProjectFiles` finds, the script with its includes and the language files, equal the files the compiler reads and the ones its `[Language]` section lists, on every fixture workspace, and `KindOf` names each one's grammar | `IrisScriptProjectFilesOracleTests` |

A change to the core that the service needs, such as a new internal it reads, adds the type to the list of the
architecture test and passes the parity tests and `Run-Parity.ps1` like any compiler change. A type of the service
that needs the pipeline or the hosting, such as a result type of the compiler, does not belong in the service: it takes
the data it reads, as `IrisScriptAnalysis.From` takes the diagnostics and the `ReachedComposition` flag.

## Dataset tests

`ReferenceDatasetConsistencyTests` reports each mismatch it finds rather than resolving it:

- Every NG command of the constants file has an NG entry in `commands-overlay.trng.json`, and every NG entry has a definition.
- Each syntax of an NG command takes one parameter for each typed argument of its definition, and an array parameter
  stands exactly where the definition takes an array, which is last.
- Every classic command of the compiler's catalog for a dialect has a classic entry in the merged docs of the dialect.
  Every classic entry has a catalog command of that dialect, so a command the catalog gains fails the test whether or not the docs
  list it.
- An entry names a section only where the catalog has the command, and each `[Level]`, `[Options]`, `[Language]` and extension command
  of the catalog has a syntax in its section.
- The NG and directive entries exist in the docs of a dialect that has their features alone.
- No overlay entry repeats a field of the base entry unchanged, and an overlay names no command that its dialect lacks.
- The `[Options]` entries of the TRNG dataset are the commands the compiler's `[Options]` builder accepts, which a test runs.
- The dataset names one section for each NG command, the one the help names: `[Options]` when its definition is
  Options-only, `[Title]` when the compiler's command policies make it Title-only, and `[Level]` otherwise. The compiler
  takes such a general command in `[Level]` and in `[Title]`, so the dataset's section is a convention and not the
  compiler's rule. The test holds each entry to the convention and each section to one the compiler accepts, and a
  consumer that needs every section of an NG command reads the compiler's definition.
- The script sections of the dataset are the headers of `ScriptSectionHeaders`, the language sections are its language
  headers, which the language parser and the service read, and the directives are the ones of `ScriptDirectives`.
- Every flag prefix of a parameter names a constant, except the prefixes the test lists, which the help names and the
  constants file defines no constant of.
- Every form of `Customize=` and `Parameters=` names a constant, and every parameter label stands in its syntax line
  in order.
- `ReferenceCatalogTests` checks that the rows of each category fill exactly the columns `catalogs.json` declares.
- `DefaultSlots_AreWhatTheCompilerReadsFromTheStockObjectsH` holds the slot and static fallback to the compiler's reading
  of the stock `Objects.h`.

## Decisions

The owner settled these questions of stage A on 2026-11-22, and each is a rule from then on:

1. The diagnostic codes are frozen as of the merge to `develop`. From then on, add new codes only and never renumber.
2. The slot and static catalogs show the project's `Objects.h`, and fall back to the compiler's stock list.
3. `FMV=` and the seven classic commands without help text, `Cut`, `File`, `Layer2`, `NoLevel`, `Pulse`, `Security`
   and `StarField`, stay, because the compiler accepts them. Whether any of them does nothing in `script.exe` is a fact
   the owner has yet to give, and a test pins the list until then.
4. `TRUE` and `FALSE` are not in the mnemonic list, because the compiler and the constants file define neither. This is
   a visible change in the Script Catalog from the TombIDE list.
5. The datasets keep their oddities as written, and tests pin them.
6. The newer help text of the VB6 sources, the OCB entries, `CombineItems=` and 28 constant descriptions, is a separate
   data change after release 1.
