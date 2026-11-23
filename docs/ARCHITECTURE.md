# Architecture

The library is a stack of layers, one folder each, in two projects, and a source file may reference only the layers
the rule table below allows, which `ArchitectureTests` checks on every run of the suite. The `IrisScriptCompiler`
facade runs each call as one compilation run: an analysis reads and compiles the script folder and composes
every output in memory, and a compile adds the publication, the only step that writes a file.

A host can pass `IrisScriptCompiler.Analyze` an overlay: the in-memory text of the files an editor has not saved,
which `VirtualFileSystem` holds and every read prefers to the file on disk.

## Projects

The layers sit in two projects, so the build and the architecture tests can verify that the language service never reaches the code that
composes and publishes the outputs:

| Project | Layers | References |
| --- | --- | --- |
| `IrisScript.Core` | Kernel, Model, Plugins, Language, Constants, NG, Script, Project | Nothing of the library |
| `IrisScript.Compiler` | Pipeline, Hosting | `IrisScript.Core` |

`IrisScript.LanguageService` references the core alone, and the console host references the compiler, which
brings the core:

```text
IrisScript.Cli ----> IrisScript.Compiler ----> IrisScript.Core
                                                    ^
IrisScript.LanguageService -------------------------+
```

A project folder holds the layer folders below, so `Kernel/` is `IrisScript.Core/Kernel/`. Namespaces follow the
folders and not the projects, so a type keeps its namespace when it moves between projects. The core grants
`InternalsVisibleTo` to the compiler, which runs its layers, to the language service, which reads the tables that
[its guide](LANGUAGE-SERVICE.md#rules) lists, and to the test assembly. The compiler grants the tests alone, so the
language service cannot reach the pipeline even through an internal member.

## Layers

| Layer | Folder | Holds | May reference |
| --- | --- | --- | --- |
| Kernel | `Kernel/` | The run state, the diagnostics and the log, the options and the overlay, the syntax kernel, and the shared helpers: text, paths, numeric literals, the Windows-1252 codec, the NG payload words, the VB6 random generator and the VB6 cipher | Nothing outside the Kernel |
| Model | `Model/` | The data the formats hand on: the script as the parser collects it (`ParsedScript`, `NgLine`), the script model that pairs it with its NG compile, whose classic lines stay unencoded (`ScriptModel`, `NgScriptModel`), the language data, and `StringReferenceResolver` | Kernel |
| Plugins | `Plugins/` | Plugin discovery, and `PluginRegistry`: the plugin scripts, the `Plugin=` lines and the translation of exported-trigger plugin IDs, with `PluginDefineRegistry`, the positional `@plugin` define registry | Kernel, Model |
| Language | `Language/` | The language file parser, the escape codec of its strings and the `.dat` encoder | Kernel, Model |
| Constants | `Constants/` | The grammar of the constants file and the plugin scripts, `Objects.h`, the constant catalog and resolver, the `#DEFINE` scan and the numeric evaluator | Kernel, Model, Plugins |
| NG | `Ng/` | The NG command definitions and policies, the NG compile of the collected NG lines, and the NG header encoder with its section encoders and verifier | Kernel, Model, Constants, Plugins |
| Script | `Script/` | The script reader and parser with its section builders, the classic command catalog and encoder, the section compiler, the classic `Script.dat` payload encoder and `ScriptDatLanguageNameReader`, which lists the language names of an existing `Script.dat` for the publication's stale-file cleanup | Kernel, Model, Constants |
| Project | `Project/` | The project environment (`ProjectEnvironment`) and its loader, which read the constants file, `Objects.h` and the plugin scripts once, and the stamp that tells whether they changed | Kernel, Model, Plugins, Constants, NG |
| Pipeline | `Pipeline/` | The facade, the analysis with its language set (`LanguageSet`), the composition of the outputs and their publication, with the set of stale language files (`StaleLanguageFiles`) | Kernel, Model, Plugins, Language, Constants, NG, Script, Project |
| Hosting | `Hosting/` | `CompilationHost`, the diagnostics host of an editor, and its contract | Kernel, Pipeline, Project |

The Script and NG layers never reference each other. The parser tells an NG line by a set of NG command names
it receives, and `ScriptDatComposer` in Pipeline joins the classic payload and the NG header. Each edge to
Plugins runs one way:

- Constants references Plugins because `ConstantCatalog` builds the plugin constants from the plugin scripts,
  and `ConstantResolver` gives a plugin constant the ID of its plugin's `Plugin=` line.
- NG references Plugins because `NgScriptCompiler` applies each `#DEFINE @plugin` line to the plugin
  registry's defines, and `NgTriggerGroupResolver` translates the plugin IDs of exported triggers through them.
  `NgParser` also passes over a `Plugin=` line whose ID the registry rejected.

The Kernel's folders follow a table of their own, so no cycle forms inside the leaf layer:

| Kernel folder | May reference |
| --- | --- |
| `Kernel/Text` | No other Kernel folder |
| `Kernel/Numerics` | No other Kernel folder |
| `Kernel/Diagnostics` | No other Kernel folder |
| `Kernel/Infrastructure` | `Kernel/Diagnostics`, `Kernel/Text` |
| `Kernel/Syntax` | `Kernel/Infrastructure`, `Kernel/Runtime`, `Kernel/Text` |
| `Kernel/Runtime` | `Kernel/Diagnostics`, `Kernel/Infrastructure`, `Kernel/Numerics`, `Kernel/Text` |

## Dialects

`IrisScriptCompilerOptions.Dialect` selects what a compile takes, and the facade turns it into a `DialectProfile`
that the `CompilationRun` carries. The profile is the one place that tells the dialects apart:

- `DialectFeature` flags list the features above the classic commands that a dialect takes: the NG commands,
  `Plugin=`, `ImportFile=`, the directives, `[ExtraNG]` and the NG Center language switch.
- `ClassicRules` name the command table of a dialect and the layout and limits of the files that its engine loads. They hold no
  reading: every dialect reads a line as TRNG does.
- `DialectGate` reports a feature that a dialect leaves out in one wording.
- The analysis picks its NG stage from the profile, so a dialect without NG runs `NoNgStage` and no step branches on
  the dialect.
- `ClassicCommandCatalog` holds the base table, which is that of TR4, and a delta for each dialect, so a dialect that differs
  by its commands needs a table entry. TR5 is TR4 with its delta, and TRNG is TR4 with the NG layer and without `Weather=`.
- The table holds every classic command, those of `[Level]`, `[Title]`, `[Options]`, `[Language]` and the extension sections,
  each with the sections that take it. It alone says which command exists in which dialect and section, while the constants
  file gives the NG commands and the dialect features give the directives.

The classic layers never reference the NG layer, and the TR4 dialect reads no NG input: no constants file, no
`Objects.h` and no plugin, and its expressions name no constant. [The TR4 page](TR4-DIALECT.md) says how a script reads, and where TR4 reads another way than `script.exe`.

The one exception is the error for a command that no table of the section lists: the analysis then loads the project environment
once, lazily, so that the error can tell an NG command that TRNG takes in the section from a mistyped name.

The classic compiler stays in the core project, beside the NG layer, because the edge table above already keeps it apart:
Script references Kernel, Model and Constants and never Ng, and `ArchitectureTests` fails on a reference that breaks it.

The classic layers do share some code with the NG layer:

- Script references Constants, which holds the expression reader beside the constants and `Objects.h` catalogs.
- Constants references Plugins.
- The Model records that carry the collected NG lines and import files stay in the classic parse,
  and the parser hands them to the NG stage unread.

The no-NG stage gives a classic compile an expression reader that resolves no name, but the types stay in one project.
A project of its own would first move the expression reader to `Kernel/Numerics` and put those records behind an extension
point that the NG layer fills. The decision does not depend on these edges, because the build already checks the boundary.
A dialect that adds a layer, such as a later extension of NG, adds a stage and a feature flag,
and a dialect that differs by commands adds a catalog entry.

## How the rules are enforced

A file's layer is the first folder of its path under its project, `IrisScript.Core/` or `IrisScript.Compiler/`, and every `IrisScript.`
namespace its text names counts as a reference, in an XML doc cref or a comment too. A type of the root
namespace is visible to every file without a `using`, so the name of such a type counts as a reference to the
layer whose folder holds it. `ArchitectureTests` fails when:

1. a source file lives outside the layer folders or outside the project of its layer, or declares a namespace other
   than its folder's, or other than the root for a public type outside `Hosting/`
   ([Public surface](#public-surface) and `LibrarySources_LiveInKnownLayers_WithMatchingNamespaces`);
2. a file names a namespace outside the layer map,
   or a layer its own may not reference (`LibraryReferences_RespectTheLayerEdgeTable`);
3. a Kernel file lives outside the Kernel folders,
   or names a Kernel folder its own may not reference (`KernelReferences_RespectTheKernelEdgeTable`);
4. either table holds a cycle (`AllowedEdges_FormAnAcyclicGraph`);
5. a file of the publication stage, `OutputPublisher`, `OutputStaging` or `IrisScriptCompiler`, names `PathResolver`
   other than as `PathResolver.Uncached` ([Run state](#run-state)
   and `PublicationStage_NamesPathResolverOnlyAsUncached`);
6. the core references another project or takes a package, the compiler references more than the core, or the
   language service references more than the core, in the assembly or in its project file, which the tests read as XML
   (`Core_ReferencesNoProjectAndNoPackage`,
   `Compiler_ReferencesTheCore_AndTheServiceReferencesTheCoreAlone` and `Service_NeverReferencesTheCompiler`);
7. an `InternalsVisibleTo` grant differs from the one the [Projects](#projects) section states
   (`InternalsVisibleTo_GrantsOnlyTheAssembliesThatReadTheInternals`).

For example, a `using IrisScript.Script;` in `Ng/NgParser.cs` fails the second check on Windows with
`Ng\NgParser.cs: NG must not reference Script ('IrisScript.Script').` A `global using` of a library
namespace would reach every file while the scan counts it against the layer of one,
so the library declares none.

`ArchitectureGuideTests` reads the project table, the layer table, the Kernel table and the public surface table of this page.
It fails on each folder, edge or public type that the page states and the literals of `ArchitectureTests`
lack, and on each that they hold and the page lacks, so the two cannot differ.

A new layer folder takes an entry in `s_folderLayers`, `s_layerProjects` and `s_allowedEdges` of the test, a name in
the layer cell of its project in the project table and a row in the layer table, and a new Kernel folder takes an entry in `s_kernelEdges` and a row in the Kernel table.

## A compile, step by step

1. `ScriptAnalyzer` reports the findings of `IrisScriptCompilerOptions.Validate()` as the run's first diagnostics,
   and an error among them stops the run. It then stops the run when the script folder holds no `Script.txt`.
2. A dialect with NG takes its project environment ([The project environment](#the-project-environment)). That is the
   one a host handed in, while `ProjectEnvironment.IsCurrent` holds, and otherwise one that the loader reads for this run.
3. The analysis builds the NG stage (`NgStage`, an `INgStage`; a dialect without NG gets `NoNgStage`). The stage replays the
   read of the constants file, warns about the language `.dat` files in the script folder, and replays the parse of the NG
   command definitions.
4. The stage replays the load of `Objects.h` and of the plugin scripts, and the build of the constant catalog.
   It builds the `PluginRegistry`, the `ConstantResolver` and the `ExpressionEvaluator`, each once per run.
   The analysis is therefore the composition root: every parser receives its collaborators through its constructor.
5. `ScriptParser.ReadSource` reads `Script.txt` with includes and continuations, normalizes and splits
   each command line once, and collects the `Plugin=` lines of every file. The registry records them before
   the parse reads a number, so a plugin constant finds its plugin wherever the line stands, and Script holds
   no reference to Plugins.
6. `ScriptParser.Parse` records every file's `#DEFINE` values, then collects the sections into a
   `ParsedScript` through its section builders. It tells a classic command by `ClassicCommandCatalog` and an
   NG command by the NG command names, without regard to case. It fails on any other command where it
   stands, and compiles nothing.
7. `LanguageSet` parses the first language once, through the overlay, and the NG stage then compiles the
   collected NG lines against it through `NgScriptCompiler`, so a string argument resolves whatever section the `[Language]` section
   follows. The `ScriptModel` pairs the result with the parsed script, whose classic lines stay unencoded.
8. `LanguageSet` chooses the main language, parses the other languages and checks them against the first.
9. `OutputComposer` composes `Script.dat` in memory through `ScriptDatComposer`, which compiles the classic
   sections through `ClassicSectionCompiler`, encodes the classic payload and, through the NG stage, the NG header,
   and applies the header scramble the script asks for.
10. It checks the `IF_CRYPTIC` images without changing them, and encodes every language `.dat`, of which it
    keeps the main language's. Because the analysis composes every output, it reports every error a compile
    reports but a failure to write a file.
11. `Compile` runs the analysis and, when it succeeds, publishes in the same run. `OutputPublisher` encrypts
    the images through `ImageEncryptor` and moves every output into place through `OutputStaging`;
    [PD-23](differences/imports-images-and-publication.md#pd-23-publishing-the-outputs) gives the order of the
    moves, the restore after a failed move and the cleanup of the stale files.

## Trusted input

A script and the files it names are trusted input. A path in a script may be absolute or a network path,
and the compiler reads what it names;
[Absolute paths](differences/includes-and-paths.md#absolute-paths) says how each system reads a root.
[PD-94](differences/includes-and-paths.md#pd-94-input-limits) gives the input limits, which guard against runaway
input.

## Run state

The facade builds a `CompilationRun` for each call and keeps none, so overlapping analyses never share
defines, diagnostics or log lines. A compile uses one run for its analysis and its publication, so the
publication knows the files the analysis read.

| `CompilationRun` member | Holds |
| --- | --- |
| `Diagnostics`, a `DiagnosticSink` | The run's errors, warnings and hints, each with its `DiagnosticIds` code; an error or a warning writes its line to the log, a hint writes none, and an error fails the run |
| `Logger`, a `CompilerLog` | The log text, handed line by line to `IrisScriptCompiler.LogEntryProduced` |
| `Defines`, a `DefineRegistry` | The `#DEFINE` values, each visible only in the file that declares it, keyed on the file's full path (PD-85 in [the parity log](PARITY-DECISIONS.md)) |
| `PathResolver` | The folder listings and the names the analysis resolves, each kept for the rest of the run, which is safe because the analysis writes no file. Publication resolves through `PathResolver.Uncached` instead, which `ArchitectureTests` enforces for the files of the publication stage |
| `RecordFileRead`, `WasFileRead` | The files the run read, which the stale-file cleanup never deletes |

## The syntax kernel

`Kernel/Syntax` holds the rules that say how a line of a script, an include or a language file reads. The compiler's parser
keeps its control flow, its VB6 quirks and its diagnostics on top of the kernel, so the bytes and the order of its errors
stay as they were. The language service's parser keeps its error-tolerant tree on top of the same kernel. The two parsers
are not one parser, and neither writes a rule that the kernel owns.

`SyntaxKernelGuardTests` fails on a directive, a header or the end mark written outside the folder, and
`IrisScriptSyntaxOracleTests` holds the service's lines, sections and argument spans to the compiler's.

| Rule | Owner |
| --- | --- |
| Where a line ends, with no line after a final terminator | `SourceLines` |
| Where a comment starts, the normal form of a line, what a blank is, the `>` that continues a line and a `#DEFINE` split | `ScriptLineText` |
| The three directives, the word a line opens with and a word that only starts like a directive | `ScriptDirectives`, `ScriptDirective` |
| The headers of a script and of a language file, and the one enum of the sections | `ScriptSectionHeaders`, `ScriptSectionType` |
| A command's name, with a space before its `=` accepted, its arguments split at every comma, and the raw text of `Name=` and `Legend=` | `ScriptLineLexer` |
| The name of an `#INCLUDE` as the compiler opens it, its limits and the two places it opens | `IncludeName`, `IncludeLimits`, `IncludeLocator` |
| A language-file line: the end mark, a skipped line, an `[ExtraNG]` entry with spaces trimmed alone, and where a tag ends | `LanguageFileLines` |
| The Ctrl-Z that ends a file, which the compiler and the project walk of the service cut at | `EndOfFileMark` |
| A blank or an invalid path | `PathUtilities.FullPathOrNull` |

The compiler reads a normalized line and asks the kernel for strings. The service reads the text an editor holds and asks
for positions, so a position in a diagnostic and a range of the service come from the same split. Where the two differ on
purpose, the service tolerates what the compiler fails on: a header with spaces around it, and a `>` after a `//`.

## The project environment

`ProjectEnvironment`, in the `Project` layer, holds what a project gives besides its scripts: the constants file, the NG
command definitions in it, `Objects.h` and the plugin scripts. `ProjectEnvironmentLoader` reads them once, as the dialect
profile says. A dialect with the NG commands reads the constants file and `Objects.h`, which is the file of the engine folder or,
when it has none, the `DefaultObjectsHeaderPath` of the options, and a dialect with plugins reads the plugin folder. A dialect without NG reads the constants file alone, which ships beside the application when the options
name none, so an editor tells the NG commands apart.

Each step writes to a `FindingJournal` of its own, which records the log lines and the diagnostics in the order they came, and a
run replays a step into its own log and sink. A compile replays the steps in the order it always reported them, so
loading once changes no result, and the language service replays them in its own order. `IrisScriptEnvironment`
loads one and keeps it, with its stamp, in `IrisScriptEnvironmentCache`.

A host hands that environment to `IrisScriptCompiler.Analyze(options, overlay, environment)`. The analysis checks
`ProjectEnvironment.IsCurrent` and loads its own environment when an input changed, so a stale environment never changes a result.
`ProjectEnvironmentTests` compares the analysis with an environment to the analysis without one in fourteen scenarios of the
inputs. A plain compile loads its own environment through the run's resolver and takes no stamp.

## Single owners

Each concern below has one owner, so the parts that share it cannot disagree.

| Concern | Owner | Consequence |
| --- | --- | --- |
| Windows-1252, the code page VB6 reads and writes | `Vb6Ansi`, and for the console host's own `-Log` file the encoder in `CliLogFile` | Every output string is encoded through `Vb6Ansi`, and a `\xNN` escape decodes through its byte table. The library keeps `Vb6Ansi` internal, and the host writes only its own log, so the host gets the code page from the framework |
| Section headers of a script and of a language file | `ScriptSectionHeaders`, keyed by `ScriptSectionType` | The parser, the `Script.dat` encoder, `LevelSectionBuilder`, the language parser and the language service read one table and one enum, so reordering the enum cannot break a lookup, and a header has one spelling and one case rule. The service's public `ScriptSectionKind` maps from the enum in `ScriptSectionKinds`, the one place that names both |
| How a line reads | The syntax kernel, `Kernel/Syntax` ([The syntax kernel](#the-syntax-kernel)) | Both parsers take the lines, the comment, the directives, the command, the include name and the lines of a language file from one set of rules |
| The inputs of a project | `ProjectEnvironmentLoader` | The constants file, the NG command definitions, `Objects.h` and the plugin scripts are read once for a compile and for the language service, with what the dialect profile takes ([The project environment](#the-project-environment)) |
| Text inputs | `TextInputReader`, over `VirtualFileSystem.ReadAllText`, and `SourceLines`, which the language service splits with too | Every text input, `@file` texts included, is read through the overlay and decoded by its byte-order mark ([PD-27](differences/text-and-its-encoding.md#pd-27-text-files-with-a-byte-order-mark)). `TextInputReader` warns about the encoding note at the file, and each reader keeps its own reaction to a failed read. A host's unsaved text splits into the lines of the saved file |
| Path casing | `PathResolver` | Every path the compiler opens resolves to its on-disk casing, and a backslash in a path the script names separates folders on every system ([PD-29](differences/includes-and-paths.md#pd-29-path-casing)). On Windows an existing entry is read by name, so a crowded folder above the engine folder is never listed. A missing name, or an inexact spelling in a case-sensitive folder, still lists its folder. The run's `PathResolver` keeps each listing and each answer ([run state](#run-state)), and the option helpers also list afresh through `PathResolver.Uncached` |
| Numeric literals | `NumericLiteral` | A literal reads one way in a script, a language file, the constants file and a plugin script, and one that VB6 reads differently fails ([PD-51](differences/numbers-names-and-arguments.md#pd-51-numbers-that-read-wrong)) |
| Numeric expressions | `ExpressionEvaluator` | Every numeric argument and setting of a script evaluates by one grammar of literals and names joined by `+` and `-`, and classic and NG fields take one width check |
| Classic commands | `ClassicCommandCatalog`, with a `ClassicCommandInfo` per command and section | The parser's classification in every section, the encoder's handler and layout, the canonical spelling and name constants, the sort key, the repeat check, the suggestions for a wrong name and the language service's idea of which command exists read one table |
| NG command rules beyond the constants file | `NgCommandPolicies` | The duplicate rule, the `[Title]`-only rule, the word form and the array groups of a command come from one table |
| A layout size that Script and NG both write or check | The lowest layer both reach, such as `NgImportFile` and `ParsedScript` in Model | The import name field and the extension slot count are each defined once, because Script and NG may not reference each other |
| NG payload words | `NgWords` | Every encoder of the NG payload packs dwords, bytes, text, section counts and chunks the same way, and the NG header and the ExtraNG header of a language `.dat` share its framing |
| String references | `StringReferenceResolver` | Classic and NG commands share this resolver for an `&HEX` or text reference against the first language ([PD-92](differences/numbers-names-and-arguments.md#pd-92-a-binary-string-reference)), and it rejects `!NNN` in a classic command ([PD-11](PARITY-DECISIONS.md)) |
| The `Script.dat` header scramble and the image encryption | `LegacyCipher` | Both transforms change a buffer in memory and touch no file |

## Public surface

The types below are the library's whole public surface, whichever of its two assemblies holds them: the core holds
the options, the overlay and the diagnostics types, with the language, script and NG layers behind them as internals, and the compiler holds the facade, the results and the hosting.
`ArchitectureTests` holds the same list and fails when
a public type is added or removed without an edit to it, and `ArchitectureGuideTests` fails when the list and
this table differ. Every other type is `internal`, and through `InternalsVisibleTo` the test assembly sees the
internals, and the language service sees the read-only tables, and the few internal members of `VirtualFileSystem`, that
[its guide](LANGUAGE-SERVICE.md#rules) lists.

A public type declares the root namespace, whichever layer folder holds it,
so an embedder that compiles a script imports `IrisScript` alone.
The editor host keeps the namespace of its folder, `IrisScript.Hosting`,
which an editor imports beside the root.

| Area | Namespace | Public types |
| --- | --- | --- |
| Compile entry points | `IrisScript` | `IrisScriptCompiler`, `AnalysisResult`, `CompileResult`, `IrisScriptCompilerOptions`, `IrisScriptDialect`, `MainLanguageSelector`, `ProjectEnvironment`, `VirtualFileSystem` |
| Diagnostics and logging | `IrisScript` | `CompilerDiagnostic`, `DiagnosticIds`, `DiagnosticSeverity`, `LogEntry`, `LogEntryProducedEventArgs`, `LogSeverity` |
| Editor hosting | `IrisScript.Hosting` | `CompilationHost`, `IDiagnosticsProvider`, `DiagnosticsResult` |

- A result carries its success flag, its diagnostics, its log and the files it chose or published. An analysis, a
  compile and a diagnostics result also say through `ReachedComposition` whether the analysis ran on to the composition
  of the outputs, so a host tells an early stop from a complete analysis without reading the order of the messages.
  The parsed model and the composed outputs stay in internal members of `AnalysisResult`, which a compile
  publishes and the tests read.
- The XML docs of each public type own its contract, such as the thread a `LogEntryProduced` handler runs on,
  the `null` line of a diagnostic tied to no line,
  and the files `IrisScriptCompiler.Analyze` reads from its overlay.

## Language service

`IrisScript.LanguageService`, a project beside the library, gives an editor the IrisScript facts and
language features. It references `IrisScript.Core`, which never references it, and not the compiler, so it
sits outside the layers above and the compiler's pipeline and hosting are out of its reach. It builds its syntax tree and reads
its project inputs on the syntax kernel and the project environment of the core. [The language service guide](LANGUAGE-SERVICE.md) owns its rules and its surface.

## Hosts

- `CompilationHost` is the diagnostics host that an editor such as TombIDE embeds. It runs one analysis per
  request over the editor's unsaved buffers, with concise logging.
- A new request cancels the one in flight, which returns a canceled result unless its analysis already composed
  the outputs. Each result carries a rising generation number, so an editor drops a canceled result and any
  result older than the latest it has shown.
- The console host builds against the public surface alone and declares no public type. It takes the engine
  folder or NG Center's command line ([PD-91](differences/console-host.md#pd-91-ng-centers-command-line)),
  compiles, and prints each entry that `LogEntryProduced` streams. `--help` prints the help alone,
  `--version` prints the version alone, and a compile opens with the banner. The executable is `irisc`.
- `CliApplication` runs the command line and reports the compile. `InteractivePrompts` asks the folders of
  interactive mode, and `CliLogFile` writes the `-Log` file.
- The console host writes error lines, the line `Compilation failed` or `Compilation canceled` and the
  notice of the first Ctrl+C to standard error,
  and every other line, warnings and the log included, to standard output.
- The first Ctrl+C during a compile cancels the token that `IrisScriptCompiler.Compile` takes, which it checks until
  publication starts, so a publication that has started runs to its end and the engine folder keeps its last outputs.
- A second Ctrl+C ends the process at once, which can leave a publication half done. A Ctrl+C before a compile
  starts, such as at a prompt of interactive mode, ends the process at once too, as does one after the run ended,
  such as at the key prompt.
- `CliProcess` holds that handler and the last-resort handler of an unexpected fault, which prints its message and
  stack trace and exits with 1. `Program.cs` wires the console to `CliProcess` and `CliApplication`, and holds
  the wait for a key, which it skips when the input is redirected.
