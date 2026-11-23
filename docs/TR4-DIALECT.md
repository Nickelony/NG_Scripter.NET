# TR4 and TR5 dialects

The TR4 and TR5 dialects compile a Tomb Raider 4 or Tomb Raider 5 script, so an editor builds a classic project without
DOSBox. A script reads as it does in TRNG, and the compile writes the files in the layout that the engine of the dialect loads.
A dialect takes the classic commands alone and needs only a script folder and a game folder to publish to.

```csharp
using IrisScript;

IrisScriptCompilerOptions options = IrisScriptCompilerOptions.CreateDefaults(
    IrisScriptDialect.Tr4,
    engineDirectoryPath: @"C:\Project\Engine",
    scriptDirectoryPath: @"C:\Project\Script");

CompileResult result = new IrisScriptCompiler().Compile(options);
```

The options hold `Dialect = IrisScriptDialect.Tr4`, and the compile publishes `Script.dat` and the `.dat` of every
language `Script.txt` lists into the game folder.
It reads no `Objects.h`, no plugin and no image, so `PluginDirectory` stays empty, and `MainLanguage` and
`DeterministicSeed` have no effect. `CreateDefaults` throws an `ArgumentException` for
a main language of TR4 or TR5, as it does for a blank engine folder.
The one input it may read is a constants file, and only when a line names no command of its section: the compile then looks
the name up among the NG commands, to tell an NG command from a mistyped name. The file is the one that `ConstantsFilePath`
names, which wins when a library host sets it, and the one that ships beside the application when the options name none, so
`CreateDefaults` leaves the path empty. A file it cannot read leaves every name a mistyped one.
`IrisScriptCompiler.Analyze` and `CompilationHost` take the same options, and `CreateDefaults(IrisScriptDialect.Tr5, ...)` builds those of TR5.

## One reading, three command sets

TRNG is the standard for how a script reads, and every dialect shares its one reader: a space before an equals sign,
a sum in a number, a comment after a line, the trimming of a string and the errors for a wrong value read the same
in TR4, TR5 and TRNG. A dialect differs in two ways only.

| Dialect | Commands | Layout of the files |
| --- | --- | --- |
| TR4 | The classic commands, with `Weather=` | As the DOS `script.exe` wrote them |
| TR5 | The commands of TR4 and the delta below | As TR4, with the limits of the TR5 engine |
| TRNG | The commands of TR4 without `Weather=`, and the NG layer | As NG Center writes them |

TR5 and TRNG are siblings on top of TR4, so a command of the NG layer is not a TR5 command, and a TR5 command is not a TRNG
command. A command that another dialect has in the section of the line fails with `IRIS3045` and an error that names
the dialects that have it, such as `GiveItem=` of TR5 in a TR4 `[Level]`, or an NG command in the section of `[Level]`,
`[Title]` or `[Options]` that TRNG takes it in. Any other unknown command, in every section and every dialect, fails with
`IRIS3040`, the message of its section and the nearest command within two edits. So `[Language]` and the extension
sections, which no dialect has an NG command in, report `IRIS3040` for every name they do not list, `Plugin=` included.


### What the classic dialects leave out

A script that uses one of these features fails with an error at its line that says the feature is not available:

- an NG command in the section that the NG layer takes it in, or a command that another dialect has in the section
- a `Plugin=` or an `ImportFile=` line
- a `#DEFINE`, `#FIRST_ID` or `#INCLUDE` directive
- an `[ExtraNG]` section of a language file

An expression takes the sums, the differences and the `$` hexadecimal numbers that TRNG takes, and the constants that the
dialect has, which are the words of the classic commands such as `ENABLED` and `DISABLED`, and no NG constant.
The compile writes no NG header, no security block and no encrypted image.

## The layout of the files

The layout follows the engine that loads the files, and it does not change how a line reads.

| Rule | TR4 | TR5 | TRNG |
| --- | --- | --- | --- |
| A script without `InputTimeOut=` writes | 1800 | 1800 | 0 |
| The level names table ends on a word boundary | Padded with a zero byte | Padded | Not padded |
| A script without a `[Title]` starts with an empty section, which counts toward the section limit | Yes | Yes | No |
| The most sections | 255 | 40 | 255 |
| `Cut=`, `UVRotate=`, `Fog=`, `ResidentCut=` and `AnimatingMIP=` write nothing for a value of zero | Yes | Yes | No |
| `ResidentCut=` and `AnimatingMIP=` lines come out sorted by slot | Yes | Yes | No |
| Lines that share a sort key keep the order of the script, such as the `FMV=` lines | Yes | Yes | No |
| `LensFlare=` divides its coordinates by 256 rounding down | Yes | Yes | No, toward zero |
| A compile publishes the `.dat` of every language | Yes | Yes | The main language alone |
| A language file holds exactly | Any number of strings | 309 strings | Any number of strings |
| A level needs `LoadCamera=` | Yes | The command does not exist | Yes |

