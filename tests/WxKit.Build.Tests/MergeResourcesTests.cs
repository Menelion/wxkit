using System.Collections;
using System.Text;
using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;

namespace WxKit.Build.Tests;

public class MergeResourcesTests {
	private const ushort Icon = 3;
	private const ushort GroupIcon = 14;

	[Fact]
	public void CopiesTheApplicationsIconUnderANameThatComesBeforeWxWidgets() {
		byte[] group = [0, 0, 1, 0, 1, 0, 16, 16, 0, 0, 1, 0, 32, 0, 4, 0, 0, 0, 1, 0];
		List<Entry> merged = Merge([new(GroupIcon, 32512, group), new(Icon, 1, [1, 2, 3, 4])], [new(GroupIcon, "WXICON_AAA", [9, 9]), new(Icon, 7, [5, 6])]);

		Entry first = Assert.Single(merged, entry => entry.Type == GroupIcon && entry.Name == WxKitMergeResources.FirstIconName);
		Assert.Equal(group, first.Data);
		Assert.Contains(merged, entry => entry.Type == GroupIcon && entry.Name == "#32512");
		Assert.Contains(merged, entry => entry.Type == GroupIcon && entry.Name == "WXICON_AAA");
		// Windows compares names in capitals, and takes named groups before numbered ones.
		Assert.True(string.CompareOrdinal(WxKitMergeResources.FirstIconName, "WXICON_AAA") < 0);
		Assert.Equal(2, merged.Count(entry => entry.Type == Icon));
	}

	[Fact]
	public void CopiesTheLowestNumberedIconWhenTheApplicationHasSeveral() {
		List<Entry> merged = Merge([new(GroupIcon, 200, [2]), new(GroupIcon, 100, [1])], [new(GroupIcon, "WXICON_AAA", [9])]);

		Assert.Equal([1], Assert.Single(merged, entry => entry.Name == WxKitMergeResources.FirstIconName).Data);
	}

	[Fact]
	public void LeavesAnApplicationThatNamesItsIconAlone() {
		List<Entry> merged = Merge([new(GroupIcon, "MAINICON", [1]), new(GroupIcon, 32512, [2])], [new(GroupIcon, "WXICON_AAA", [9])]);

		Assert.DoesNotContain(merged, entry => entry.Name == WxKitMergeResources.FirstIconName);
		Assert.Equal(3, merged.Count);
	}

	[Fact]
	public void AddsNoIconToAnApplicationWithoutOne() {
		List<Entry> merged = Merge([new(16, 1, [1, 2])], [new(GroupIcon, "WXICON_AAA", [9])]);

		Assert.DoesNotContain(merged, entry => entry.Name == WxKitMergeResources.FirstIconName);
		Assert.Equal(["#1", "WXICON_AAA"], merged.Select(entry => entry.Name));
	}

	private static List<Entry> Merge(Entry[] application, Entry[] wxWidgets) {
		string folder = Directory.CreateTempSubdirectory("wxkit-resources-").FullName;
		try {
			string assembly = Path.Combine(folder, "application.dll");
			string resources = Path.Combine(folder, "wxkit.res");
			string output = Path.Combine(folder, "merged.res");
			File.WriteAllBytes(assembly, PortableExecutable(application));
			File.WriteAllBytes(resources, ResFile(wxWidgets));
			BuildEngine engine = new();
			WxKitMergeResources task = new() { BuildEngine = engine, Assembly = assembly, Resources = [new TaskItem(resources)], Output = output };
			Assert.True(task.Execute(), string.Join(Environment.NewLine, engine.Errors));
			return ReadResFile(File.ReadAllBytes(output));
		} finally {
			Directory.Delete(folder, recursive: true);
		}
	}

	// Just enough of a PE file for the task: the header, one section, and a resource directory three levels deep.
	private static byte[] PortableExecutable(Entry[] resources) {
		const int header = 0x40, optional = header + 24, sections = optional + 240, raw = 0x200, rva = 0x1000;
		byte[] section = ResourceSection(resources, rva);
		byte[] image = new byte[raw + section.Length];
		BitConverter.GetBytes(header).CopyTo(image, 0x3C);
		BitConverter.GetBytes(0x00004550u).CopyTo(image, header);
		BitConverter.GetBytes((ushort)1).CopyTo(image, header + 6);
		BitConverter.GetBytes((ushort)240).CopyTo(image, header + 20);
		BitConverter.GetBytes((ushort)0x20B).CopyTo(image, optional);
		BitConverter.GetBytes(rva).CopyTo(image, optional + 112 + 2 * 8);
		BitConverter.GetBytes(section.Length).CopyTo(image, optional + 112 + 2 * 8 + 4);
		BitConverter.GetBytes(section.Length).CopyTo(image, sections + 8);
		BitConverter.GetBytes(rva).CopyTo(image, sections + 12);
		BitConverter.GetBytes(section.Length).CopyTo(image, sections + 16);
		BitConverter.GetBytes(raw).CopyTo(image, sections + 20);
		section.CopyTo(image, raw);
		return image;
	}

