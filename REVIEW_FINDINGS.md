# Review findings

This page records the review findings of changes made for TombIDE, and the fix status of each.
A section covers one review and carries its date. A finding keeps its number, so a later change can cite it.
[The style guide](STYLEGUIDE.md#living-documentation) exempts this page from its ban on review IDs and history.

Severity is *should-fix* for a defect that changes behavior or leaves a gate without effect, and *nit* for a
defect in a comment, a test or a page.

## 2026-11-22: commits 96dac79 and 412c795

Commit 96dac79 fixes the drift between the code and Stanza, and 412c795 reads the casing of an existing name on
Windows without a listing, so a crowded ancestor folder slows no lookup of an existing name.

| Id | Severity | Summary | Status |
| --- | --- | --- | --- |
| 1 | should-fix | The `ZA` pins of `.editorconfig` kept the numbering that Stanza retired, so most of them named no rule or another one, and both clause rules ran together. | Fixed in 462e5bb, which pins each current rule under its family. 2f05236 adds a guard that compares the pins with the rules of the Stanza checkout. |
| 2 | should-fix | A listed folder made the cached resolver answer by the listing, and an unlisted one by the entry probe, so two Greek sigmas resolved by the order of lookups. | Fixed in e16d681. A successful probe answers whatever was listed. |
| 3 | should-fix | The cached resolver paid one directory read for each segment of each call, and it stopped reading one snapshot. | Fixed in e16d681. The cached resolver remembers each (folder, name) answer, and the remarks state the snapshot. |
| 4 | nit | The docs said no folder is listed, but a missing name, an inexact spelling in a case-sensitive folder and a path past `MAX_PATH` still listed. | Fixed in e16d681. The docs name the two cases that list, and the probe reads a long path through the `\\?\` prefix. |
| 5 | nit | The `ResolveEntry` summary still said it lists the folder. | Fixed in e16d681. |
| 6 | nit | No test reached the second-match branch of the probe on local NTFS. | Fixed in e16d681. `AcceptsMatch` is a seam that the tests drive, and the case-sensitive test says what it pins. |
| 7 | nit | `SetLastError` was set and never read. | Fixed in e16d681. The attribute is gone, and the probe does not read the error. |
| 8 | nit | The crowded-folder tests compared paths in the casing of the test output folder. | Fixed in e16d681. `TempRoot` holds the casing on disk, and the tests compare the path below the drive, which the resolver keeps as written. |
| 9 | nit | A timing ratio pinned that the probe does not list, which depends on the speed of the file system. | Fixed in e16d681. A private uncached resolver counts its listings, and the test asserts 0. |
| 10 | nit | The short-name test ignored a failed `GetShortPathName` and passed for the wrong reason. | Fixed in e16d681. A failure is inconclusive, and the test proves the alias opens the file. |
| 11 | nit | The equality test compared only the two uncached resolvers and lacked several kinds of path. | Fixed in e16d681. It compares the cached resolver, fresh and after listing, and adds a prefix and a trailing dot. Tests of their own run the same check on a long path, a junction and a network path, and on the sigma pair. |
| 12 | nit | Two listing rows of the whitespace test and one `ListingCount` assertion were redundant. | Fixed in e16d681. The rows and the duplicate test are gone. |

The same commit makes the class initializer of the crowded-folder tests return where its tests are skipped,
so a platform without the probe does not create the crowd.

### Pins left off

These Stanza rules were off in `.editorconfig`, each with a comment that gave the reason, until the fourth review
below pinned them at the severity of the Stanza checkout:

- `ZA0052`, `ZA0053`, `ZA0055` and `ZA0056` remove blank lines that the tree writes between statements or members.
- `ZA1002` and `ZA1004` report a long or deeply nested member and have no code fix, and `CONVENTIONS.md` C7
  judges member size in review.

## 2026-11-22 (second review): commits 462e5bb, e16d681, 2f05236 and 283cd88

The second review judged the fixes of the first against the style guide, the testing guide and the Stanza build.

| Id | Severity | Summary | Status |
| --- | --- | --- | --- |
| 1 | should-fix | `LanguageParserTests.cs` holds a return that directly follows the assignment of the diagnostic sink, so the build with the Stanza checkout reports `ZA0013` there, and `Run-Parity.ps1` prints `PARITY FAILED` on a machine with the checkout. | Not changed: the owner asked to ignore Stanza errors for now (2026-11-22). The one blank line that ends it is still due. |
| 2 | should-fix | This page broke the ban on history and review IDs of `STYLEGUIDE.md` and was not in its live set. | Fixed in 4aacf8e. The style guide lists the page and exempts it from rule 3 in the Living documentation section, and `CONTRIBUTING.md` lists it in the layout. |
| 3 | should-fix | The Repository row of the test layers table in `docs/TESTING.md` was wrapped inside its cell, which split the table, and no guard noticed. | Fixed in 095d907. The row is one line, and a repository guard fails on a table row with another cell count than its header or one that continues on the next line. |
| 4 | nit | `StanzaPinGuardTests` ignored `-p:StanzaRepoRoot`, which `CONTRIBUTING.md` offers. | Fixed in 095d907. The test project bakes the evaluated property into the assembly, so the guard follows the analyzers, and `none` makes it inconclusive. |
| 5 | nit | The guard compared only the `[*.cs]` pins, so a stale ID in another section went unreported. | Fixed in 095d907. Each pin of every section must name a rule, and only `[*.cs]` needs one pin for each rule. |
| 6 | nit | Row 11 of the first section put the sigma pair in a test that cannot hold it, and the pins left off said "statements" where two of the rules work on members. | Fixed in 4aacf8e. |
| 7 | nit | The `.editorconfig` comment said naming a family under a heading stops an ID going stale. | Fixed in bf2ea76. The comment names `StanzaPinGuardTests` as the check. |
| 8 | nit | The inconclusive messages of the short-name and junction tests sent a reader to a machine setting when a deep workspace path is the cause. | Fixed in 845f548. Both messages name the path length. |
| 9 | nit | A message of the late-file test said the uncached resolver lists on every call, and the test name said only a new resolver sees the file. | Fixed in 845f548. The message matches its sibling, and the name says the file is not seen under the name already answered. |
| 10 | nit | The summaries of `PathResolver` and `CompilationRun.PathResolver` omitted the resolvers that keep nothing and the kept answers. | Fixed in 845f548. |
| 11 | nit | `.editorconfig` set `end_of_line` only in `[*.cs]`, so a tool rewrote the file with LF while `.gitattributes` expects CRLF. | Fixed in bf2ea76. A `[*]` section sets UTF-8 and CRLF, and the fixtures unset both. The working file was restored from the committed blob. |
| 12 | nit | The first fix commit rewrote lines that the second one replaced. | No action: churn, because each commit had to build under the new pins. |
| 13 | nit | A row of the `AcceptsMatch` test put the short name in the stored position and the long name in the segment, which the real lookup never does. | Fixed in 845f548. |

## 2026-11-22 (third review): commits 462e5bb to 8f7f3e2

The third review judged the second round of fixes against the style guide, the testing guide and the CI gates.

| Id | Severity | Summary | Status |
| --- | --- | --- | --- |
| 1 | should-fix | The `[*]` section of `.editorconfig` set UTF-8 for `scripter_constants.txt` and the ignored `Original Compiler/` tree, which hold Windows-1252 bytes, so an editor could write them back changed. | Fixed in caa7eba. Both get a section that unsets `charset`, and the comment says only that a text file is UTF-8 unless a section says otherwise. The scan of the tracked text files found no other such file outside the fixtures, and the constants file keeps its bytes. |
| 2 | should-fix | The Repository row of `docs/TESTING.md` said that no pin of any section names a rule, which inverts `StanzaPinGuardTests`. | Fixed in 7d060d8. |
| 3 | nit | The fixture section of `.editorconfig` also unset the charset and line endings of the fixture readmes, which `.gitattributes` converts. | Fixed in caa7eba. A section after it sets UTF-8 and CRLF for the readmes. |
| 4 | nit | The two halves of the exemption in `STYLEGUIDE.md` disagreed about its scope. | Fixed in 63c0cb5. Both say that the page is exempt from the history bullet of rule 3, and the section on living documentation adds the two history bullets around its exception, and nothing else. |
| 5 | nit | A relative `-p:StanzaRepoRoot` pointed the build at the folder of each project and the guard at the repository root. | Fixed in 69a09c0. `Directory.Build.props` evaluates one absolute `StanzaCheckout`, taken from the repository root, and every project and the guard read it. A command-line property cannot be reassigned in an imported file, so the result has its own name. |
| 6 | nit | The intro of this page overclaimed that a crowded folder costs nothing, and row 11 of the first section put three tests of the equality check into one. | Fixed in the commit that records this review. |
| 7 | nit | The remarks of `PathResolver` said a file created later stays unseen, and the parameterless constructor did not say that it keeps each answer. | Fixed in 4169152. |
| 8 | nit | The CI format check fails at HEAD, and the two new tests spelled out `TestWorkspace` where the files use `var`. | The two `IDE0007` sites are fixed in 474b77b. The check stays red: it reports 110 `WHITESPACE` lines in `DocumentationGuardTests.cs`, `NullForgivingGuardTests.cs` and `ScriptDatReader.cs`, and eight more `IDE` sites in other files. The whitespace fix undoes the layout that the Stanza format writes, such as `for (...; )`, the indent of query clauses and the braces of an `is` pattern, so it is not applied, and the owner's `format.ps1 -All` decides. |
| 9 | nit | The table-row guard counted an escaped pipe, took a line of spaces for a continuation and read only the testing guide. | Fixed in aa6ad70. The guard moves to `PageTableGuardTests`, counts unescaped pipes, ends a table at a blank line or a fence, and scans every live page, none of which breaks it. |

## 2026-11-22 (fourth review): 8f7f3e2..87587f8

The fourth review judged the commits that keep the Stanza analyzers out of a consumer's build, and the CI gates they leave.

| Id | Severity | Summary | Status |
| --- | --- | --- | --- |
| 1 | should-fix | A tool that loads the solution without building it, such as `dotnet format` or the language server of the C# extension, runs design-time builds with no `SolutionName`. The startup-folder rule decided them by the folder the tool started in, so the `ZA` diagnostics vanished outside the repository root. A consumer project built from a shell inside this repository loaded the rules too. | Fixed in 52abb57, and 1a4dec6 splits its list items for Vale. A design-time build without a `SolutionName` counts as this repository's. The real language server was loaded against a copy and sets `DesignTimeBuild` with no solution name, so an editor session gets the rules. `CONTRIBUTING.md` describes the editor, `dotnet format` and the shell case. |
| 2 | nit | The check reads `SolutionName` before the common targets default it to `*Undefined*`, so moving it to `Directory.Build.targets` would drop the rules from every own build of one project with no failure. | Fixed in 52abb57. A comment says the test must stay in `Directory.Build.props`, and `StanzaDetectionGuardTests` pins its location. |
| 3 | nit | `format.ps1` took a relative `StanzaRepoRoot` from the current folder, where the build takes it from the repository root. | Fixed in a86bd46. |
| 4 | nit | Row 8 of the third review counted six `IDE` reports where the check names eight sites, row 4 and `STYLEGUIDE.md` named different scopes for the exemption of this page, and the page lacked its final newline. | Fixed in 32d0e5c. |
| 5 | should-fix | The CI format step ran `dotnet format whitespace`, which disagrees with the layout that Stanza writes and cannot go green while Stanza owns the layout. | Fixed in a07dcae. CI runs `dotnet format style` and `dotnet format analyzers` with `--verify-no-changes`, which read no layout and exit 0 on the tree with Stanza off. The eight `IDE` sites are fixed by hand, and `CONTRIBUTING.md` names the commands. This settles row 8 of the third review. |
| 6 | nit | `PageTableGuardTests` kept a second copy of the live set in `RepositoryPaths.LivePages()`. | Fixed in f12d8d2. The root pages come from the live-set bullet of `STYLEGUIDE.md`. A table that a heading or list item ends without a blank line is still read as a continuation, and no page does that. |

### Pin alignment

- Commit 4edb3ee sets `ZA0052`, `ZA0053`, `ZA0055`, `ZA0056`, `ZA1002` and `ZA1004` to `warning`, so every pin of the
  `[*.cs]` section equals the one in the Stanza checkout and the deviation comments are gone.
- The new warnings are not fixed here, because the formatting pass owns them. A build with the checkout reports
  186 sites for the six rules: 52 `ZA0052`, 6 `ZA0053`, 73 `ZA0055`, 49 `ZA0056`, 4 `ZA1002` and 2 `ZA1004`.
- Stanza also turns `ZA0052` and `ZA0055` off for its own tests, and the test section of `.editorconfig` now does
  the same, so the pins of the test files equal Stanza's too.

## 2026-11-22 (T48 stage A review): 3090132..d800ff4

The checkpoint review judged the language service of stage A: its syntax model, requests, environment, cache, diagnostic
codes, reference data and tests. The reviewer graded a should-fix finding as important or minor, and the table
keeps both grades. The compiler's bytes and diagnostics are unchanged, and the parity category passes on both target
frameworks. The one compiler change is the additive member `ReachedComposition` of finding 1.

| Id | Severity | Summary | Status |
| --- | --- | --- | --- |
| 1 | should-fix (important) | `IrisScriptAnalysis` read a stop from the order of the messages, so a script that was valid but for one unknown name, whose only error is an `IRIS9001`, showed "analysis stopped". | Fixed in ce264a2. `AnalysisResult`, `CompileResult` and `DiagnosticsResult` carry `ReachedComposition`, and `IrisScriptAnalysis.From` takes the result or the flag (the result overloads were removed in 600effc). A test holds the reviewer's script, with and without a main language. |
| 2 | should-fix (important) | `EnvironmentStamp`, and with it `Load`, `IsCurrent` and the cache, threw for a plugin subfolder that was unreadable or vanished while it was listed. | Fixed in 73adcae. A folder that cannot be listed stamps as unreadable, so a folder that becomes readable changes the stamp, and the compiler's discovery warns as before. Tests deny a listing, delete a folder before `IsCurrent` and change a file's time; the catch blocks cover a folder that vanishes during the listing, which a test cannot time. |
| 3 | should-fix (minor) | Semantic tokens cost O(n squared) for the arguments of one line: 5.9 s for 16,000 of them. | Fixed in d531890. The tokens of a range come from two binary searches, and a test colors 40,000 arguments of one line within a 5 s bound that the old walk missed by far. |
| 4 | should-fix (minor) | The diagnostic-code guard passed a message of a shape it could not read, such as `string.Create`, `string.Format`, a local of another name or a constant outside the helper files. | Fixed in 2fc8bbe. `DiagnosticMessageScanner` reads those shapes, switch expressions and the returns of a same-file message method, and reports a call message of any other shape unless a short list names it, except a tracked variable, which this fix let through wherever it stood. It found four messages without a row, which now hold `IRIS3041`, `IRIS3042`, `IRIS5029` and `IRIS5030`. A test holds the first digit of each code to its stage. The spot check found two more messages behind a tracked loop variable and closed the gap, and the runtime net that this row first skipped is now added: see N1 below. |
| 5 | should-fix (minor) | The internals test saw only internal types, not internal members of public types or nested types. | Fixed in d49cd95. It follows nested types and member references, and lists the five `VirtualFileSystem` members the service calls. |
| 6 | should-fix (minor) | The language parser dropped a line of spaces, which the compiler stores as an empty string, so every later index drifted; `[ExtraNG]` also treated a tab before `;` as a comment. | Fixed in af1f64c. A blank line under a classic header is an empty `Text` line, a test compares the counts of each section with the compiler's parser, and `[ExtraNG]` trims spaces only. |
| 7 | should-fix (minor) | A `File=` line above the first header of any include counted as a language file. | Fixed in af1f64c. The including line's section decides, and `Script.txt` itself has none above its first header. |
| 8 | should-fix (minor) | `default-slots.json` matched no source of this repository: 521 moveables with `NEW_SLOT1..18`, and no `NUMBER_STATIC_OBJECTS`. | Fixed in ab09c3d. The TombIDE list of 521 moveables and 160 statics is replaced by the compiler's reading of the stock `Objects.h`: 492 moveables and 161 statics, both sentinels included. A test compares the dataset with `ObjectsHCatalog`. |
| 9 | should-fix (minor) | The public API held static requests beside instance ones and 26 positional records, one a class with a record's equality. | Fixed in a0a1fdb. All requests are instance methods, `IrisScriptAnalysis` is a sealed class, and the result types are classes, or records of init properties without a collection. A test holds the rule. The TR4 dialect now reaches the outline and the folding. |
| 10 | should-fix (minor) | `GetDocumentLinks` and `IrisScriptProjectFiles.Read` threw for a name with U+0000, and the stamp for a blank path. | Fixed in 73adcae. Such a name gives no link and no language file, a blank path gives the compiler's "path is not set" error, and a blank script folder gives an empty project. |
| 11 | nit | `IrisScriptEnvironment.Diagnostics` claimed to hold what a compile reports, and lacks the compile's IRIS2001 note. | Fixed in 73adcae by rewording the remarks and the guide. The note is not reproduced, because it needs the whole constant catalog of a compile. |
| 12 | nit | The outline named a symbol `"  "`, listed `#DEFINE @plugin` and closed an unterminated header. | Fixed in af1f64c. |
| 13 | nit | The grammar started a comment at a `//` before a `;`, claimed every `.txt` file, colored `;` in a language string as a comment, and was tested only with .NET regular expressions. | Fixed in f049a82 for the comment and `fileTypes`. The guide states that the grammar fits scripts and that the tests do not run Oniguruma. |
| 14 | nit | "No large object heap" held below about 8,000 lines only. | Fixed in d531890. The lines and the syntax lines are chunked, and the guide states what the claim covers. |
| 15 | nit | `DiagnosticCode.Prefix` threw for an escaped `(` before the first hole. | Fixed in 2fc8bbe. |
| 16 | nit | `JsonSchemaSubset` left some keyword forms unchecked. | Fixed in d49cd95. It reports unknown keywords of every subschema, a non-boolean `additionalProperties` and keywords beside `$ref`. |
| 17 | nit | The `[Options]` consistency test checked one direction. | Fixed in d49cd95. It reads the builder's comparisons and compares both ways. |
| 18 | nit | `GetLineText` threw for the line after a final terminator, which an editor counts. | Fixed in d531890. It gives an empty text, and the guide states the rule. |
| 19 | nit | The stamp compared paths with case, missed a same-size replacement that keeps its time, and the cache holds one environment. | Fixed in 73adcae for the case, and the guide states the other two limits. A content hash is not added, because it would read every input on each request, and a second cache per project is the host's choice. |
| 20 | nit | Three details of the docs: the unknown-header rule, the missing `TRUE` and `FALSE` rows, and a comment of the project file. | Fixed in af1f64c for the rule and in the commit that records this review for the `TRUE` and `FALSE` rows, which the guide's decisions list. The project file comment was already right. |

### Owner's decisions on the open questions of stage A (2026-11-22)

The owner delegated these, and `docs/LANGUAGE-SERVICE.md` holds them under Decisions:

1. The diagnostic codes are frozen as of the merge to `develop`. From then on, add new codes only and never renumber.
2. The slot and static catalogs show the project's `Objects.h`, and fall back to the compiler's stock list. The TombIDE list of 521 entries is replaced by it, as row 8 says.
3. `FMV=` and the seven classic commands without help text, `Cut`, `File`, `Layer2`, `NoLevel`, `Pulse`, `Security`
   and `StarField`, stay, because the compiler accepts them. Pending an owner fact: whether any of them does nothing in
   `script.exe`. A test pins the list.
4. `TRUE` and `FALSE` are removed from the mnemonic list, because the compiler does not know them.
5. The datasets keep their oddities as written, and tests pin them.
6. The newer VB6 help text, the OCB entries, `CombineItems=` and 28 constant descriptions, is deferred to a separate data
   change after release 1.

### Spot check of the fix wave (d800ff4..ec8fa16)

A second reviewer checked the fix wave and found three minor findings and five nits. The diagnostic codes freeze when the
branch merges into `develop`, so the two missing codes are added before it. The compiler's bytes are still unchanged.

| Id | Severity | Summary | Status |
| --- | --- | --- | --- |
| N1 | should-fix (minor) | Two `NgTriggerGroupResolver` messages read as `IRIS0000`, because the scan took a loop variable named `message` for a message built elsewhere. | Fixed in 3cd7b5a. The messages are `IRIS5031` and `IRIS5032`. A tracked name counts as built only when the same method assigns, declares or outputs it, a loop variable or a parameter is reported unless a short list names it, and the texts that `AddOnce` collects are read, with a test for the loop case. A runtime net records the diagnostics of every workspace test and of the fixture workspaces and fails the run on one without a code. |
| N2 | should-fix (minor) | A `File=` line after an include that opens `[Language]` was missed, the converse of finding 7. | Fixed in 1c77d84. The section that an include ends in carries on in the including file until its next header, and a test holds the reviewer's script. |
| N3 | should-fix (minor) | `IrisScriptEnvironment.Load` blocked on a constants path that is a device name such as `CON`. | Fixed in 29b9d3b. The file is checked before it is read, in `Load` and in `IrisScriptReference.Load`. Tests run `CON`, `NUL` and `aux` under a ten-second guard on Windows. |
| N4 | nit | A missing constants file got the service's own text, not the compiler's. | Fixed in 29b9d3b with N3. It reports `Constants file was not found: <path>` (`IRIS1005`), or the folder message (`IRIS1004`). `IrisScriptReference.Diagnostics` of a missing file no longer holds an exception. |
| N5 | nit | A tab-only `[ExtraNG]` line was `Invalid`, where other lines without an index are `Text`. | Fixed in b758eff. It is a `Text` line without arguments. |
| N6 | nit | The guide said a chunk never grows past 32 KB, where one chunk of semantic tokens is about 40 KB. | Fixed in b758eff. The guide says about 40 KB, below the large object heap threshold. |
| N7 | nit | The `[Options]` test read only literals, and the struct-rule test missed a primary constructor on a class. | Fixed in b758eff. The first fails on any other form of command name, and a new test rejects a primary constructor on a public type except the four structs. |
| N8 | nit | The docs named only the first language as the language stop. | Fixed in b758eff. The docs name the languages, the main-language choice and the string counts, and say that the NG compile's diagnostics come before such a stop. |

## 2026-11-22: the compiler emits its diagnostic codes

The owner asked on 2026-11-22 for the compiler itself to set the stable code of each diagnostic, in place of the language
service that mapped message text to codes with regular expressions. This is a design change, not a finding.

- `CompilerDiagnostic.Code` is a required `string`, set where the compiler reports the message, and `DiagnosticIds` names
  every code. The sink takes the code as its first argument.
- The regex table, `DiagnosticCode`, `IrisScriptDiagnosticCodes`, `CodedDiagnostic`, `DiagnosticStage`, the message
  scanner and the runtime net of the tests are removed, and `DiagnosticIdGuardTests` holds the constants instead.
- The 196 codes of e7443fc are unchanged, and `IRIS0000` is gone, because every message has a code.
- Three warnings of the service's constants file reader, which no compile reports, had no row and read as `IRIS0000`.
  They take the service-owned codes `IRIS8001`, `IRIS8002` and `IRIS8003`.

### The folding kinds and the service-made diagnostics

- The owner replaced `IrisScriptFoldingKind`: `Section`, `Continuation`, `Comment` and `Imports`, without `Region`,
  because IrisScript has no region markers. The guide gives the LSP mapping.
- The environment and the reference no longer word the option and constants-file problems themselves. They report the
  findings of the compiler's own checks, `IrisScriptCompilerOptions.CheckEngineFolder`, `CheckPluginFolder` and
  `CheckConstantsFile`, which `Validate` runs too, so each carries the compiler's code and wording. Both read the
  constants file through one `ConstantsFileReader`.
- The warnings for the constants file lines that the service skips are service-owned and moved to `IRIS8001` to
  `IRIS8003`. The compiler never emits the `IRIS8xxx` group.
- The environment stamp and the read take their paths from `EnvironmentPaths`, which resolves them to their on-disk
  casing as a compile does, so an edit of `Objects.h` or of a plugin script is never missed on a case-sensitive file
  system.

### Review of the compiler-codes branch (0936f4e..6eba3a4)

An Opus review checked the four commits of the branch and found five minor findings and four nits, and none blocks it. It
compared 6296 real diagnostics with the code the old table gave their message, with no mismatch, and parity stayed 51/51.
The fixes follow.

| Id | Severity | Summary | Status |
| --- | --- | --- | --- |
| C1 | should-fix (minor) | Nothing tied a message to its code, so a wrong but valid constant passed every guard, and the fixture test could not fail. | Fixed in 637be1f. `FrozenMessageTable` returns the message table of e7443fc as a test-only oracle that is never updated. Every diagnostic that any sink of the test run records, and the fixture workspaces, must carry the frozen code of its message when a row names it, and a message that no row names, or a code that is not frozen, is skipped. The first version of the net saw only the `TestWorkspace` runs, and N1 below widened it to every sink. It now sees 180 of the 196 frozen codes. No test produces `IRIS1001`, `1002`, `2025`, `2028`, `5010`, `5023`, `5026`, `6010`, `6011`, `6016`, `6017`, `6018`, `7001`, `7002`, `7003` and `7011`, so a swap at those sites is not caught. The mutation that swapped `ArgumentInvalid` for `ArgumentOutOfRange` now fails. |
| C2 | should-fix (minor) | A code built in a local declaration, `$"TRNG{1008}"` or `"TRNG" + "1008"`, passed the sink-call guard. | Fixed in 65b84c8. A variable that a sink call or a code-carrying record takes as its code may hold only a constant, null or another tracked code, an interpolated string that spells a code from parts fails, and a sink is found by its declared type as well as by its usual names. Both escapes fail. |
| C3 | should-fix (minor) | No test produced `IRIS8001` to `IRIS8003`. | Fixed in 6b795a1 with one test of a malformed line for each kind. |
| C4 | should-fix (minor) | A cache check resolved three paths through the file system, about three times the cost of develop's check. | Fixed in b17fd60. The stamp keeps the resolved paths of the load and resolves them again only when an input reads as missing. `IsCurrent` measures about 0.47 ms in Release on net10.0, from 1.28 ms before, and the guide's wording is corrected. |
| C5 | should-fix (minor) | The service kept its own copy of the `IRIS1006` message, and nothing guarded the claim that the compiler never emits `IRIS8xxx`. | Fixed in c777d40. `ConstantsFile.ReportUnreadable` words the message once, and a guard fails when a compiler source references a constant of the `IRIS8xxx` group. |
| C6 | nit | A missing engine folder gives the environment a pair of findings that no compile gives, and the test checked a subset. | Fixed in 14f6f62. The pair stays, because an editor environment lacks both the folder and its `Objects.h`, the remark says that the service reads the folder unlike a compile, and the tests pin the full list for a blank, a missing and a wrong-kind engine folder and for the plugin folder. |
| C7 | nit | `DiagnosticSink.Report` dropped the finding's place and exception. | Fixed in 14f6f62. It forwards the line, the span, the file and the exception, with tests. |
| C8 | nit | The guide said that the codes stay the service's, that the compiler is the only source of diagnostics, that a plugin script line is a service warning, and that a check costs a few file checks. | Fixed in the commit that records this review. |
| C9 | nit | `IrisScriptReference.Load` changed its codes. | Recorded here, with no change of code. It now gives `IRIS1003` for a blank path and `IRIS1004` for a folder, where it gave `IRIS1006` and `IRIS1005`, which matches the compiler. The consumer breaks of the pin bump, `CompilerDiagnostic.Code` being `required`, the removed `IrisScriptDiagnosticCodes` and `CodedDiagnostic`, `StoppedAt` being a `CompilerDiagnostic`, and the folding kinds, which shift `Comment` and `Imports` from 1 and 2 to 2 and 3, are for the TombIDE pin-bump task. |

### Spot check of the codes fix wave (6eba3a4..bf86e2b)

A second reviewer verified C1 to C9 and found seven more points. The first three are minor and the rest are nits.

| Id | Severity | Summary | Status |
| --- | --- | --- | --- |
| N1 | should-fix (minor) | The frozen-message net covers only the `TestWorkspace` runs, so 60 frozen codes that the suite produces, and the 20 that it does not, stay unguarded. | Fixed in 7fccffc. `DiagnosticSink` has an internal observer that only the tests set, and the net sees every sink, which covers the units and the language service, with the loader tests recording their include and read errors. It sees 180 of the 196 frozen codes, and C1 lists the 16 that no test produces. The swap of `HeaderPadded` with `CommentIndented` and the swap of the two include codes both fail the suite now. |
| N2 | should-fix (minor) | A broad frozen row, such as `IRIS3012`, failed a correct new message with a new code. | Fixed in e09ec8c. The oracle judges only the 196 frozen codes and skips a newer code, with a test that shows it. |
| N3 | nit | The sink-call guard still misses a deconstruction, a `foreach` variable and a computed code in a `Report` initializer. | Fixed in 241b7a9. `Report` counts as a sink call, a tracked code that a deconstruction or a loop gives its value fails, and each has a self-test. Two compiler sites that deconstructed a code now read it from a tuple member. |
| N4 | nit | No test fails without the stamp's re-resolve branch, and the guide gives a timing of one machine. | Fixed in c410434. Two unit tests take a stamp with known paths through the overlay, and the one for the re-resolve fails when the branch is off. The guide gives the timing as a measure of the test machine. |
| N5 | nit | The `IRIS8xxx` guard matched only the `DiagnosticIds.X` form. | Fixed in e09ec8c. It reads `IrisScript.DiagnosticIds.X` and `global::IrisScript.DiagnosticIds.X` too, with a test. |
| N6 | nit | CONTRIBUTING did not mention the `IRIS8xxx` rule or the oracle, and the net's summary claimed more than it covers. | Fixed in e09ec8c. The checklist names both, and the summary and C1 state the coverage. |
| N7 | nit | A net failure was reported against an unrelated test. | Fixed in e09ec8c. The message starts with "Frozen code net:". |

## 2026-11-22: the core split, d43d28c..65f5139

The review covered the eight commits of the `tombide/core-split` branch: the compiler's result types kept out of the language
service, the split of the reusable layers into `IrisScript.Core`, the guides and the readme for the core, the comment rule
that the service shares, the oracle of its logical lines and of its project files, the design-audit tests of the datasets, and the
owner's PD-44 test (65f5139). The compiler's bytes are unchanged and parity stays 51/51. The fixes follow the review in the order of
its findings.

| Id | Severity | Summary | Status |
| --- | --- | --- | --- |
| 1 | should-fix | The coverage floor read only the package `IrisScript`, so after the split it counted 934 lines and left the 6189 lines of the core ungated. | Fixed in b88dc72. The floor reads `IrisScript` and `IrisScript.Core`, and the testing guide says so. It measures 97.22% (6925/7123 on net8.0, 6926/7124 on net10.0). |
| 2 | should-fix | The syntax oracle ran `ScriptLineText.Normalize` on each service argument, a second comment cut that the compiler's arguments never get: a service that ignored `//` passed, and a correct one failed on a `//` before a `;`. | Fixed in 2be6f63. The service's texts only collapse whitespace. A script of the comment shapes, held in memory beside the workspaces because a corpus line would change the byte goldens, gets its own test. A temporary mutation of `ScriptLexer.CommentStart` to ignore `//` now fails the corpus and the new test, and one that takes the earlier of `//` and `;` fails the new test. Both are reverted. |
| 3 | should-fix | The NG sections test said the dataset holds the section the compiler takes the command in, where `NgParser` takes a general command in `[Level]` and in `[Title]`. | Fixed in 0d47269 by rewording, and the dataset is unchanged. It names one section for each syntax, the help names `[Level]`, no consumer in this repository reads the NG sections (the service reads the compiler's definitions), and a second entry for each of 41 commands would change the Script Catalog of TombIDE and the owner's decision to keep the dataset as written. The test is `NgSyntaxSections_FollowTheHelpConvention_InASectionTheCompilerAccepts`, and the guide says that the section is a convention and not the compiler's rule. |
| 4 | should-fix | The empty-line rule was credited to PD-59 in the PD-44 notes and to PD-44 in the new test, and PD-39 owns it. | Fixed in be78275, forward of 65f5139. The notes and the test comment cite PD-39 and `Module1.bas:2012`, the PD-39 row lists the test, and the PD-44 row cites `2049` and says that VB6 loses all of the file's strings. |
| 5 | nit | The project-reference guards read the project files with a regular expression that missed another attribute, a closing tag and child metadata, and the service's check missed forward slashes. `Core_ReferencesNeitherTheCompilerNorTheLanguageService` could not fail. | Fixed in 41b9f9e. The guards read the files with `XDocument`, and the core's guard is `Core_ReferencesNoProjectAndNoPackage`. |
| 6 | nit | `ArchitectureGuideTests` did not compare the References column of the Projects table. | Fixed in 41b9f9e. The column is held to the project files, and the sample guide of the test names a difference in it. |
| 7 | nit | The core kept the default root namespace `IrisScript.Core`, which a new file or a namespace sync would put in its namespaces. | Fixed in 51742a8. The other projects' root namespaces already match their namespaces. |
| 8 | nit | `ScriptParser.s_directives` was a mutable array that three assemblies reach. | Fixed in 0b700c2. It is an `ImmutableArray<string>`, which keeps the search order. |
| 9 | nit | The language-section test hard-coded the four headers, so a fifth in the parser passed. | Fixed in 0d47269. The test reads the headers that `LanguageParser.TryParseSectionHeader` compares, as the `[Options]` test reads the builder, asks the service about each, and probes a header that no parser reads. |
| 10 | nit | Stale wording left by the split: the list that `ArchitectureTests` is said to hold, the service's description, the layers that the core's description and the readme leave out, "the compiler can verify", the release notes' "its library", and `IrisScriptAnalysis.From` in the first review. | Fixed in 51742a8, and the historical row of the stage A review says that the result overloads were removed in 600effc. |
| 11 | nit | `Path.GetDirectoryName(...)!` twice in the oracle test, which K7 allows only after a check. | Fixed in 2be6f63. A local asserts the folder. |

A small fix, c94339a, shortens the comment of finding 3 to the inline ceiling of the style guide.

## 2026-11-23: the TR4 dialect, ba72bb5..ecec857

The review covered the nine commits of the `tombide/tr4-classic` branch. They move the dialect enum to the core, put the NG steps
behind a stage, and add the dialect profile, the feature gate and the script.exe rules of the classic commands. They also add the
script.exe goldens, and the language service and the docs follow the profile.
The reviewer graded each should-fix finding as a blocker or as important, and the table keeps both grades.

The reviewer checked the branch in five ways:

- The nine goldens were compiled again with the `SCRIPT.EXE`, `DOS4GW.EXE` and DOSBox of TombIDE, with the command line of the
  fixture readme. All 20 `.DAT` files are byte-identical to the committed ones.
- Each flag of `ClassicRules.ScriptExe` was flipped in a copy of the branch, and so were four other rules of the dialect.
  Each mutation fails a golden but one, a switch with extra arguments that fails, which finding 4 explains.
- 29 small workspaces were compiled with script.exe and with the dialect, and the bytes were compared. Findings 3 to 8 rest on them.
- A harness compiled 62 TRNG workspaces with `develop` and with the branch: the corpus, the fixture and quirks workspaces, and 27
  edge and error scripts. Success, every diagnostic with its place and order, and every output hash are equal, and no TRNG test
  expectation changed. The TRNG output is unchanged.
- `dotnet format style --verify-no-changes`, the CI step, reports 7 sites on the branch and none on `develop`.

The one-project decision stands: a project split would add no guarantee that `ArchitectureTests` does not already give. Finding 20
corrects its premise in the architecture guide.

| Id | Severity | Summary | Status |
| --- | --- | --- | --- |
| 1 | should-fix (blocker) | The CI format step fails: six `IDE0007` sites in the new TR4 tests and `IrisScriptCompilerOptionsTests`, and an unused `using` (`IDE0005`) in `LevelSectionBuilderTests`. | Fixed in 9bcbc3b. The six sites take `var`, and the unused `using` is gone, so `dotnet format style --verify-no-changes` reports none. |
| 2 | should-fix (blocker) | `CommandAfterLevelIgnored` (IRIS3043) and `SettingOverridden` (IRIS3044) are reported by the classic compile but sit in the parse group, and the codes freeze at the merge to `develop`. | Fixed in 9bcbc3b. `CommandAfterLevelIgnored` is IRIS6039, in the group of the classic compile, and `SettingOverridden` is IRIS9011, beside `SettingRepeated`. IRIS3043 and IRIS3044 stay unused, because nothing has frozen them. |
| 3 | should-fix (blocker) | Against the owner's requirement 4, script.exe compiles `[Options]`, extension and `[Language]` lines that fail in TR4: a repeated `InputTimeOut=` or `LoadSave=` (script.exe keeps the last line), `LoadSave= ENABLED, 5` (script.exe reads DISABLED), and `Level= .TR4, X`. The TR4 page claims the dialect accepts what script.exe accepts. | Fixed in c26b0f4. `SettingRecorder` lets the last line of a repeated option or extension win under the script.exe rules, with IRIS9011 at the earlier line, and an extra argument of an option reads as script.exe reads it (a switch as DISABLED, a number ignored). An extension line with an extra argument still fails: a probe shows that script.exe then writes `.TR4,` with its comma and no terminator, which corrupts the list. A `File=` line with an extra argument fails in script.exe too. The `ScriptExeOptions` golden covers the repeats and the extra arguments. |
| 4 | should-fix (blocker) | `Horizon= ENABLED, 5` writes Horizon on in TR4 and off in script.exe, because `ClassicCommandEncoder.TryEncode` drops the extra argument before it reads the switch. The bytes differ, no known difference lists it, so CONVENTIONS P6 breaks, and no golden pins it. | Fixed in c26b0f4. A switch line with an extra argument reads as DISABLED with a warning, as script.exe reads it, and the `ScriptExeSwitches` golden pins it. |
| 5 | should-fix (blocker) | `NoNgStage` keeps the TRNG number grammar: `Cut= 1+2` writes 3 where script.exe writes 1, and `Cut= &H10` or `Cut= #10` writes 16 where script.exe writes no tag, with no diagnostic. P6 breaks, and the TR4 page states that a sum is read. | Fixed in c26b0f4. `ClassicRules.NumberGrammar` picks the reader: the script.exe rules read one decimal or `$` number (`ScriptExeNumber`) and fail a sum, `&H`, `#`, a name and text after the number, with a message that says how script.exe reads it. The `ScriptExeNumbers` golden covers the forms both compilers read alike. The pages state the real edges. |
| 6 | should-fix (important) | For a level flag, the warning of `SettingOverridden` is false: script.exe ORs the flags, so `Horizon= ENABLED` and a later `Horizon= DISABLED` keep Horizon on. The bytes match, but the warning says the later line wins and its advice turns Horizon off. The TR4 page states the same rule for flags. | Fixed in c26b0f4. Level flags are no longer overridden lines: a `DISABLED` line beside an `ENABLED` one warns with IRIS6040 that it has no effect, and the `ScriptExeSwitches` golden pins the OR. |
| 7 | should-fix (important) | A script with 255 levels and no `[Title]` compiles with no diagnostic and writes a section count of 0, because `ScriptDatEncoder` checks the parsed sections before it adds the empty title. The TR4 page says more than 255 sections fail. | Fixed in c26b0f4. `ScriptDatEncoder` checks the count of the written table, with the empty title, and `Tr4DiagnosticTests` covers 254 and 255 levels without a title. |
| 8 | should-fix (important) | The ignored golden is described correctly, but the TR4 page omits its effect. A line of spaces shifts the index of every later string, so the engine's fixed texts move in the game. The run gives only IRIS4014 and the NG Center tag advice of IRIS4013. | Fixed in 4eda0a8. `ClassicRules` has four rules for the language files, and the TR4 dialect reads them as script.exe does: a string starts after the first colon, keeps its spaces and ends at a semicolon or a tab, a line of spaces holds no string, and a reference finds the first string that matches exactly, with regard to case. The page says why the index of every later string depends on it. `StringsScriptExeQuirks` runs, and `StringsMatching` pins the matching. The probes found that a repeated header makes script.exe copy the section over the start of the table, so it fails, and that a name matches only the strings of `[Strings]`. |
| 9 | should-fix (important) | The language service keeps its own TR4 knowledge: `CommandScopes` asks the NG Center catalog, so `Weather=` is an unknown command in a TR4 document. `commands.json` lacks `Weather=`, `ClassicCommandCatalog.Names` was narrowed to NG Center so the dataset test misses it, `GetCommands` filters by `Kind`, and `ReferenceDataReader` reads any dialect string but `tr4` as TRNG. A TR5 command would need code in all four places. | Fixed in b10447d. `CommandScopes` asks the compiler's table through the rules of the profile, so `Weather=` is a classic command in a TR4 document and unknown in TRNG. `GetCommands` and the catalogs offer a command where the table lists it, `ClassicCommandCatalog.Names` lists every command again, and the dataset tests compare each documented name with a catalog row. `commands.json` documents `Weather=`, and the reader rejects a dialect name it does not know. A new dialect needs no service code. The documentation file is not yet split per dialect, so `Office=`, `GiveItem=` and `TakeItem=` live in `commands.json`, and the `[Options]` commands are still in `OptionsSectionBuilder`. |
| 10 | should-fix (important) | `IrisScriptEnvironment.Load` ignores the dialect: the options of `CreateTr4Defaults` give two IRIS1003 errors and an IRIS2006 warning, and without a constants file an NG command in a TR4 document is unknown, not marked as outside the dialect. | Fixed in b10447d. `IrisScriptEnvironment.Load` asks the profile: a dialect without NG reads neither `Objects.h` nor a plugin folder, knows no constant, and reads the shipped constants file when the options name none, so the editor marks an NG command as outside the dialect. `IsCurrent` compares the dialect, and the words `ENABLED` and `DISABLED` are constants without the NG layer. |
| 11 | should-fix (important) | `ClassicCommandCatalog.Contains(string)` and `TryGet(string, out)` default to the NG Center set. `ClassicRepeatChecker` uses them, so in TR4 `Weather=` and `WEATHER=` count as two settings. | Fixed in c26b0f4. The overloads without rules are gone, and `ClassicRepeatChecker` takes the rules. |
| 12 | should-fix (important) | The TRNG profile takes `DialectFeature.All`, so a TRNG-CE flag either extends TRNG silently or makes `All` wrong. | Fixed in c26b0f4. The TRNG profile lists its features, and `DialectFeature.All` is gone. |
| 13 | should-fix (important) | No test asserts a TR4 diagnostic: neither IRIS3043, IRIS3044, nor a tolerated check, so finding 6 went unseen. | Fixed in c26b0f4. `Tr4DiagnosticTests` pins the code, severity, line and message of each TR4 rule. |
| 14 | should-fix (important) | `CreateTr4Defaults` takes the script folder first, and `CreateDefaults` the engine folder first, both as strings. `ConstantsFilePath` and `PluginDirectory` lost `required`, so a TRNG caller that omits them compiles. The summary of `EngineDirectory` names `Objects.h`, `pix/` and the plugins alone, though the name fits both dialects. | Fixed in 33ac128. `CreateTr4Defaults` and `CreateTr5Defaults` take the game folder first, as `CreateDefaults` does. `ConstantsFilePath` and `PluginDirectory` stay non-required, because a classic run has none, so a TRNG run reports each blank path with IRIS1003, and the remarks of the two properties and of the type say so. The summary of `EngineDirectory` covers both kinds of run. |
| 15 | should-fix (important) | The TR4 page does not say when a check is an error because the output would be wrong. More than 255 sections fail, but a `Name=` string beyond index 255, `FMV= 200` (sets the trigger bit) and `Key=` 70000 (writes 4464) only warn, and their output is wrong too. | Fixed in c26b0f4. [The TR4 page](docs/TR4-DIALECT.md#when-the-dialect-fails) states the criterion: a number that names another entry, a value that script.exe reads differently and a file that does not match its script fail, and a quantity that wraps or text that adds no value warns. `ClassicField.NamesEntry` marks the room, level and cut-scene numbers. The `ScriptExeLeniency` golden lost the inputs that now fail. |
| 16 | nit | `IrisScriptCompilerOptions.Validate` checks the plugin folder when the dialect has the NG commands, not when it has the plugins. | Fixed in 33ac128. `Validate` checks the plugin folder under `DialectFeature.Plugins` and the constants file under `NgCommands`. |
| 17 | nit | `DialectGate.Require` words every dialect as one that "takes the classic commands alone", picks its code by comparing the feature, and takes the name from the enum's text. A misspelled classic command in TR4 reads as not available, with the advice to remove it. | Fixed in c26b0f4. The profile holds its name and what it takes, the caller passes the language code, and the unknown-command error of a dialect without NG names the spelling and the NG layer. |
| 18 | nit | A `null` gate takes every feature in `LanguageParser` and fails every tolerated check in `ScriptArgumentResolver`. | Fixed in c26b0f4. `LanguageParser` and `ScriptArgumentResolver` take the gate. |
| 19 | nit | `ClassicRules` holds script.exe layout rules in the Kernel and links the Script layer from its docs. `LanguageSwitch` is a publishing behavior among the script features. `ReadsHeaderCommandsAboveLevelOnly` and `CommandAfterLevelIgnored` name half of the rule, which also ignores the lines above the last `FMV=`. | Fixed in c26b0f4. `ReadsHeaderCommandsInFmvToLevelStretch` names the whole rule, the language switch is `ClassicRules.PublishesMainLanguageOnly`, and the docs of the rules no longer link the Script layer. |
| 20 | nit | The architecture guide says the TR4 dialect runs the classic compiler without NG code and that the classic layers hold only the Model records of NG. Script references Constants, Constants references Plugins, and a TR4 run uses the TRNG evaluator, builds an `ImportFileLoader` and collects the `Plugin=` lines. | Fixed in c26b0f4. The architecture guide states the real edges and that the decision does not depend on them. |
| 21 | nit | The IRIS3043 message is written inline in `ClassicSectionCompiler`, and it and `RepeatedSettingMessages.Overridden` name script.exe in the text. | Fixed in c26b0f4. The messages of both warnings are in `ClassicLayoutMessages` and `RepeatedSettingMessages`, and the compiler name comes from `ClassicRules.CompilerName`. |
| 22 | nit | The ten flags of `ClassicRules` never vary apart, and `ClassicSectionCompiler` gained three script.exe passes, so it compiles the sections and lays them out as script.exe does. | Fixed in c26b0f4. `ClassicSectionLayout` holds the three passes. |
| 23 | nit | The fixture readme claims that `ScriptExeLeniency` covers wrapped values and repeated settings, but its header lines stand above the last `FMV=` and the wrapped `Key=` line is overridden. The `NoTitleSection` log holds two runs. `Run-ScriptExe.ps1` assigns `$input` and waits on DOSBox without a timeout, and `Run-Tr4Parity.ps1` copies `Run-Parity.ps1` but for the filter. | Fixed in 4eda0a8 and e7d3bf8. The readme of the goldens lists each workspace by its input and points at the TR4 page for the differences, the `NoTitleSection` log is from one run, `Run-ScriptExe.ps1` has no `$input` and ends a stuck DOSBox, and `Run-Tr4Parity.ps1` calls `Run-Parity.ps1 -Category`. |
| 24 | nit | The CI guard counts the `Parity` tests and not the `Tr4Parity` ones, CONVENTIONS T4 does not exempt the unseeded TR4 goldens, and CONTRIBUTING has no checklist for a new dialect or for a command that one compiler knows. | Fixed in e7d3bf8 and 60ea307. The CI guard checks the `Parity` and the `Tr4Parity` category on each framework, CONVENTIONS T4 exempts a classic dialect, and CONTRIBUTING has a checklist for a new dialect, which covers a command that one compiler knows. |
| 25 | nit | An undefined dialect throws from `Validate`, `Compile` and the service constructor with no `<exception>` doc. `AnalysisResult.MainLanguageFile` names a language in a TR4 run. `Tr4Workspace.WithText` writes Latin-1 where its doc says Windows-1252. The `using` lines of `IrisScriptLanguageService` are out of order. The TR4 page and the fixture readme list the differences twice and already disagree. The move of `IrisScriptDialect` is for the TombIDE pin bump. | Fixed in 9bcbc3b and e7d3bf8. The public members that build a profile document the `ArgumentOutOfRangeException` of an undefined dialect, `MainLanguageFile` is `null` for a dialect that ships every language, the helper of the tests documents its Latin-1 encoding, the `using` order is fixed, and the readme of the goldens points at the TR4 page for its differences. The move of `IrisScriptDialect` to `IrisScript` is for the TombIDE pin bump: its source and its binary break there until it takes the new namespace. |

The fixes also went past the findings, at the owner's request. The language service asks the compiler's command table, and the console host takes `--dialect`.
The language files of the TR4 dialect follow script.exe, and a TR5 dialect and the suggestions for an unknown command are data.

## 2026-11-23 (second review): the TR4 and TR5 dialects, e6d5d22..c1c433d

The review covered the nine commits that fix the first review, and the branch as a whole against `develop`.
The commits add the language service's command table, the `--dialect` switch and the language-file rules of `script.exe`.
They also add the TR5 dialect and the command suggestions.

During the review the owner changed direction: TR4 and TR5 read every line as TRNG does.
The dialects differ only in their command sets and features, and in the output layout that the game's files follow.
TR4 is the base, TR5 adds its delta, and TRNG adds the NG layer. The findings judge the branch against that direction.

The reviewer checked the branch in six ways:

- The build is clean, and 2070 tests pass on each framework. The format steps of CI pass.
- A harness compiled 97 TRNG workspaces with `develop` and with the branch: the corpus and fixture workspaces, and 62 new
  edge and error scripts. Success, codes, severities, places, order and output bytes are equal. Five `IRIS3040` messages
  differ: two gain a suggestion, and three are worded anew (finding 18).
- 13 new probes were compiled with `script.exe` under DOSBox and with the dialect. Finding 24 records them.
- The TR5 data was checked against the behavior of the TR5 game and an independent decode of a compiled TR5 script.
- Two mutations ran on a copy of the branch: the stable sort turned off, and the TRNG reading with the `script.exe` layout.
- The TombIDE TR4 template's language file and six localized TR4 language files were compiled with the TRNG reading and
  compared string by string with the `script.exe` reading. No string index moves, and 22 texts change.

The full report, with the evidence, the list of rules that read and of rules that lay out, and the check of the first
review's fixes, is `review-tr4-dialect-2.md` in the reviewer's scratchpad. Finding R*n* is finding *n* of that report.

| Id | Severity | Summary | Status |
| --- | --- | --- | --- |
| R1 | should-fix (blocker) | The branch reads lines as `script.exe` does: its number grammar, its tolerated checks, the window between the last `FMV=` and `Level=`, the last repeat that wins, the OR of flag lines and four language-file rules. The owner's direction removes that reading. | Fixed in the commit "Read TR4 and TR5 as TRNG reads them (TR4 direction)". The number grammar, the tolerated checks, the window between the last `FMV=` and `Level=`, the last repeat that wins, the OR of flag lines and the four language-file rules are deleted. `ClassicRules` holds the command set and the output layout alone. |
| R2 | should-fix (blocker) | `IRIS4023`, `IRIS6039`, `IRIS6040` and `IRIS9011` exist only for the `script.exe` reading, and the codes freeze at the merge. | Fixed in the same commit. `IRIS4023`, `IRIS6039`, `IRIS6040`, `IRIS6041` and `IRIS9011` are deleted, and their numbers stay unused. `IRIS6041` goes too, because Key and Puzzle above 8 are an error of the range now. |
| R3 | should-fix (important) | Under the TRNG reading, five goldens hold inputs that only `script.exe` reads (`ScriptExeLeniency`, `ScriptExeSwitches`, `ScriptExeOptions`, `StringsScriptExeQuirks` and `StringsMatching`), three need one change and a new recording (`AllCommands`, `ScriptExeNumbers` and `TemplateLevels`), and every round trip fails. | Fixed in the same commit. `NoTitleSection`, `LevelCountLimit`, `ManyLevelsAndStrings`, `ThreeLanguages` and `StringsAndEscapes` stay. `AllCommands`, `NumberForms` (was `ScriptExeNumbers`) and `TemplateLevels` are edited and recorded again with `script.exe`. The five goldens of inputs that only `script.exe` reads are deleted, and `ClassicReadingTests` and `ClassicLanguageReadingTests` pin how the dialects read those inputs. The decoder writes text that the TRNG reading reads back, and every round trip passes. |
| R4 | should-fix (important) | TombIDE writes `Horizon=` below `Level=` in every TR4 level it generates, where `script.exe` ignores it. Under the TRNG reading those lines take effect. | Open for the owner. [The TR4 page](docs/TR4-DIALECT.md#moving-from-scriptexe) now says that the horizon follows the checkbox. The generator of TombIDE lives in another repository, so its change to write `Level=` last and the release note wait for the owner. Since done in TombIDE: both generators write `Level=` last, and its release note says that existing levels need `Horizon=` moved above `Level=`. |
| R5 | should-fix (important) | The samples of `README.md` and the TR4 page pass the script folder first, though the factories now take the game folder first. | Fixed in the commit "Document the one reading, ask the profile for catalogs and switches (TR4 review R4 to R22)". Both samples give the game folder first and name the parameters. |
| R6 | should-fix (important) | TR5 keys and puzzles 9 to 12 make the engine write past its inventory table, and the dialect only warns that the item never appears. | Fixed in the same commit. The TR5 delta holds 8 keys and 8 puzzle items, so item 9 to 12 is an error of the range, and `UnmappedFromItem` is gone. |
| R7 | should-fix (important) | The engine keeps `GiveItem=` and `TakeItem=` in a byte as an inventory number below 100, and holds 16 lines of each. The dialect takes 0 to 65535, and the docs call it an object number. | Fixed in the same commit. `GiveItem=` and `TakeItem=` take an inventory number from 0 to 99 and at most 16 lines of each in a section, which is an error with `IRIS6042`, and the messages say inventory number. The decoder reads the word without the encoder's range, so the two no longer share the mistake, and the round trip uses numbers inside the table. |
| R8 | should-fix (important) | TR5 `Cut=` takes 0 to 255, but the engine's table of cut-scenes ends at 44, and a larger number calls past it. | Fixed in the same commit. TR5 `Cut=` takes 0 to 44, the number of cut-scenes the engine has. |
| R9 | should-fix (important) | The TR5 engine on PC reads a language file by the string count it was built with, so a file with another count shows wrong strings. The dialect neither checks nor documents it. | Fixed in the same commit. `ClassicRules.LanguageStringCount` is 309 for TR5, and a language file with another number of strings fails with `IRIS4024`, because the engine would read every string from the wrong place. The language file of a shipped TR5 build holds 309 strings. |
| R10 | should-fix (important) | The TR5 engine holds 40 level names and 8 animated textures per level, and the dialect takes 255 sections and 16 textures. | Fixed in the same commit. TR5 takes 40 sections, the empty title included, and 8 `AnimatingMIP=` lines in a section, each an error. The TR4 engine's tables are unknown, so TR4 keeps its limits. |
| R11 | should-fix (important) | `catalogs.json` names its dialects and none is TR5, so a TR5 document gets no reference catalog. | Fixed in the commit "Document the one reading, ask the profile for catalogs and switches (TR4 review R4 to R22)". `catalogs.json` says whether a catalog needs the NG layer, and the profile decides, so TR5 gets the catalogs that need no NG layer and a later dialect needs no entry. A test checks the catalogs of every profile. |
| R12 | should-fix (important) | `commands.json` still holds the `[Options]` and `[Language]` commands, the kind of each command and dialect claims in its texts, some of them wrong, and there are no docs or tests for each dialect. | Fixed in part, in the commit of R11. The wrong claims of `commands.json` are corrected: `Weather=`, `Office=` and the inventory number of `GiveItem=` and `TakeItem=`. The test that offers the commands of each profile compares them with the table of that profile and with the docs entries, so a command cannot carry the docs of another dialect's table. The kind of each command stays in the commands datasets. The `[Options]` and `[Language]` names come from the compiler's catalog, and `CommandDocsPerDialectTests` holds the docs of each dialect to it (corrected in the third review's finding 11). |
| R13 | should-fix (important) | Only two tests that need files of one machine pin the stable sort, so CI runs no test that does. | Fixed in the same commit. The `CommandOrder` golden has two `FMV=` lines and a lower key behind them, and fails when the stable sort is off. |
| R14 | should-fix (important) | Those tests write the owner's personal folder into the code, which a merge keeps in the history. | Fixed in the commit "Remove references to private reference sources". The two tests and their helpers are removed, so no file of the branch names the folder or the private sources the tests read. Earlier commits of the branch still hold the text. |
| R15 | should-fix (important) | The console host chooses the options by comparing the dialect with `Trng`, which a later TRNG-CE dialect would miss, and it takes a number or a list as a dialect name. | Fixed in the same commit as R11. `IrisScriptCompilerOptions.HasNgLayer` tells the host which options to build. The dialect is a name, so a number or a list fails, and a switch after `--dialect` reports the missing value. The error for `--main-language` says that a classic compile publishes every language. The banner stays, because it is the banner of the compiler for every dialect. |
| R16 | nit | `DialectDataGuardTests` looks for `Tr5` alone, in three projects, and exempts whole files that hold logic. | Fixed in the same commit as R11. `DialectDataGuardTests` scans the four product projects for every member of `IrisScriptDialect` and `ClassicCommandSet`, the static rules and profiles, a cast and the names as text, and exempts the declaration files alone. Control tests run the scan on samples that branch and on the lines of data. |
| R17 | nit | The TR5 round trips prove the opcodes and the sizes, not the meaning. The decoder reads the lens flare, the count of file names and the extensions differently from the engine. | Fixed in the same commit. The decoder reads the count of file names as a byte, the extensions from slots of five bytes and the first and third lens flare coordinate of TR5 as unsigned, and the class summary says that a round trip proves layout and sizes, not meaning. |
| R18 | nit | Three TRNG messages for an unknown command are worded anew, where rule 3 lets a message gain only a suggestion. | Accepted by the owner. The three messages say that the command is a command of another dialect. |
| R19 | nit | TR5 messages name `script.exe`. | Fixed in the same commit. `CompilerName` is gone with the messages that used it. |
| R20 | nit | A wrong opcode in a test comment, the swapped holders of `ResidentCut=`, and the TR5 table of the TR4 page. | Fixed in part. The comment of the TR5 round trip names the opcode of the key that the test uses, and the TR5 table of the page is rewritten. The holders of `ResidentCut=` stay, because they are on `develop`, and a change would reword a TRNG message. |
| R21 | nit | CSharpier flags 21 more files than on `develop`. CI does not run it. | Not changed. CI does not run CSharpier, and `develop` has files that it flags. |
| R22 | nit | TR5 offers `Train=` beside `Office=`, every dialect colors `ENABLED` as a constant, and the reader takes a number as a dialect name. | Fixed in the commit "Document the one reading, ask the profile for catalogs and switches (TR4 review R4 to R22)". TR5 completion no longer offers the `Train=` alias beside `Office=`, and the reader of the reference data takes no dialect name any more. `ENABLED` and `DISABLED` stay constants of every dialect, which is harmless. |
| R23 | nit | The TR5 delta copies whole entries to change one field. | Fixed in the same commit. The delta states `Overrides` over the base entry, and `Replaced` is gone. |
| R24 | nit | The probes found more inputs that the dialect reads unlike `script.exe`, such as `Horizon=ENABLED` and `Level= DATA\L1.TR4, 110`. Finding R1 makes them moot. | Recorded. The rows are moot, because the dialect no longer follows the reading of `script.exe`. The table of the page [Moving from script.exe](docs/TR4-DIALECT.md#moving-from-scriptexe) lists the differences that remain. |

## 2026-11-23 (third review): the syntax kernel, the command catalog and the rename, af5685d..9366e69

The review covered the TR4 and TR5 follow-ups, the syntax kernel and the project environment, the complete command catalog,
the one `CreateDefaults` and the rename to IrisScript. The rename was spot-checked, not read file by file.

The reviewer checked the branch in five ways:

- The build with `-p:StanzaRepoRoot=none` is clean, and 2312 tests pass on net8.0 and on net10.0, with 9 skipped. The run
  includes the `Parity` and `Tr4Parity` categories that the parity scripts filter.
- The reading rules of the compiler and the language service were compared at each call into `Kernel/Syntax`, and the
  journal replay of `ProjectEnvironment` was traced through `NgStage`, `ScriptAnalyzer` and `IrisScriptEnvironment`.
- Probe compiles confirmed findings 2, 3 and 10. The probe tests were deleted afterwards.
- The codes of the rename were compared as multisets: the 211 `TRNGnnnn` codes of the parent are the 211 `IRISnnnn` codes
  of HEAD, with the same counts. No old project name, namespace or code is left, the embedded resource names match their
  loaders, and every relative link of the pages resolves.
- The diffs and the commit messages of the range were searched for references to game engine sources. There is no hit.
  The `Module1.bas` and `MioModulo.bas` citations name the VB6 scripter that the TRNG dialect ports, not a game source.

Checked and correct: the `[Level]` `Cut=` delta of TR5 (0 to 44) stays out of the `[PCExtensions]` and `[PSXExtensions]`
`Cut=`; the "command of another dialect" message is section-aware; the journal records each diagnostic once and replays it in
the order a compile reported it; `IsCurrent` compares the dialect, the three paths and a stamp taken before the read; the
include nesting limit counts alike in `ScriptSourceLoader` and `IrisScriptProjectFiles`; no caller or page names a removed
factory; the dialect names, `[ExtraNG]`, NG Center and the file names survived the rename.

The branch was ready for the owner's review with findings 1 to 6 open. None of them was a blocker, and none changes a TRNG output.
The commits that follow the review fix all 15 findings, and the owner renamed the console host to `irisc` in the same step.

| Id | Severity | Summary | Status |
| --- | --- | --- | --- |
| 1 | should-fix | The compiler reads an `#INCLUDE` name from the normalized line (`ScriptSourceLoader.cs:361-362`), which collapses runs of spaces and turns a tab into a space, and the language service reads it from the raw text (`ScriptDocumentParser.cs:198-218`), which `LinkProvider.cs:59` then trims. With `#INCLUDE "Levels  A.txt"` (two spaces) or a tab in the name, the compiler opens `Levels A.txt` while the link, the project walk of `IrisScriptProjectFiles` and `KindOf` follow `Levels  A.txt`. `#INCLUDE " A.txt"` is `" A.txt"` for the compiler and `A.txt` for the service. Both readers call `IncludeName.Read`, but on different texts, so the kernel does not hold the rule it claims to. | Fixed in the commit "Read the name of an #INCLUDE as the compiler opens it, in the compiler and the service". `IncludeName.TextIn` is the one reading of the name, with runs of blanks collapsed and tabs turned into spaces, and the compiler, the service parser, the link provider, the include graph and `KindOf` all ask it. The link provider keeps the name as it is, so `#INCLUDE " A.txt"` is `" A.txt"` in both. Tests compile `#INCLUDE "Levels  A.txt"` and `#INCLUDE "Levels<tab> A.txt"` and follow the same file in the link, the graph and `KindOf`. |
| 2 | should-fix | An unknown command of `[Language]` (`LanguageSectionBuilder.cs:52-53`) or of an extension section (`ExtensionsSectionBuilder.cs:71`) reports IRIS3040 without a suggestion, while `[Options]` and `[Level]` go through `UnknownCommands.Report`. TR4 `[Language] Fil=` gives no "did you mean `File=`", and TR5 `[PCExtensions] FMW=` none for `FMV=`, though the catalog now lists both sections. | Fixed in the commit "Suggest a command in the language and extension sections, and only one the section takes". `LanguageSectionBuilder` and `ExtensionsSectionBuilder` take the gate of the run and report an unknown command through `UnknownCommands.Report`, so TR4 `[Language] Fil=` and TR5 `[PCExtensions] FMW=` get their suggestion, and a classic dialect words the error as in the other sections. A TRNG message of these two sections gains a suggestion and changes in no other way. |
| 3 | should-fix | The delta suggestion is not tied to a section: `CommandSuggestions.cs:21` asks `ClassicCommandTable.TryGetSuggestion` for the whole table. TR5 `[Options] LoseItem=` says "did you mean `TakeItem=`?", and following the advice gives a second error, because `TakeItem=` is a `[Level]` and `[Title]` command. The suggestion should count only when it is among the section's candidates. | Fixed in the same commit. `CommandSuggestions.Suggest` counts the suggestion of the delta only when it is among the candidates of the section, so TR5 `[Options] LoseItem=` gets none, and a test pins it. |
| 4 | should-fix | `SharedCommandDocs_AreTheSameInEveryDialectThatHasThem` (`CommandDocsPerDialectTests.cs:121-143`) holds every shared entry byte-equal in the three files, so a dialect cannot be documented on its own. `commands.tr5.json:230` and `:484` document `Key=` and `Puzzle=` as `{1-12}`, though the TR5 catalog takes 8, and the correct TR5 text fails the test. The three files are about 690 lines each and kept identical by a test. A shared file with per-dialect overrides, or a test limited to commands that no delta touches, would remove the copy. | Fixed in the commit "Document each dialect as the base docs plus an overlay, and make the reference name its dialect". `commands.json` holds the entries of TR4 once, and `commands-overlay.trng.json` and `commands-overlay.tr5.json` hold what each dialect adds, removes or changes, under a schema of their own. `CommandDocsReader` merges them, and an overlay entry that names a base command states only the fields that differ. The TR5 overlay gives `Key=` and `Puzzle=` the range 1-8 and `Cut=` the range 0-44. The merged docs equal the old files except for those, the `[Level]` syntaxes of finding 5 and the order of the TR5 commands, which is by name now. `SharedCommandDocs_AreTheSameInEveryDialectThatHasThem` is gone. Tests hold the merged docs to the catalog, hold an overlay to repeat no base entry and to name no command its dialect lacks, and pin the TR5 range. |
| 5 | should-fix | `SettingDocs_CoverEveryCommandOfTheOptionsLanguageAndExtensionSections` skips `[Level]` (`CommandDocsPerDialectTests.cs:92`), so the `Level` element of `s_commandSections` is dead and no test needs a `[Level]` syntax. The `Cut` entry of all three files has only the `[PCExtensions]` and `[PSXExtensions]` syntaxes (`.TR4`, `.CUT`), so hover on a `[Level]` `Cut=` shows the extension syntax, and an entry with no syntaxes passes. | Fixed in the same commit. The coverage test takes every command of `[Level]` too, and a second test fails for a classic command with no syntax at all. `Cut=` has a `[Level]` syntax of its own (0-31, and 0-44 for TR5), and `NoLevel=`, `Pulse=` and `StarField=` have the switch syntax that the compiler reads, which the coverage test needed. |
| 6 | should-fix | `IrisScriptReference.Load` defaults to `IrisScriptDialect.Trng` (`IrisScriptReference.cs:103`), and `GetCommands` never compares the reference's dialect with the service's. `new IrisScriptLanguageService(Tr4).GetCommands(IrisScriptReference.Load(path))` takes the TRNG docs, which have no `Weather=`, so TR4 completion drops a TR4 command. `CreateDefaults` now requires the dialect; `Load` should too, or `GetCommands` should reject a mismatch. | Fixed in the same commit. `IrisScriptReference.Load` takes the dialect with no default, and `IrisScriptLanguageService.GetCommands` throws an `ArgumentException` for a reference of another dialect. Tests show that a TR4 service keeps `Weather=` with the TR4 reference and rejects the TRNG one. |
| 7 | nit | `OptionsSectionBuilder.TryAddOption` (`OptionsSectionBuilder.cs:105`) sends every option that is no flag and not `InputTimeOut=` to `TrySetSecurity`, and the keys `"InputTimeOut="` and `"Security="` are literals there. A new number option in the catalog is parsed and stored as `Security=` with no error. | Fixed in the commit "Read each option of [Options] by name, and fail for one the builder does not read". `TryAddOption` reads `InputTimeOut=` and `Security=` by the catalog constants and throws for any other option that is no flag, and a test adds every option of the catalog. |
| 8 | nit | The service keeps a second whitespace rule: `ScriptLexer.SkipBlanks` and `ScriptLexer.TrimEnd` (space and tab) beside the kernel's `ScriptLineLexer.SkipWhiteSpace` and `TrimEnd` (`char.IsWhiteSpace`). `ScriptDocumentParser` uses the kernel's and `LanguageDocumentParser.cs:25-26` the service's, under the same name. The guards do not see it: `EachParser_AsksTheKernelForItsRules` checks that a file names a kernel type, not that it uses no rule of its own, and `RuleLiterals_AreWrittenInTheSyntaxKernelAlone` matches whole string literals, so `"#include "` or a Ctrl-Z character literal outside the kernel passes. | Fixed in the commit "Ask the kernel what a blank is, and guard the reading rules against a copy". The blank of a line, a space or a tab, lives in `ScriptLineText` (`IsBlank`, `SkipBlanks`, `TrimBlanksEnd`, `TrimBlanks`, `TrimBlanksStart` and `SplitWords`). The service parsers, the language parser and the include loader ask it. The compiler of the language files trims by space and tab, so the service could not take the kernel's white-space versions without leaving the compiler. `SyntaxKernelGuardTests` fails for a line-scanning helper declared outside `Kernel/Syntax`, and for a space or tab character in the parsers of the service. It fails for a literal that is a rule with blanks around it, and for the end mark as a character or inside a string, which a control test shows. The first two guards were seen failing on the old tree. |
| 9 | nit | The remarks of `EndOfFileMark` say a host takes the cut there, but the type is internal, so TombIDE cannot, and `IrisScriptDocument.Parse` keeps a Ctrl-Z as text. `IrisScriptProjectFiles.ReadText` reads files from disk without the cut, so a legal trailing Ctrl-Z ends up in the last line of the service's parse of an included file. | Fixed in the commit "Cut the files of the project walk at the first Ctrl-Z, as the compiler does". The compiler cuts the files it reads, so `IrisScriptProjectFiles` cuts them too, on disk and in the overlay, and the remarks of `EndOfFileMark` say who cuts. `IrisScriptDocument.Parse` takes the text an editor holds and keeps a Ctrl-Z as text. |
| 10 | nit | `CreateDefaults` keeps a `mainLanguage` for TR4 and TR5 without a note, though the compile ignores it and the CLI rejects `--main-language` there. A blank engine folder resolves the script folder against the current directory and fails only in `Validate`. Neither overload documents its `ArgumentNullException`, and the remarks of `MainLanguage` and `DeterministicSeed` (`IrisScriptCompilerOptions.cs:63`, `:73`) say "A TR4 run ignores it", which holds for TR5 too. | Fixed in the commit "Reject a main language and a blank engine folder in CreateDefaults, and document its exceptions". `CreateDefaults` throws an `ArgumentException` that names `mainLanguage` for a dialect that publishes every language, which matches the TR4 and TR5 language rules and the console host, and for a blank engine folder. Both overloads document their exceptions, and the remarks of `MainLanguage` and `DeterministicSeed` say TR4 and TR5. |
| 11 | nit | `ClassicCommandCatalog.Names` (`ClassicCommandCatalog.cs:114`) lost its last caller in 05f749a, and `SetsWith` (`:144`) has none. `CONTRIBUTING.md:219` still says the coverage test compares with `ClassicCommandCatalog.Names`, and the status of R12 above still says the `[Options]` and `[Language]` names stay in `commands.json`. | Fixed in the commit "Remove the command catalog members that nothing calls". `Names` and `SetsWith` are gone, and `CONTRIBUTING.md` and the status of R12 say what the tests compare with now. |
| 12 | nit | `ClassicCommandTable` applies `Removed`, `Overrides` and `Renamed` (`ClassicCommandTable.cs:46-76`) to `[Level]` commands alone and ignores a key that names none, so a typo such as `"Cut ="` or a key of an `[Options]` command changes nothing and no test notices. | Fixed in the commit "Fail when a delta of the command catalog names no command". `ClassicCommandTable.Compose` throws for a removed, overridden or renamed name that is no `[Level]` command of the base table, and for a suggestion that names no command of the composed table. The tables are composed when the catalog is first used, so a typo fails every compile at once, and a test pins each case. |
| 13 | nit | `DialectDataGuardTests.cs:93` now exempts any `CreateDefaults(IrisScriptDialect.X,` line of production code, which no production file needs, so a host that hard-codes a dialect there passes the guard. | Fixed in the commit "Stop the dialect guard from exempting CreateDefaults lines". The exemption keeps `CommandLineParser.CreateOptions(IrisScriptDialect.X,`, which the interactive prompt of the console host needs, and a control test fails for a `CreateDefaults` line that names a dialect. |
| 14 | nit | The summary of `IrisScriptEnvironment.IsCurrent` names "the same three paths" and leaves out the dialect, which `ProjectEnvironment.IsCurrent` compares. | Fixed in the commit "Name the dialect among what IrisScriptEnvironment.IsCurrent compares". |
| 15 | nit | The rename left text to fix. The arrow of the diagram in `docs/ARCHITECTURE.md:25-27` no longer points at `IrisScript.Core`. "a `IRIS8xxx`" (`docs/LANGUAGE-SERVICE.md:166`) and "a IRIS2006" and "a `IRIS9001`" in this page take "an". `README.md:6` calls the TRNG dialect the port of the VB6 compiler. The commit also rewords user-visible text, the log header "IrisScript Compiler" and the CLI banner, and reflows two pages, which its message does not mention. | Fixed in the commits "Fix the text that the rename to IrisScript left" and "Name the console host irisc". The diagram, the articles and the README wording are fixed, including two articles in this file. `docs/differences/console-host.md` names the banner and the log header that the rename changed, since the project has no changelog. The owner decided the new name of the console host: the executable is `irisc`. |

Outside this repository, Tomb Editor still references the `TRNGScriptCompiler` projects, the `classicscript.tmLanguage.json`
grammar, the `source.classicscript` scope and `TRNGnnnn` codes in its tests, so the pin bump to this branch needs a change
there in the same step.

## 2026-11-23 (fourth review): the fixes of the third review and the name `irisc`, e254d5f..a29ee96

The review covered the 14 commits that fix the 15 findings of the third review and rename the console host to `irisc`.

The reviewer checked the range in six ways:

- The build with `-p:StanzaRepoRoot=none` is clean, and 2364 tests pass on net8.0 and on net10.0, with 9 skipped.
  `Run-Parity.ps1` passes 51 of 51 and `Run-Tr4Parity.ps1` 19 of 19 on each framework. The scripts take no switch for
  Stanza, so they ran with `StanzaRepoRoot=none` in the environment: with the `..\Stanza` checkout of that machine they stop on
  276 `ZA` findings, all in `IrisScript.Tests`, most in files that the range does not touch. CI has no Stanza checkout.
- Each finding was traced through the code that its status names. `IncludeName.TextIn` is the one reading of an `#INCLUDE` name:
  the compiler, the service parser, the link provider, and through it the include graph and `KindOf`, ask it, and on the
  normalized line of the compiler it changes nothing.
- A script merged `commands.json` with each overlay by the rules of `CommandDocsReader.Merge` and compared the result with the
  three files of e254d5f field by field. They are equal except for the intended edits: the `[Level]` syntax of `Cut=` (0-31,
  0-44 for TR5), the switch syntax of `NoLevel=`, `Pulse=` and `StarField=`, `{1-8}` for TR5 `Key=` and `Puzzle=`, and the order
  of the TR5 commands. The sections and the topics are equal, and the order of TRNG and TR4 is unchanged.
- Read against the parent tree, the new guards of `SyntaxKernelGuardTests` match the old `ScriptLexer.SkipBlanks`, `TrimEnd` and
  `IsBlank` and the tab test of `LanguageDocumentParser`, and they pass on HEAD. The `[ExtraNG]` blank-line test that replaced `text.Contains('\t')` gives
  the same answer for every line of spaces and tabs.
- Probe compiles with the built `irisc` confirmed finding 1 below. The probe folders were deleted afterwards.
- The diffs and the commit messages of the range were searched for references to game engine sources. There is no hit.
  The remaining `NG_Scripter` text is the repository URL, the
  `Original Compiler/Progetti/NG_Scripter` paths of the VB6 sources and the comment of the Quirks fixture.

Checked and correct: the project walk cuts its files at the first Ctrl-Z on disk and in the overlay; `ClassicCommandTable.Compose`
throws for a removed, overridden or renamed name that is no `[Level]` command, and for a suggestion that names no command, and the
static table makes that fail on first use; `OptionsSectionBuilder` reads its two options by the catalog constants and throws for a
third; `CreateDefaults` rejects a blank engine folder and a main language of TR4 and TR5, and the console host rejects both before
it calls it; `GetCommands` rejects a reference of another dialect; the delta suggestion counts only among the candidates of the
section; the overlay schema has `additionalProperties: false` at every level, so a misspelled field fails the schema test instead
of being skipped by the reader; the exe rename reaches the csproj, the CI smoke step, the release package and title, the usage
and version text, and the pages.

The branch is ready for the owner's review once finding 1 is decided. It changes no TRNG output.

| Id | Severity | Summary | Status |
| --- | --- | --- | --- |
| 1 | should-fix | `LanguageSectionBuilder.cs:51` and `ExtensionsSectionBuilder.cs:73` now report through `UnknownCommands.Report`, whose classic branch assumes a section that the NG layer extends (`UnknownCommands.cs:36-42`, `:61`). No dialect has an NG command in `[Language]`, `[PCExtensions]` or `[PSXExtensions]`, so for TR4 and TR5 there the error is no feature of another dialect. TR4 and TR5 `[Language] Plugin= 1, Plugin_trng, IGNORE` reports "The command Plugin= is not available in TR4" (`IRIS3045` through `DialectGate.Require`), while TRNG reports the same line as an unknown command of `[Language]` (`IRIS3040`), so the advice to switch dialect is wrong. `[Language] Zebra= 1` (TR4) and `[PCExtensions] Zebra= .X` (TR5) report `IRIS3045` with "an NG command needs a dialect that has the NG layer". The suggestions are right. The `Plugin=` branch, the `IRIS3045` code and the NG wording should apply only to the sections where the NG layer adds commands, and these three sections should report `IRIS3040` with the section message and the suggestion in every dialect. The codes freeze at the merge. | Fixed in the commit "Report a command as not available only where another dialect has it in the section". `IRIS3045` is now reported for a command that another dialect has in that section and for no other name. `UnknownCommands.Report` asks the classic catalog of each other dialect, and for an NG command it asks a probe that the analysis gives a dialect without the NG layer. The probe reads the NG definitions of the constants file of the options, or the one beside the application, once and only when the first unknown command asks, so a script with no such command reads no file, and a missing file leaves every NG name unknown. The probe follows `NgParser`: an options-only command stands in `[Options]`, a title-only command in `[Title]`, and any other in `[Level]` and `[Title]`. Every other unknown command, in every section and dialect, is `IRIS3040` with the message of its section and its suggestion, so TR4 `[Language] Zebra=`, TR5 `[PCExtensions] Zebra=` and TR4 and TR5 `[Language] Plugin=` read as TRNG reads them. The `Plugin=` branch is gone from `UnknownCommands`: `OptionsSectionBuilder` words a `Plugin=` line of a dialect without plugins as it words `ImportFile=`, in `[Options]` alone. The message "is not a TR4 command; ..., because an NG command needs a dialect that has the NG layer" is gone with `ScriptCommandMessages.NotACommandOf`, and an NG command reads "The command Customize= is not available in TR4; it is a TRNG command". TRNG keeps `IRIS3040` and its message for a command that only a classic dialect has, such as `Weather=`, so no TRNG output changes. Tests hold each dialect and section (`UnknownCommandsTests`, `ClassicUnknownCommandTests`, `NgCommandSectionTests`), and the TR4 and TR5 compile tests word the new messages. The TR4 page and the architecture guide say that the error reads the constants file. |
| 2 | nit | The guards of finding 8 of the third review see the three service parsers alone. `ServiceParsers_WriteNoBlankCharacterOfTheirOwn` (`SyntaxKernelGuardTests.cs:134`) reads character literals of `ScriptDocumentParser`, `LanguageDocumentParser` and `ScriptLexer`, and `LineScanningHelpers_AreDeclaredInTheSyntaxKernelAlone` (`:111`) matches method declarations by nine names, so a local function or another name passes. `ScriptCommandLine.ReadsAs` (`ScriptCommandLine.cs:68-86`) still collapses runs of spaces and tabs by its own copy of the rule of `ScriptLineText.Collapse`, and neither guard sees it. | Fixed in the commit "Ask the kernel for the collapse of blanks in ScriptCommandLine, and guard every member that names both blanks". `ScriptCommandLine` compares an argument as written with the normalized one through `ScriptLineText.CollapseBlanks`, the rule that `IncludeName.TextIn` asks too, and its own copy (`ReadsAs`) is gone. `BlankRules_AreWrittenInTheSyntaxKernelAlone` fails for any member of the four library projects outside `Kernel/Syntax` that names both a space and a tab as character literals, whatever form it takes, so a local function or another name no longer passes. Three files are exempt with their reasons: `ObjectsHCatalog` (the whitespace of a C header), `NgCommandCatalog` (a definition names its command without a blank) and `SourceLocation`, whose `ForWord` splits words by spaces and tabs in `Kernel/Diagnostics`, a layer that may not reference `Kernel/Syntax`. A control test pins each form of the pair (the old `ReadsAs` body, a pattern, a comparison, a trim and a collection) and a member that names one blank alone. The guard was seen failing on the old tree with "IrisScript.Core/Model/ScriptCommandLine.cs: ReadsAs at line 68", and it passes after the fix. `EachParser_AsksTheKernelForItsRules` now expects `ScriptCommandLine` to name `ScriptLineText`. |
| 3 | nit | An overlay field replaces the whole field of the base, so the TR5 overlay copies the `[PCExtensions]` and `[PSXExtensions]` syntaxes of `Cut=` (`commands-overlay.tr5.json:6-29`) to change the `[Level]` one, and copies the eight parameter labels of `Key=` and `Puzzle=` to change one range. A later fix of those parts in `commands.json` reaches TRNG and TR4 and not TR5, and `Overlay_RepeatsNoBaseEntryUnchanged` compares whole fields, so it does not notice. A test that a replaced syntax list keeps each base syntax of another section unchanged would hold it. | Fixed in the commit "Merge an overlay entry by the part it changes, and fail for a part it copies". The finer merge keeps the reader simple, so it replaces whole-field replacement. A syntax of an overlay entry replaces the base syntax of its section alone, a subcommand the base subcommand of its name alone, and a parameter that carries `at` the base parameter at that index alone, while a list of parameters without `at` still replaces the list of its syntax and a syntax that leaves out its parameters keeps the base ones. The text of a syntax is one string, so an overlay still states it in full. The merge fails for two syntaxes of one section, parameters with and without `at`, an `at` outside the base list, and an `at` where the base has no syntax or no command to change. The TR5 overlay drops the `[PCExtensions]` and `[PSXExtensions]` syntaxes of `Cut=`, and `Key=` and `Puzzle=` state `{ "at": 0, "label": "{1-8}" }` where they copied eight labels. The schema of the overlay has an `overlayParameters` definition with `at`, and the base schema has none. `Overlay_RepeatsNoBaseEntryUnchanged` now fails for a repeated kind, description, syntax of a section, subcommand or parameter, including a list that restates the base parameters to change one of them, and a control test pins each form. It was seen failing on the old overlay with the extension syntaxes of `Cut=` and seven parameters each of `Key=` and `Puzzle=`. A scratch dump of the merged docs of TRNG, TR4 and TR5 is byte-identical before and after the change. |

## 2026-11-23 (fifth review): the fixes of the fourth review, 95b5e59..fc0c950

The review covered the three commits that fix the three findings of the fourth review.

The reviewer checked the range in five ways:

- The build with `-p:StanzaRepoRoot=none` is clean, and 2420 tests pass on net8.0 and on net10.0, with 9 skipped.
  `Run-Parity.ps1` passes 51 of 51 and `Run-Tr4Parity.ps1` 19 of 19 on each framework, with `StanzaRepoRoot=none` in the
  environment.
- In a scratch worktree the production files of each fix were put back to 95b5e59 under the new tests. With the old
  `UnknownCommands`, `ScriptAnalyzer`, `ScriptParser` and section builders, 19 tests fail, among them every test of
  `ClassicUnknownCommandTests` but `Compile_Tr5CommandInATitleOfTr4_SaysThatTr5HasIt`, which pins behavior that was already
  right. The new `UnknownCommandsTests` and `NgCommandSectionTests` do not compile against the old signatures. With the old
  `ScriptCommandLine`, `BlankRules_AreWrittenInTheSyntaxKernelAlone` fails with "ReadsAs at line 68". With the old TR5 overlay,
  `Overlay_RepeatsNoBaseEntryUnchanged (Tr5)` fails. The new merge tests do not compile against the old reader, which has no
  `at`. The scratch worktree was removed afterwards.
- The probe of finding 1 was traced through `ScriptAnalyzer.TakesNgCommandOf` (`ScriptAnalyzer.cs:103-111`) and
  `ChooseEnvironment` (`:120-123`). It takes the environment that the host loaded when `IsCurrent` holds, and otherwise the one
  reading of `ProjectEnvironmentLoader`, which already reads the shipped constants file for a dialect without the NG layer
  (`EnvironmentPaths.EffectiveConstantsFilePath`) so the editor knows the NG names. The loader writes only to its journals, and a
  TR4 or TR5 run replays none of them, so the read adds no diagnostic and no log line. A malformed definition stays in the
  journal, and `ConstantsFileReader` catches the file faults. Only `UnknownCommands.Report` calls the probe, and it does so only
  for the TRNG profile, so a script that compiles never reads the file, and no output byte can change. The `Lazy` runs once per
  analysis in its thread-safe default mode, and a host that passes a current environment reads nothing again.
- The merged docs were compared by hand with the base. The TRNG overlay changes no base command, and the TR5 overlay changes
  `Cut=`, `Key=` and `Puzzle=` alone. Per part, the merge gives the same syntaxes in the same order and the same labels as the
  old whole-field copies. No base command has two syntaxes of one section, which the merge by section would need.
- The diffs and the commit messages were searched for references to game engine sources. There is no hit.

The design of finding 1 is sound, and it already takes the environment that the dialect profile loads: the probe asks
`ChooseEnvironment`, the same choice the NG stage of TRNG makes, so the language service path reads nothing twice. A TR4 or TR5
line that names an NG command reports `IRIS3045` when a constants file can be read and `IRIS3040` when none can. That is an error
either way, and the TR4 page says so. No cleaner option was found.

Checked and correct: TRNG keeps its codes and messages, because `takesNgCommand` is `null` there and the classic catalogs of
TR4 and TR5 answer as before; `Plugin=` reaches `DialectGate.Require` only in `[Options]`, and `Require` reports nothing for a
dialect with plugins; `[Language]` and the extension sections give no probe, and `Takes` answers `false` for them; for an argument
within one physical line, `ScriptLineText.CollapseBlanks` gives what the old `ReadsAs` compared with; a subcommand of an overlay cannot
carry `at`, because the schema gives it the base `parameters` definition.

The branch is ready for the owner's review. The three findings below are nits, and none changes an output or a diagnostic.

| Id | Severity | Summary | Status |
| --- | --- | --- | --- |
| 1 | nit | `NgCommandCatalog.Takes` (`NgCommandCatalog.cs:34-46`) is a second copy of the section rules of `NgParser.AdmitToSection` (`NgParser.cs:150-179`): the word form of `TriggerGroup=`, `IsOptionsOnly` and `NgCommandPolicies.IsTitleOnly`. `Takes_FollowsTheSectionsTheNgParserAdmits` (`NgCommandSectionTests.cs:11-26`) compares `Takes` with rows written by hand, not with the parser, so a drift passes. If a policy gains a rule, for example a command of `[Level]` alone, `AdmitToSection` rejects TRNG `[Title] X=` while a TR4 `[Title] X=` still reads "it is a TRNG command". One rule that both ask would hold them together, such as a method on `NgCommandDefinition` that returns the section fault (none, word form, options only, title only, level or title only), which `AdmitToSection` words and `Takes` compares with none. A test that runs each definition of the shipped constants file in `[Options]`, `[Title]` and `[Level]` through a TRNG parse and through `Takes` would do instead. | Fixed in the commit "Ask one rule for the sections an NG command is admitted to". `NgCommandDefinition.FaultIn` returns an `NgSectionFault` (none, word form, options only, title only, level or title only) in the order the parser reported them, and it is the one owner of the rule. `NgParser.AdmitToSection` words each fault with the same code and message as before, and `NgCommandCatalog.Takes` compares the fault of `[Options]`, `[Title]` and `[Level]` with none, so a policy that gains a rule reaches the parser and the TR4 and TR5 probe together. `EveryShippedDefinition_IsTakenInASection_ExactlyWhereTheNgParserAdmitsIt` runs every definition of the shipped constants file through `NgParser.Parse` and through `Takes` in the three sections and requires one answer, and it was seen failing when `Takes` was changed for `[Level]` alone. No diagnostic or output changes. |
| 2 | nit | The reason for the `SourceLocation` exemption (`SyntaxKernelGuardTests.cs:125`) is true: `Kernel/Diagnostics` may reference no other Kernel folder (`docs/ARCHITECTURE.md:67`). It does not make the copy necessary, though. The only callers of `ForWord` (`SourceLocation.cs:35-59`), `DefineRecorder` and `PluginDefineRegistry`, split the line with `ScriptLineText.TrySplitDefine` and then let `ForWord` split it again by its own blank rule to find the column. A word-span helper in `ScriptLineText`, which these callers already reference, and a plain span constructor of `SourceLocation` would put the rule where it belongs and remove the exemption. The exemptions name whole files, so a second blank rule added later to `SourceLocation.cs` or `NgCommandCatalog.cs` would pass the guard unseen. | Fixed in the commit "Find the word of a #DEFINE line in the kernel, and exempt the blank guard by member". `ScriptLineText.FindWord` finds the start and the length of the word at an index by the kernel blank rule, `DefineRecorder` and `PluginDefineRegistry` pass that span to the new plain `SourceLocation.ForSpan`, and `SourceLocation.ForWord` with its own copy of the blank rule is gone, so `Kernel/Diagnostics` keeps no rule of a blank and references nothing new. The marked columns and lengths are unchanged, and the span test (`ForSpan_OfAWordFound_MarksTheWordAtItsIndexOrTheWholeLine`) keeps every row of the old `ForWord` test. The `NgCommandCatalog` exemption needed no reason any more: the check that a definition name holds no blank asks `ScriptLineText.IsBlank`. The only exemption left is `ObjectsHCatalog.ParseEnum`, and an exemption now names a path and a member (`s_blankPairExemptions`), so a second blank rule added to `ObjectsHCatalog` or to any other file is caught. `BlankRuleExemption_CoversTheNamedMemberAlone` pins it with two members of one exempt file, of which only the exempt one passes. No diagnostic or output changes. |
| 3 | nit | The claims "a script with no unknown command reads no file" and "a missing file leaves every NG name unknown" are held by the code alone. `NgCommand_WhenTheDefinitionsAreMissing_IsAnUnknownCommand` passes a stub `(_, _) => false`, and no test compiles a TR4 script whose constants file cannot be read, or shows that the probe stays unread for a clean script. A change that loads the environment eagerly would pass every test. `docs/TR4-DIALECT.md:23` also names only the file beside the application, while `EffectiveConstantsFilePath` takes the path of the options first. A library host can set that for TR4, though the console host rejects `--constants` there. | Fixed in the commit "Pin that a clean TR4 or TR5 script reads no constants file, and that a missing one leaves NG names unknown". `ConstantsFileProbeTests` holds both claims through the seams that exist, with no hook added to the production code. A TR4 or TR5 analysis names a missing constants file in a folder that nothing else touches, and the resolver of the run lists that folder only when something resolves a name in it: the analysis of a script with an NG command lists it once, the analysis of a clean script adds no listing, so the probe stays unread (`Analyze_ScriptWithNoUnknownCommand_NeverReadsTheConstantsFile`). The test fails when the `Lazy` of `ScriptAnalyzer.TakesNgCommandOf` is forced eagerly, which no test failed before. `Compile_WhenTheConstantsFileIsMissing_LeavesNgNamesAsUnknownCommands` compiles the same script with the shipped file, which gives `IRIS3045`, and with a path to a file that does not exist, which gives `IRIS3040` "Unknown command for [Level] section: Customize=", the file the real read finds missing, not a stub. `docs/TR4-DIALECT.md` now says that the file of `ConstantsFilePath` wins when a library host sets it, and that the file beside the application serves when the options name none, and it no longer says that a TR4 compile reads no constants file. |

## 2026-11-23 (sixth review): the fixes of the fifth review, 9ae5aa5..a802374

The review covered the three commits that fix the three nits of the fifth review.

The reviewer checked the range in four ways:

- The build with `-p:StanzaRepoRoot=none` is clean, and 2426 tests pass on net8.0 and on net10.0, with 9 skipped.
  `Run-Parity.ps1` passes 51 of 51 and `Run-Tr4Parity.ps1` 19 of 19 on each framework, with `StanzaRepoRoot=none` in the
  environment.
- `NgCommandDefinition.FaultIn` was read against the four checks that `NgParser.AdmitToSection` held at 9ae5aa5. The faults come
  in the same order with the same codes and messages, and `Takes` gives the old answer for `[Options]`, `[Title]` and `[Level]`
  for every definition that is not both options-only and title-only, which no shipped definition is. `AdmitToSection` still runs
  before anything else in `NgParser.Parse`, so `EveryShippedDefinition_IsTakenInASection_ExactlyWhereTheNgParserAdmitsIt` sees
  the fault of every definition. No other copy of the rule is left in the library projects.
- `ScriptLineText.FindWord` is the old `ForWord` loop with `SkipBlanks` and `IsBlank`, which name the same two characters, and
  each of the eight call sites passes the same line, index and word as before. No reference to `ForWord` is left. The check of a
  definition name gives the old answer, because `IsBlank` is the old pair. The guard now exempts `ObjectsHCatalog.ParseEnum` alone,
  and it passes on HEAD.
- Mutation for the missing file: the `Lazy` of `ScriptAnalyzer.TakesNgCommandOf` was changed to fall back to the shipped constants
  file when the file of the options did not load. `Compile_WhenTheConstantsFileIsMissing_LeavesNgNamesAsUnknownCommands` fails for
  TR4 and TR5 (`IRIS3045` where it expects `IRIS3040`), and `ClassicUnknownCommandTests` and `UnknownCommandsTests` still pass, so
  the new test is the one that holds the claim. The file was restored afterwards. `docs/TR4-DIALECT.md` now matches
  `EnvironmentPaths.EffectiveConstantsFilePath`, and `docs/ARCHITECTURE.md` already stated the lazy read.

Verified. The three fixes are correct and complete, they change no diagnostic and no output, and no new finding was made.
The branch is ready for the owner's review.

## 2026-11-23 (seventh review): string labels, 2a04f48..cfea3ac

The review covered the two commits that stop the PD-59 tag warning for a string label such as `QuestItem1:`.

The reviewer checked the range in five ways:

- The build with `-p:StanzaRepoRoot=none` is clean, and 2434 tests pass on net8.0 and on net10.0, with 9 skipped.
  `Run-Parity.ps1` passes 51 of 51 and `Run-Tr4Parity.ps1` 19 of 19 on each framework, with `StanzaRepoRoot=none` in the
  environment.
- `IsLabel` (`LanguageParser.cs:384-397`) is the old `IsUpperCaseTag` with `char.IsAsciiLetter` in place of
  `char.IsAsciiLetterUpper`, so every tag the old rule accepted is still accepted, and nothing that passed before warns now.
  The tag is still cut by `LanguageFileLines.FindTagEnd` in `LanguageEscapeCodec.ExtractSpecialTag`, which the range does not
  touch, so the `.dat` output is unchanged. The message of `IRIS4013` and the frozen table are unchanged. One warning moves: a
  line that is a lower-case or mixed-case label alone, such as `Note:`, now gets the empty-string warning (`IRIS4014`) that
  `NOTE:` already got, instead of `IRIS4013`. It still warns, and the PD-59 page already lists a tag alone as an empty string.
- The language service has no copy of the rule. `IrisScriptAnalysis.From` takes the diagnostics of a compiler run, and
  `LanguageDocumentParser` reads lines through the kernel `LanguageFileLines` and reports no diagnostic, so the editor shows the
  same warning as the compiler. No other copy of the old upper-case rule is left in the code or the docs.
- Mutation, each restored afterwards: upper case only fails five rows of the label tests; accepting a tag with no letter fails
  `12:30` and `:Hello`; accepting `-` fails `Re-Do:text`. Accepting any Unicode letter fails nothing (finding 1).
- The diffs and the commit messages were searched for references to game engine sources. There is no hit. The only outside
  material named is the stock TRLE language file, whose label syntax the test quotes, and the repository already names TRLE.

| Id | Severity | Summary | Status |
| --- | --- | --- | --- |
| 1 | nit | The ASCII part of the rule is not pinned. Changing `char.IsAsciiLetter` to `char.IsLetter` (`LanguageParser.cs:390`) passes all 72 `LanguageParserTests`, so a French line that starts with `Elan:` written with an E acute would lose that word without a warning and no test would fail. The summary of `IsLabel` and the PD-59 page both say ASCII. A row with a non-ASCII letter in `LineThatReadsAsSomethingElse_Warns` (`LanguageParserTests.cs:93-108`) would hold it. This gap predates the range: the old rule was not pinned against it either. | Fixed: an `Élan:text` row in `LineThatReadsAsSomethingElse_Warns`; it fails when the rule takes `char.IsLetter`. |

Verified, with one nit. The rule is correct and minimal, it has one owner, and the tests pin it except for the ASCII limit.
The branch is ready for the owner to merge into develop; finding 1 can follow or ride along.

## Review: default Objects.h (tombide/objects-header)

The review covered `develop..tombide/objects-header` (`92892e3`, `e226748`, `c00b1d4` on base `1bb6fb5`): the new
`IrisScriptCompilerOptions.DefaultObjectsHeaderPath`, the `--objects-header` / `-oh` switch, the stamp change and the docs.

How it was checked:

- With `StanzaRepoRoot=none`, `dotnet build IrisScript.slnx` is clean (0 warnings). `dotnet test IrisScript.slnx` passes 2452
  tests on net8.0 and on net10.0, with 9 skipped.
- Mutations, each reverted afterwards (the tree is clean):
  - M1: the default takes precedence over the engine file in `ChooseObjectsH`. Two tests fail:
    `EngineFolderFile_WinsOverTheDefault` and `EnvironmentRereads_WhenAnEngineFolderFileAppearsAfterTheDefaultWasUsed`.
  - M2: the engine file's stamp (`files[2]`) and its `ReadsAsMissing` clause are dropped. The "engine file appears" test fails.
  - M3: the `Same(DefaultObjectsHeaderPath)` clause of `IsCurrent` is dropped. Nothing fails (finding 2).
  - M4: `ChooseObjectsH` ignores the overlay for the engine path. Nothing fails (finding 1).
  - M5: the default's stamp (`files[3]`) and its clause are dropped. Nothing fails (finding 3).
- A throwaway probe test (deleted afterwards) checked these cases:
  - An unsaved engine-folder `Objects.h` in the overlay wins over a default on disk.
  - Closing that buffer makes the cache reload and read the default.
  - A default held only in the overlay is read.
  - A relative default follows the process working directory (finding 5).
  - A default that equals the engine path, a blank default and a default that names a folder.
- `irisc C:/x --dialect tr5 -oh y` prints the NG-layer error, the same as for tr4.
- The diff and the commit messages were searched for references to game engine or original compiler sources. No added line
  has one. The context lines next to the CLI change already cite NG Center files (`CommandLineParser.cs:221`, `:248`), as
  `develop` did before. The range does not touch them.

| Id | Severity | Summary | Status |
| --- | --- | --- | --- |
| 1 | low | The overlay rule is not pinned. Mutation M4 makes `ChooseObjectsH` (`EnvironmentPaths.cs:47`) ignore the overlay for the engine path, and every test still passes. Failure scenario: a refactor drops the `overlay` argument there. A TombIDE user then edits a new, unsaved engine-folder `Objects.h`, but the language service keeps reading the shipped default, and no test notices. The behavior is correct today (the probe confirmed it). Fix: add a `DefaultObjectsHeaderTests` case with the engine header only in the overlay and the default on disk. Assert `ENGINE_SLOT`, then call `GetEnvironment` without the overlay and assert a reload to `DEFAULT_SLOT`. | Fixed |
| 2 | low | `EnvironmentIsNotCurrent_ForAnotherDefaultPath` (`DefaultObjectsHeaderTests.cs:161-171`) does not pin the clause it targets. It still passes after M3 removes `Same(DefaultObjectsHeaderPath)` from `IsCurrent` (`ProjectEnvironment.cs:104`). The workspace has no engine `Objects.h`, so `ReadsAsMissing` resolves the paths again and the stamp's path changes anyway. Failure scenario: the clause is deleted as "redundant". After that, an environment loaded with default A stays current for options that name default B while an engine file exists, and `_options` keeps the stale path. Fix: give the workspace an engine `Objects.h` (`WithObjectsH(EngineHeader)`) so that only the clause can fail the assertion. | Fixed |
| 3 | nit | The default's own stamp is never needed. M5 removes `files[3]` (`EnvironmentStamp.cs:67`) and its clause (`:83`), and nothing fails. When the default is read, `files[1]` already stamps it. When the engine file exists, the default does not matter. When neither exists, `ObjectsH` reads as missing and the paths are resolved again. The extra clause also costs time: when an engine file exists and the configured default does not, every `IsCurrent` resolves every path again for nothing. The comment at `:64-65` ("a default that appears takes over from none") describes what the clause at `:81` already does. Fix: drop `files[3]` and the `:83` clause, or keep the stamp and drop only the clause, and correct the comment. | Fixed |
| 4 | low | In the case this feature exists for, the slow path runs on every check. TombIDE projects have no engine `Objects.h` by design, so `_files[2]` is always `Missing`. `ReadsAsMissing` (`EnvironmentStamp.cs:82`) then makes every `IsCurrent` resolve the constants file, both headers and the plugin folder again, segment by segment. This already happened before the range for any project without `Objects.h`, but now it is the normal state of every TombIDE project. The figure in `LANGUAGE-SERVICE.md:182`, about half a millisecond, is for the fast path. This was not measured. Fix: when only the engine header reads as missing, resolve only that one path again; or measure it and document the cost. | Fixed |
| 5 | low | The public docs do not say how a relative `DefaultObjectsHeaderPath` resolves (`IrisScriptCompilerOptions.cs:24-35`). `EnvironmentPaths.Resolve` (`EnvironmentPaths.cs:42`, `:61`) resolves it against the process's current directory. The probe confirmed that changing the working directory changes the file that is read. That is expected for `irisc`, but an IDE host's current directory is arbitrary, so a relative path that the host stores in a project setting reads a different file, or none, depending on how the IDE was started. The other path options behave the same way already. Fix: one sentence in the remark ("a relative path resolves against the current directory; pass a full path"). The CLI could also apply `Path.GetFullPath` at parse time, as `EngineDirectoryOf` does. | Fixed |
| 6 | nit | The IRIS2006 text can name the same file twice (`ObjectsHCatalog.cs:50`). This happens when the default equals the engine path (the probe printed `... not found: X; the default Objects.h was not found either: X`). It also happens when the chosen default is deleted between `ChooseObjectsH` and `Load`, because `objectsHPath` is then the default itself. Fix: use the short form when `defaultObjectsHPath` equals `objectsHPath`, ignoring case. The frozen table already accepts both forms. | Fixed |
| 7 | nit | `README.md:131` says "The compiled bytes do not depend on which of the two files a compile read". A reader can take that to mean that the content does not matter. What is meant, and what the test pins, is that the location does not matter. Fix: "The same header gives the same bytes from either place." | Fixed |
| 8 | nit | Two docs edits break the wrap of their paragraphs. `docs/ARCHITECTURE.md:237` and `docs/LANGUAGE-SERVICE.md:182` now run far past the width of the lines around them. No guard test fails, but the prose no longer matches the file's wrap. Fix: re-wrap both paragraphs. | Fixed |
| 9 | nit | The defaults `EngineObjectsH = ""` and `DefaultObjectsH = ""` (`EnvironmentInputs.cs:22-23`) have no caller: the only `new EnvironmentInputs(...)` passes all five values. With the defaults, a later construction can leave the engine path out without an error. The stamp would then never notice an engine file that appears. Fix: remove the defaults. | Fixed |

Checked and sound:

- Resolution order (`ChooseObjectsH`):
  - The engine file wins when it exists on disk or in the overlay, even when it cannot be read (IRIS2007 names it).
  - Otherwise the default is read when it exists.
  - Otherwise the engine path is reported.
  - A blank engine folder reads nothing, and a blank default is treated like `null`.
- The language service and the compile take the same `EnvironmentInputs.Resolve` path and the same overlay.
  - Compile path: `ScriptAnalyzer` calls `ProjectEnvironmentLoader.Load` with the run's resolver.
  - Language service: the stamp is taken first and its inputs feed the read.
  - The new analysis test and the byte-equality test agree with this.
- Staleness:
  - An engine file that appears or disappears, a default that appears or disappears, and a change to the default's content
    or its overlay text all change the stamp, because `files[1]` and `files[2]` cover them. The probe also covered the
    overlay case.
  - A changed default path also fails `IsCurrent` through `Same`.
- `ReadsAsMissing` uses indices 0-3, which match `Build`. Plugin stamps follow at index 4 and later, and none of the four
  slots is skipped.
- The frozen message table: the longer IRIS2006 text still matches `^Objects\.h\ was\ not\ found:\ (.*?)$`
  (`FrozenMessageTable.cs:62`). The code is unchanged, and no host or doc parses that message.
- Every finding about the default (IRIS2007, the item warnings) names the default's path. `DiagnosticsOfTheDefault_NameTheDefaultFile`
  pins this.
- TR4/TR5: `UnusedSwitchError` rejects `--objects-header` for every dialect without the NG layer, whatever the switch order.
  The API ignores the option for those dialects, as documented.
- Thread safety: the new code is static and pure over immutable options. `IrisScriptEnvironmentCache` still locks around
  `IsCurrent` and the load, and `ProjectEnvironment` stays immutable.
- Files: CRLF, ASCII and a trailing newline on every touched file. (The non-ASCII bytes in `CommandLineParserTests.cs` were
  already on `develop`.) The help-text columns line up with the other options.

Verified, with four low findings and five nits, none blocking. The behavior is correct as specified. The open items are two
missing or weak tests (1, 2), one redundant stamp slot (3), the cost of the always-missing engine header in TombIDE projects
(4), and wording.

### Fixed

All nine findings are fixed on the same branch.

- 1: `EngineFolderFileOfTheOverlay_WinsOverTheDefault_AndTheDefaultIsReadOnceTheBufferIsGone` pins the overlay rule. M4 now fails it.
- 2: `EnvironmentIsNotCurrent_ForAnotherDefaultPath` has an engine `Objects.h`, so only the `Same(DefaultObjectsHeaderPath)` clause
  can fail it. M3 now fails it.
- 3, 4: the stamp no longer holds the default as a slot of its own, because the file that is read is stamped already. The
  engine candidate stays stamped and counts as known missing while the default is read, so `ReadsAsMissing` no longer
  resolves every path again on each check in that state. A missing engine header still counts when no default is read, as
  before. `Take_KeepsTheKnownPaths_WhileTheEngineHeaderIsMissingAndTheDefaultIsRead` pins this, and fails with the old clause.
  One cost: while the default is read, an engine `Objects.h` that appears under another case on a case-sensitive file system is
  seen only when another input changes. `docs/LANGUAGE-SERVICE.md` lists it.
- 5: the console host makes `--objects-header` a full path at parse time, and the option's remarks say that a relative path
  resolves against the current folder of the process.
- 6: the IRIS2006 text names the file once when the default is the file just looked for. A test pins it, and the frozen
  message table matches both forms.
- 7, 8, 9: the README sentence now reads "The same header gives the same bytes from either place", the two paragraphs are
  re-wrapped, and `EnvironmentInputs` has no default values.

### Verification of the fixes (Opus)

An independent check of `bb38fdf..4ca2424` (`42a39c8`, `4ca2424`).

How it was checked:

- With `StanzaRepoRoot=none`, `dotnet build IrisScript.slnx` is clean (0 warnings). `dotnet test IrisScript.slnx` passes 2456
  tests on net8.0 and on net10.0, with 9 skipped (four more than at the review).
- The review's mutations were run again: M4 (the overlay ignored for the engine path) now fails
  `EngineFolderFileOfTheOverlay_WinsOverTheDefault_AndTheDefaultIsReadOnceTheBufferIsGone`, and M3 (the
  `Same(DefaultObjectsHeaderPath)` clause dropped) now fails `EnvironmentIsNotCurrent_ForAnotherDefaultPath`.
- Mutations of the three new tests that the author did not mutate, each reverted afterwards (the tree is clean):
  - C1: the console host passes `--objects-header` as written. `Parse_RelativeObjectsHeader_BecomesAFullPathAtParseTime` fails.
  - I1: the "names it once" clause of `ObjectsHCatalog.cs:49` dropped. `DefaultThatIsTheEnginePath_GivesTheWarningThatNamesItOnce`
    fails.
  - I2: that clause compares with `Ordinal`. Nothing fails (new finding N2).
  - T1: the old clause for a missing engine header restored in `ReadsAsMissing`. `Take_KeepsTheKnownPaths_WhileTheEngineHeaderIsMissingAndTheDefaultIsRead`
    fails.
  - T2: `Take` resolves again on every check. That test and `Take_KeepsTheKnownPaths_WhileEveryInputExists` fail.
  - T3: the engine header's stamp (`EnvironmentStamp.cs:66`) dropped. `EnvironmentRereads_WhenAnEngineFolderFileAppearsAfterTheDefaultWasUsed`
    fails, so the stamp slot that the new design relies on is pinned.
  - T4: a missing default does not count in `ReadsAsMissing`. Nothing fails, but the mutant is equivalent for `IsCurrent`: the
    default's own slot already changes from present to missing, so the stamps differ whether or not the paths are resolved again.
- A throwaway probe test (deleted afterwards) checked the staleness of the cache while the default header is read:
  - The default's content changes on disk, its overlay text changes, or it is deleted: the cache reloads each time.
  - The default path option changes: the cache reloads and reads the new file.
  - The engine folder is renamed away: the environment stays current, and a fresh load reads the same default, so that is right.
    A new folder with an `Objects.h` at the old path, or the folder moved back with one, makes the cache reload the engine file.
  - On a case-sensitive folder (`TestWorkspace.CreateCaseSensitive`), an `objects.h` that appears is not seen, while a fresh load
    reads it. Touching `objects.h` changes nothing. Touching the default makes the cache reload the engine file. With the old clause
    restored, the cache reloads at once, so this is the documented cost of the fix.
  - On a case-sensitive folder, a case-only rename of the engine folder (`Engine` to `ENGINE`) followed by a new `Objects.h` is not
    seen either, while a fresh load reads it (new finding N1).

| Id | Verdict |
| --- | --- |
| 1 | Fixed. The new test fails under M4. |
| 2 | Fixed. The test has an engine `Objects.h` and fails under M3. It also checks a second default path. |
| 3 | Fixed. `files[3]` and its clause are gone, and the comment at `EnvironmentStamp.cs:64-65` is correct. The case that the dropped slot named (a default that appears while neither file exists) is still seen, because `files[1]` then stamps the missing engine path, which counts and resolves the paths again. |
| 4 | Fixed. While the default is read, `ReadsAsMissing` no longer counts the engine header, and T1 shows that the test pins it. The trade-off is the case-sensitive limitation, see N1. |
| 5 | Fixed. The remark says to pass a full path, and the console host makes the path full at parse time. The private `FullPathOrSelf` of `CommandLineParser.cs:39` duplicates `PathUtilities.FullPathOrSelf`, but `IrisScript.Core` grants its internals only to the compiler, the language service and the tests, which an architecture test pins, so the copy is justified. |
| 6 | Fixed for the case the test covers. The comparison that ignores case is not pinned (N2). |
| 7 | Fixed. |
| 8 | Fixed. Both paragraphs are re-wrapped; line 181 of `docs/LANGUAGE-SERVICE.md` is still a little wider than its neighbours. |
| 9 | Fixed. |

New findings:

| Id | Severity | Summary |
| --- | --- | --- |
| N1 | low | The documented case-sensitive limitation (`docs/LANGUAGE-SERVICE.md:187-188`) is broader than the bullet says, and its advice does not work as written. Since the engine candidate counts as known missing, the cache keeps the engine path that the load resolved. On a file system that tells cases apart, any engine `Objects.h` that this exact path does not name is missed: a file under another case, and also a file in an engine folder that was renamed by case only (the probe renamed `Engine` to `ENGINE` and then added `Objects.h`). Failure scenario: a host on such a file system adds `objects.h` and then, as the bullet says, touches it. The language service keeps the default header's slots, while a compile reads the engine file. Touching the new file does nothing, because no stamp names it. Touching the default header, or any other input, works. Fix: say "an engine `Objects.h` that the resolved path of the load does not name, such as one under another case or in a folder renamed by case", and "touch another input, such as the default header, or pass the engine file's text through the overlay". The limitation itself is acceptable: the compile is unaffected, TombIDE runs on Windows, and the gain is the fast path for every TombIDE project. |
| N2 | nit | Mutation I2 survives: no test pins that `ObjectsHCatalog.cs:49` ignores case. The case is real on Windows: a default that names the engine path in another case (`c:\engine\OBJECTS.H`) keeps that case for the segment that does not exist, so `Ordinal` would print both names. Fix: add a `DataRow` to `DefaultThatIsTheEnginePath_GivesTheWarningThatNamesItOnce` with the default in upper case. |

Observation, not a finding: with a relative default path, a host that changes its current folder after the load no longer gets a
reload while the default is read, because the check no longer resolves the paths again; the other path options already behaved
this way while every input existed. The remark now says to pass a full path, and the console host does.

Verdict: all nine findings are fixed, and the fixes introduce no bug in the normal (case-insensitive) case. The stamp change cannot
leave the cache stale when an engine `Objects.h` appears on disk or in the overlay, when the default's content changes or it is
deleted, when the default path option changes, or when the engine folder is renamed. The one stale case is the case-sensitive one,
which is documented but too narrowly (N1). N2 is a missing pin.

Fixed after the verification: N1, the limitation bullet in `docs/LANGUAGE-SERVICE.md` now names its real scope (only the
resolved engine path is watched, a case-only folder rename included) and drops the advice to touch the file; N2,
`DefaultThatIsTheEnginePathInAnotherCase_GivesTheWarningThatNamesItOnce` pins the case-insensitive comparison (it fails
with `StringComparison.Ordinal`).