## The TR5 delta

| In TR5 | The dialect |
| --- | --- |
| `LoadCamera=` does not exist, so every opcode after it moves down by one | Fails the command as a TR4 command, and writes the shifted opcodes |
| `GiveItem=` and `TakeItem=` give and take an item at the start of a level (opcodes 0xD9 and 0xDA) | Take an inventory number from 0 to 99, the entry of the inventory table of the game, and at most 16 lines of each command in a level |
| The flag 0x80 is `Office`, which TR4 calls `Train` | Takes `Office=`, and keeps `Train=` as an alias |
| The inventory holds 8 keys and 8 puzzle items | `Key=` and `Puzzle=` take the items 1 to 8, and a larger item fails, because the engine would write past its inventory table |
| The table of cut-scenes ends at 44 | `Cut=` takes 0 to 44 |
| The engine keeps 8 animated textures for a level | At most 8 `AnimatingMIP=` lines in a level |
| The engine keeps the names of its levels in a table of 40 entries | At most 40 sections, the empty title included |
| The engine reads each language file by a count of strings that is built into it, 309 for a PC build | A language file whose three sections hold another number of strings fails, because the engine would show another string for each index |

`LoseItem=` stays an unknown command, and its error suggests `TakeItem=`.
The TR5 engine reads the first and the third coordinate of `LensFlare=` as unsigned, so a negative coordinate lands far away
in the game.

The names `GiveItem=` and `TakeItem=` are the choice of the owner, because no TR5 compiler names them.
`ScriptDatDecoder` of the test project reads a `Script.dat` with an opcode table that the level loop of the engine gives,
and the round-trip tests compile the decoded text with the TR5 dialect and compare the bytes.
A round trip proves the layout and the sizes, and the compile tests pin the ranges.

## Moving from script.exe

A script that the DOS `script.exe` compiled keeps its bytes when TRNG reads it the same way, which the goldens of the
[TR4 parity tests](TESTING.md#test-layers) prove. These inputs read another way, so a TR4 or TR5 compile gives another
result, or an error where `script.exe` compiled.

| Input | `script.exe` | The dialects |
| --- | --- | --- |
| A label with a space, such as `Busqueda de arma 1: Text` | Cuts at the first colon and drops the label | Cut a tag only when no space precedes its colon, so the string keeps its label. A localized language file can hold such labels: 13 were found in two files |
| A leading space of a string | Keeps it | Trim it |
| Tabs before a `;`, such as `Bit<tab><tab>; comment` | Ends the string at the first tab | Keep the tabs, and end the string at the `;` |
| A line of spaces, or a comment after spaces, in a language file | Reads no string | Count an empty string, with a warning, so a later index moves |
| A flag, layer, `Fog=` or `UVRotate=` below `Level=` or above the last `FMV=` | Ignores it | Take effect |
| `NoLevel= DISABLED` and `RemoveAmulet= DISABLED` | Set the flag | Read the value |
| A setting, option or extension that a script repeats with another value | The last line wins | Fails, and the same value warns |
| A number such as `1+2` | Reads `1` | Read the sum |
| A value outside its field, such as `Security= 300`, a color above 255 or `Cut= 32` | Keeps the low bits | Fails |
| A number written with spaces, such as `Layer1= 1 2 3 4` | Splits it at the spaces | Fails, because the argument holds no comma |
| A switch with an extra argument, or with a word that is not `ENABLED` or `DISABLED` | Reads it as `DISABLED` | Fails |
| An extra argument after the last one of a command | Ignores it | Fails |
| A line without an equals sign, a command it does not know, and a line above the first section | Ignores it | Fails |
| A command written with a space before its equals sign | Ignores it | Reads it |
| `Key= 1,Mr. Smith,...`, and a name with two spaces in `Name=` | Fails, or cuts the name at the period | Compile |
| A reference to a string that differs in case | Finds the string of the same case in `[Strings]` | Finds the first string without regard to case in the three sections |
| An escape that its table lacks | Fails | Keeps the backslash |
| A level without `LoadCamera=` in TR4 | Compiles | Fails |
| A `FMV=` below `Level=` | Writes it after the section header, where the engine of TR5 never reads it | Sorts it with the other tags |

A level that TombIDE generates writes `Horizon=` below `Level=`, so the horizon of every TR4 level built by `script.exe` never
followed its checkbox. With these dialects it does. A script that writes `Level=` last, as TRNG scripts do, reads the same
everywhere.

## Where the code lives

`IrisScriptDialect` selects the dialect in `IrisScriptCompilerOptions.Dialect`.
The core turns it into a `DialectProfile`, which lists the features the dialect takes and the `ClassicRules` that name its
command table and the layout and limits of its files.
The profile is the one place that tells the dialects apart, as [the architecture guide](ARCHITECTURE.md#dialects) says,
and `DialectDataGuardTests` fails on a step that names a dialect.
