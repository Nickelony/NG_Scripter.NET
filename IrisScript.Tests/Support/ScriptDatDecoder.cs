using System.Globalization;
using System.Text;

namespace IrisScript.Tests.Support;

/// <summary>
/// Turns a compiled <c>Script.dat</c> and a language <c>.dat</c> of the classic format back into script text, as the engine
/// reads them, so a test can compile the text again and compare the bytes.
/// </summary>
/// <remarks>
/// The opcode tables are written from the way the engine walks a level, independent of the compiler's own command table.
/// The text is canonical: the commands come in the order of the bytes, and a flag with no tag is a switch line.
	/// A round trip proves the layout and the sizes of the bytes, and not what a value means: the compiler and the decoder
	/// agree on a reading that the engine may not share, so the pins of the ranges stand in the compile tests.
/// </remarks>
internal static class ScriptDatDecoder
{
	/// <summary>The size of the slot that the engine reads one file extension from.</summary>
	private const int ExtensionSlotSize = 5;

	private static readonly (string Name, int Bit)[] s_flagSwitches =
	[
		("YoungLara", 0x0001),
		("Weather", 0x0002),
		("Horizon", 0x0004),
		("StarField", 0x0020),
		("Lightning", 0x0040),
		("Train", 0x0080),
		("Pulse", 0x0100),
		("ColAddHorizon", 0x0200),
		("Timer", 0x1000),
		("RemoveAmulet", 0x4000),
		("NoLevel", 0x8000),
	];

	private static readonly (string Name, int Bit)[] s_mainFlags =
	[
		("LoadSave", 0x02),
		("Title", 0x04),
		("PlayAnyLevel", 0x08),
		("FlyCheat", 0x01),
		("DemoDisc", 0x80),
	];

	/// <summary>Gets the opcode table of the TR4 script.</summary>
	internal static OpcodeTable Tr4 { get; } = BuildTable(hasLoadCamera: true, lensFlareUnsigned: false);

	/// <summary>Gets the opcode table of the TR5 script, which has no <c>LoadCamera=</c> and takes and gives an item.</summary>
	internal static OpcodeTable Tr5 { get; } = BuildTable(hasLoadCamera: false, lensFlareUnsigned: true);

	/// <summary>Decodes the files of a script.</summary>
	/// <param name="scriptDat">The bytes of <c>Script.dat</c>.</param>
	/// <param name="languageDat">The bytes of the first language, whose strings every language file of the decoded script gets.</param>
	/// <param name="table">The opcodes of the script.</param>
	/// <param name="languageName">The name that the first language file takes, when <c>Script.dat</c> lists none.</param>
	/// <returns>The text of <c>Script.txt</c> and of each language file, which holds the strings of the first language.</returns>
	internal static (string Script, string Language) Decode(byte[] scriptDat, byte[] languageDat, OpcodeTable table, string languageName = "ENGLISH.TXT") =>
		Decode(scriptDat, languageDat, table, out _, languageName);

	/// <summary>Decodes the files of a script, and reports the language files that <c>Script.dat</c> lists.</summary>
	internal static (string Script, string Language) Decode(byte[] scriptDat, byte[] languageDat, OpcodeTable table, out IReadOnlyList<string> languageFiles, string languageName = "ENGLISH.TXT")
	{
		string[] strings = ReadLanguage(languageDat, out int[] tableCounts);

		var script = new StringBuilder();
		int flags = BitConverter.ToInt32(scriptDat, 0);
		int inputTimeOut = BitConverter.ToInt32(scriptDat, 4);
		int security = scriptDat[8];
		int sectionCount = scriptDat[9];
		// The engine holds the count of file names in one byte, and the byte after it is padding.
		int pathCount = scriptDat[10];
		int namesSize = BitConverter.ToUInt16(scriptDat, 12);
		int sectionsSize = BitConverter.ToUInt16(scriptDat, 14);

		AppendExtensions(script, "PSXExtensions", scriptDat.AsSpan(16, 20), ["Level", "FMV", "Cut"]);
		AppendExtensions(script, "PCExtensions", scriptDat.AsSpan(36, 20), ["Level", "FMV", "Cut"]);

		int tail = 56 + (pathCount * 2) + namesSize + (sectionCount * 2) + sectionsSize;
		string[] stored = Encoding.Latin1.GetString(scriptDat, tail, scriptDat.Length - tail).Split('\0', StringSplitOptions.RemoveEmptyEntries);

		languageFiles = stored.Length == 0 ? [languageName] : [.. stored.Select(name => Path.ChangeExtension(name, ".TXT"))];

		script.Append("[Language]\n");

		for (int index = 0; index < languageFiles.Count; index++)
			script.Append(FormattableString.Invariant($"File= {index}, {languageFiles[index]}\n"));

		script.Append("\n[Options]\n");

		foreach ((string name, int bit) in s_mainFlags)
			script.Append(name).Append("= ").Append((flags & bit) != 0 ? "ENABLED" : "DISABLED").Append('\n');

		script.Append(FormattableString.Invariant($"InputTimeOut= {inputTimeOut}\n"));

		if (security != 0)
			script.Append(FormattableString.Invariant($"Security= {security}\n"));

		int pathOffsetsStart = 56;
		int namesStart = pathOffsetsStart + (pathCount * 2);
		string[] paths = ReadPaths(scriptDat, pathOffsetsStart, namesStart, pathCount);

		int sectionOffsetsStart = namesStart + namesSize;
		int dataStart = sectionOffsetsStart + (sectionCount * 2);

		for (int section = 0; section < sectionCount; section++)
		{
			int start = BitConverter.ToUInt16(scriptDat, sectionOffsetsStart + (section * 2));
			int end = section + 1 < sectionCount ? BitConverter.ToUInt16(scriptDat, sectionOffsetsStart + ((section + 1) * 2)) : sectionsSize;

			AppendSection(script, scriptDat.AsSpan(dataStart + start, end - start), paths, strings, table);
		}

		return (script.ToString(), WriteLanguage(strings, tableCounts));
	}