	// Types, then names, then one language each, then the data entries, the names' text, and the data.
	private static byte[] ResourceSection(Entry[] resources, int rva) {
		List<IGrouping<ushort, Entry>> types = [.. resources.GroupBy(entry => entry.Type)];
		int typeDirectories = 16 + 8 * types.Count;
		int nameDirectories = typeDirectories + types.Sum(type => 16 + 8 * type.Count());
		int dataEntries = nameDirectories + resources.Length * (16 + 8);
		int texts = dataEntries + resources.Length * 16;
		int datas = texts + resources.Where(entry => entry.Text is not null).Sum(entry => 2 + 2 * entry.Text!.Length);
		datas = (datas + 3) & ~3;
		byte[] section = new byte[datas + resources.Sum(entry => (entry.Data.Length + 3) & ~3)];
		int typeAt = typeDirectories, languageAt = nameDirectories, dataEntryAt = dataEntries, textAt = texts, dataAt = datas, index = 0;
		WriteDirectory(section, 0, types.Count);
		foreach (IGrouping<ushort, Entry> type in types) {
			WriteDirectoryEntry(section, 16 + 8 * index++, type.Key, 0x80000000u | (uint)typeAt);
			WriteDirectory(section, typeAt, type.Count());
			int nameIndex = 0;
			foreach (Entry resource in type) {
				uint name = resource.Id;
				if (resource.Text is not null) {
					name = 0x80000000u | (uint)textAt;
					BitConverter.GetBytes((ushort)resource.Text.Length).CopyTo(section, textAt);
					Encoding.Unicode.GetBytes(resource.Text).CopyTo(section, textAt + 2);
					textAt += 2 + 2 * resource.Text.Length;
				}
				WriteDirectoryEntry(section, typeAt + 16 + 8 * nameIndex++, name, 0x80000000u | (uint)languageAt);
				WriteDirectory(section, languageAt, 1);
				WriteDirectoryEntry(section, languageAt + 16, 0x409, (uint)dataEntryAt);
				BitConverter.GetBytes(rva + dataAt).CopyTo(section, dataEntryAt);
				BitConverter.GetBytes(resource.Data.Length).CopyTo(section, dataEntryAt + 4);
				resource.Data.CopyTo(section, dataAt);
				languageAt += 16 + 8;
				dataEntryAt += 16;
				dataAt += (resource.Data.Length + 3) & ~3;
			}
			typeAt += 16 + 8 * type.Count();
		}
		return section;
	}

	private static void WriteDirectory(byte[] section, int at, int count) => BitConverter.GetBytes((ushort)count).CopyTo(section, at + 14);

	private static void WriteDirectoryEntry(byte[] section, int at, uint name, uint offset) {
		BitConverter.GetBytes(name).CopyTo(section, at);
		BitConverter.GetBytes(offset).CopyTo(section, at + 4);
	}

	private static byte[] ResFile(Entry[] resources) {
		using MemoryStream stream = new();
		using BinaryWriter writer = new(stream);
		foreach (Entry resource in resources.Prepend(new Entry(0, 0, []))) {
			using MemoryStream names = new();
			using (BinaryWriter header = new(names, Encoding.Unicode, leaveOpen: true)) {
				header.Write((ushort)0xFFFF);
				header.Write(resource.Type);
				if (resource.Text is null) {
					header.Write((ushort)0xFFFF);
					header.Write(resource.Id);
				} else {
					header.Write(Encoding.Unicode.GetBytes(resource.Text + "\0"));
				}
				while (names.Length % 4 != 0) header.Write((byte)0);
				header.Write(0u);
				header.Write((ushort)0x1030);
				header.Write((ushort)0x409);
				header.Write(0u);
				header.Write(0u);
			}
			writer.Write(resource.Data.Length);
			writer.Write((int)names.Length + 8);
			writer.Write(names.ToArray());
			writer.Write(resource.Data);
			while (stream.Length % 4 != 0) writer.Write((byte)0);
		}
		return stream.ToArray();
	}

	private static List<Entry> ReadResFile(byte[] file) {
		List<Entry> entries = [];
		int position = 0;
		while (position + 8 <= file.Length) {
			int dataSize = BitConverter.ToInt32(file, position);
			int headerSize = BitConverter.ToInt32(file, position + 4);
			int cursor = position + 8;
			Assert.Equal(0xFFFF, BitConverter.ToUInt16(file, cursor));
			ushort type = BitConverter.ToUInt16(file, cursor + 2);
			cursor += 4;
			string name;
			if (BitConverter.ToUInt16(file, cursor) == 0xFFFF) {
				name = "#" + BitConverter.ToUInt16(file, cursor + 2);
			} else {
				int end = cursor;
				while (BitConverter.ToUInt16(file, end) != 0) end += 2;
				name = Encoding.Unicode.GetString(file, cursor, end - cursor);
			}
			if (!(type == 0 && dataSize == 0)) entries.Add(new Entry(type, name, file[(position + headerSize)..(position + headerSize + dataSize)]));
			position = (position + headerSize + dataSize + 3) & ~3;
		}
		return entries;
	}

	private sealed class Entry {
		public Entry(ushort type, ushort id, byte[] data) {
			Type = type;
			Id = id;
			Data = data;
		}

		public Entry(ushort type, string name, byte[] data) {
			Type = type;
			Text = name;
			Data = data;
		}

		public ushort Type { get; }

		public ushort Id { get; }

		public string? Text { get; }

		public byte[] Data { get; }

		// How a read entry names itself: its text, or its number after #.
		public string Name => Text ?? "#" + Id;
	}

	private sealed class BuildEngine : IBuildEngine {
		public List<string> Errors { get; } = [];

		public bool ContinueOnError => false;

		public int LineNumberOfTaskNode => 0;

		public int ColumnNumberOfTaskNode => 0;

		public string ProjectFileOfTaskNode => string.Empty;

		public bool BuildProjectFile(string projectFileName, string[] targetNames, IDictionary globalProperties, IDictionary targetOutputs) => false;

		public void LogCustomEvent(CustomBuildEventArgs e) { }

		public void LogErrorEvent(BuildErrorEventArgs e) => Errors.Add(e.Message ?? string.Empty);

		public void LogMessageEvent(BuildMessageEventArgs e) { }

		public void LogWarningEvent(BuildWarningEventArgs e) { }
	}
}