	private static void AppendExtensions(StringBuilder script, string section, ReadOnlySpan<byte> field, string[] slots)
	{
		script.Append('[').Append(section).Append("]\n");

		// The engine reads each extension from a slot of five bytes, so the slots stand at multiples of five.
		for (int index = 0; index < slots.Length; index++)
		{
			ReadOnlySpan<byte> slot = field.Slice(index * ExtensionSlotSize, ExtensionSlotSize);
			string extension = Encoding.Latin1.GetString(slot[..slot.IndexOf((byte)0)]);

			if (extension.Length > 0)
				script.Append(slots[index]).Append("= ").Append(extension).Append('\n');
		}

		script.Append('\n');
	}

	private static string[] ReadPaths(byte[] scriptDat, int offsetsStart, int namesStart, int count)
	{
		string[] paths = new string[count];

		for (int index = 0; index < count; index++)
		{
			int start = namesStart + BitConverter.ToUInt16(scriptDat, offsetsStart + (index * 2));
			int end = Array.IndexOf(scriptDat, (byte)0, start);

			paths[index] = Encoding.Latin1.GetString(scriptDat, start, end - start);
		}

		return paths;
	}

	private static void AppendSection(StringBuilder script, ReadOnlySpan<byte> data, string[] paths, string[] strings, OpcodeTable table)
	{
		// The empty first section of a script without a title holds only its end byte.
		if (data.Length == 1 && data[0] == 0x83)
			return;

		var lines = new List<string>();
		var afterLevel = new List<string>();
		int flags = 0;
		int tagFlags = 0;
		string header = string.Empty;
		bool isTitle = false;
		int position = 0;

		while (position < data.Length)
		{
			byte opcode = data[position++];

			if (opcode == 0x83)
				break;

			if (opcode is 0x81 or 0x82)
			{
				isTitle = opcode == 0x82;

				// The name leads the section, because the header that holds it ends the bytes and the compiler sorts by command.
				if (!isTitle)
					lines.Insert(0, "Name= " + Raw(strings[data[position++]]));

				flags = BitConverter.ToUInt16(data[position..]);
				int level = data[position + 2];
				int cd = data[position + 3];
				position += 4;

				header = FormattableString.Invariant($"Level= {paths[level]}, {cd}");
				continue;
			}

			string line = DecodeCommand(opcode, data, ref position, strings, table, ref tagFlags);

			(header.Length > 0 ? afterLevel : lines).Add(line);
		}

		script.Append(isTitle ? "[Title]\n" : "[Level]\n");

		foreach (string line in lines)
			script.Append(line).Append('\n');

		foreach ((string name, int bit) in s_flagSwitches)
		{
			if ((flags & bit) != 0 && (tagFlags & bit) == 0)
				script.Append(name).Append("= ENABLED\n");
		}

		script.Append(header).Append('\n');

		foreach (string line in afterLevel)
			script.Append(line).Append('\n');

		script.Append('\n');
	}

	private static string DecodeCommand(byte opcode, ReadOnlySpan<byte> data, ref int position, string[] strings, OpcodeTable table, ref int tagFlags)
	{
		if (!table.Commands.TryGetValue(opcode, out OpcodeEntry? entry))
			throw new InvalidOperationException($"The opcode 0x{opcode:X2} is in no table.");

		ReadOnlySpan<byte> payload = data.Slice(position, entry.PayloadSize);
		position += entry.PayloadSize;

		switch (entry.Kind)
		{
			case OpcodeKind.Fmv:
				return FormattableString.Invariant($"FMV= {payload[0] & 0x7F}, {payload[0] >> 7}");

			case OpcodeKind.Byte:
				return FormattableString.Invariant($"{entry.Name}= {Value(payload[0], entry.Signed)}");

			case OpcodeKind.ResidentCut:
				return FormattableString.Invariant($"ResidentCut= {entry.Index}, {payload[0]}");

			case OpcodeKind.Layer:
				tagFlags |= entry.Index == 1 ? 0x0008 : 0x0010;
				return FormattableString.Invariant($"Layer{entry.Index}= {payload[0]}, {payload[1]}, {payload[2]}, {(sbyte)payload[3]}");

			case OpcodeKind.Legend:
				return "Legend= " + Raw(strings[payload[0]]);

			case OpcodeKind.LensFlare:
				tagFlags |= 0x0800;
				return FormattableString.Invariant(
					$"LensFlare= {LensFlareCoordinate(payload[0..], table.LensFlareUnsigned)}, {BitConverter.ToInt16(payload[2..]) * 256}, {LensFlareCoordinate(payload[4..], table.LensFlareUnsigned)}, {payload[6]}, {payload[7]}, {payload[8]}"
				);

			case OpcodeKind.Mirror:
				tagFlags |= 0x2000;
				return FormattableString.Invariant($"Mirror= {payload[0]}, {BitConverter.ToInt32(payload[1..])}");

			case OpcodeKind.Fog:
				return FormattableString.Invariant($"Fog= {payload[0]}, {payload[1]}, {payload[2]}");

			case OpcodeKind.AnimatingMip:
				return FormattableString.Invariant($"AnimatingMIP= {(payload[0] & 0x0F) + 1}, {payload[0] >> 4}");

			case OpcodeKind.LoadCamera:
				return FormattableString.Invariant(
					$"LoadCamera= {BitConverter.ToInt32(payload[0..])}, {BitConverter.ToInt32(payload[4..])}, {BitConverter.ToInt32(payload[8..])}, {BitConverter.ToInt32(payload[12..])}, {BitConverter.ToInt32(payload[16..])}, {BitConverter.ToInt32(payload[20..])}, {payload[24]}"
				);

			case OpcodeKind.ResetHub:
				tagFlags |= 0x0400;
				return FormattableString.Invariant($"ResetHUB= {payload[0]}");

			case OpcodeKind.Item:
				return Inventory($"{entry.Name}= {entry.Index}", payload, strings);

			case OpcodeKind.Combo:
				return Inventory($"{entry.Name}= {entry.Index}, {entry.Piece}", payload, strings);

			case OpcodeKind.Word:
				return FormattableString.Invariant($"{entry.Name}= {BitConverter.ToUInt16(payload)}");

			default:
				throw new InvalidOperationException($"No decoding for {entry.Kind}.");
		}
	}

	private static int Value(byte value, bool signed) => signed ? (sbyte)value : value;

	private static string Inventory(string head, ReadOnlySpan<byte> payload, string[] strings)
	{
		string text = Raw(strings[BitConverter.ToUInt16(payload)]);
		StringBuilder line = new StringBuilder(head).Append(", ").Append(text);

		for (int index = 2; index < 14; index += 2)
			line.Append(", ").Append(BitConverter.ToInt16(payload[index..]).ToString(CultureInfo.InvariantCulture));

		return line.ToString();
	}

	/// <summary>Reads the strings of a language <c>.dat</c>: three counts, three sizes, the offsets, then the strings.</summary>
	private static string[] ReadLanguage(byte[] dat, out int[] tableCounts)
	{
		tableCounts = [BitConverter.ToUInt16(dat, 0), BitConverter.ToUInt16(dat, 2), BitConverter.ToUInt16(dat, 4)];

		int total = tableCounts.Sum();
		int dataStart = 12 + (total * 2);

		string[] strings = new string[total];

		for (int index = 0; index < total; index++)
		{
			int start = dataStart + BitConverter.ToUInt16(dat, 12 + (index * 2));
			int end = Array.IndexOf(dat, (byte)0, start);

			byte[] bytes = [.. dat[start..end].Select(value => (byte)(value ^ 0xA5))];
			strings[index] = Encoding.Latin1.GetString(bytes);
		}

		return strings;
	}

	private static string WriteLanguage(string[] strings, int[] tableCounts)
	{
		var text = new StringBuilder();
		string[] headers = ["[Strings]", "[PSXStrings]", "[PCStrings]"];

		int index = 0;

		for (int table = 0; table < 3; table++)
		{
			text.Append(headers[table]).Append('\n');

			for (int end = index + tableCounts[table]; index < end; index++)
				text.Append(Raw(strings[index])).Append('\n');
		}

		return text.ToString();
	}

	/// <summary>Gives the line of a language file that holds a string, and the text that a script gives to refer to the string.</summary>
	/// <remarks>
	/// The tag keeps a colon of the text from cutting it, and a reference is the whole line, which is how the compiler finds a string.
	/// A semicolon, a tab and a line feed take their escapes, because a comment, a tab or a line end would otherwise cut the line.
	/// </remarks>
	private static string Raw(string text) =>
		"T:" + text.Replace(";", "\\x3B", StringComparison.Ordinal).Replace("\n", "\\n", StringComparison.Ordinal).Replace("\t", "\\t", StringComparison.Ordinal);

	/// <summary>Reads a coordinate of a lens flare, which the engine of a dialect reads as signed or unsigned, and scales it back.</summary>
	private static int LensFlareCoordinate(ReadOnlySpan<byte> word, bool unsigned) =>
		(unsigned ? BitConverter.ToUInt16(word) : BitConverter.ToInt16(word)) * 256;

	private static OpcodeTable BuildTable(bool hasLoadCamera, bool lensFlareUnsigned)
	{
		var commands = new Dictionary<byte, OpcodeEntry>();

		void Add(int opcode, string name, OpcodeKind kind, int payload, int index = 0, int piece = 0, bool signed = false) =>
			commands[(byte)opcode] = new OpcodeEntry(name, kind, payload, index, piece, signed);

		Add(0x80, "FMV", OpcodeKind.Fmv, 1);
		Add(0x84, "Cut", OpcodeKind.Byte, 1);

		for (int slot = 1; slot <= 4; slot++)
			Add(0x84 + slot, "ResidentCut", OpcodeKind.ResidentCut, 1, slot);

		Add(0x89, "Layer1", OpcodeKind.Layer, 4, 1);
		Add(0x8A, "Layer2", OpcodeKind.Layer, 4, 2);
		Add(0x8B, "UVRotate", OpcodeKind.Byte, 1, signed: true);
		Add(0x8C, "Legend", OpcodeKind.Legend, 1);
		Add(0x8D, "LensFlare", OpcodeKind.LensFlare, 9);
		Add(0x8E, "Mirror", OpcodeKind.Mirror, 5);
		Add(0x8F, "Fog", OpcodeKind.Fog, 3);
		Add(0x90, "AnimatingMIP", OpcodeKind.AnimatingMip, 1);

		int next = 0x91;

		if (hasLoadCamera)
			Add(next++, "LoadCamera", OpcodeKind.LoadCamera, 25);

		Add(next++, "ResetHUB", OpcodeKind.ResetHub, 1);

		foreach ((string name, int count) in new[] { ("Key", 12), ("Puzzle", 12), ("Pickup", 4), ("Examine", 3) })
		{
			for (int item = 1; item <= count; item++)
				Add(next++, name, OpcodeKind.Item, 14, item);
		}

		foreach ((string name, int count) in new[] { ("KeyCombo", 8), ("PuzzleCombo", 8), ("PickupCombo", 4) })
		{
			for (int combo = 1; combo <= count; combo++)
			{
				for (int piece = 1; piece <= 2; piece++)
					Add(next++, name, OpcodeKind.Combo, 14, combo, piece);
			}
		}

		if (!hasLoadCamera)
		{
			Add(next++, "GiveItem", OpcodeKind.Word, 2);
			Add(next++, "TakeItem", OpcodeKind.Word, 2);
		}

		return new OpcodeTable(commands, lensFlareUnsigned);
	}

	/// <summary>The commands of a classic script, by opcode, and whether its engine reads the first and third coordinate of a lens flare as unsigned.</summary>
	internal sealed record OpcodeTable(IReadOnlyDictionary<byte, OpcodeEntry> Commands, bool LensFlareUnsigned);

	/// <summary>One opcode: the command it writes, and the bytes that follow it.</summary>
	internal sealed record OpcodeEntry(string Name, OpcodeKind Kind, int PayloadSize, int Index, int Piece, bool Signed);

	/// <summary>How the payload of an opcode reads.</summary>
	internal enum OpcodeKind
	{
		Fmv,
		Byte,
		ResidentCut,
		Layer,
		Legend,
		LensFlare,
		Mirror,
		Fog,
		AnimatingMip,
		LoadCamera,
		ResetHub,
		Item,
		Combo,
		Word,
	}
}
