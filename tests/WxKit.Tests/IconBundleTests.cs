namespace WxKit.Tests;

public class IconBundleTests {
	private static Icon Square(int size) => Icon.FromBitmap(new Bitmap(new Image(size, size)));

	// An ICO file of one 32-bit image of each size, each opaque gray.
	private static byte[] IconFile(params int[] sizes) {
		using MemoryStream stream = new();
		using BinaryWriter writer = new(stream);
		writer.Write((ushort)0);
		writer.Write((ushort)1);
		writer.Write((ushort)sizes.Length);
		int offset = 6 + (16 * sizes.Length);
		foreach (int size in sizes) {
			int length = 40 + (size * size * 4) + (((size + 31) / 32) * 4 * size);
			writer.Write((byte)size);
			writer.Write((byte)size);
			writer.Write((ushort)0);
			writer.Write((ushort)1);
			writer.Write((ushort)32);
			writer.Write(length);
			writer.Write(offset);
			offset += length;
		}
		foreach (int size in sizes) {
			writer.Write(40);
			writer.Write(size);
			writer.Write(size * 2);
			writer.Write((ushort)1);
			writer.Write((ushort)32);
			writer.Write(new byte[24]);
			for (int pixel = 0; pixel < size * size; pixel++) writer.Write(0xFF808080u);
			writer.Write(new byte[((size + 31) / 32) * 4 * size]);
		}
		return stream.ToArray();
	}

	[Fact]
	public Task GivesAWindowItsIconInEverySize() => Gui.WithFrame(frame => {
		frame.Icons = [Square(16), Square(32), Square(48)];
		Assert.Equal([new Size(16, 16), new Size(32, 32), new Size(48, 48)], frame.Icons.Select(static icon => icon.Size));
		frame.Icon = Square(24);
		Assert.Equal([new Size(24, 24)], frame.Icons.Select(static icon => icon.Size));
		frame.Icons = [];
		Assert.Empty(frame.Icons);
	});

	[Fact]
	public Task LoadsEveryIconInAFile() => Gui.Run(() => {
		string path = Path.Combine(Path.GetTempPath(), $"wxkit-{Guid.NewGuid():N}.ico");
		File.WriteAllBytes(path, IconFile(16, 32));
		try {
			Assert.Equal([new Size(16, 16), new Size(32, 32)], Icon.AllFromFile(path).Select(static icon => icon.Size));
			File.WriteAllText(path, "Not an icon.");
			Assert.Throws<IOException>(() => Icon.AllFromFile(path));
		} finally {
			File.Delete(path);
		}
		Assert.Throws<FileNotFoundException>(() => Icon.AllFromFile(path));
	});

	[Fact]
	public Task GivesTheArtProvidersIconInEverySizeItHas() => Gui.Run(() => {
		IReadOnlyList<Icon> icons = ArtProvider.GetIconBundle(ArtId.Error, ArtClient.FrameIcon);
		Assert.NotEmpty(icons);
		Assert.All(icons, static icon => Assert.True(icon.IsOk));
		Assert.Empty(ArtProvider.GetIconBundle(new ArtId("wxkit-no-such-art")));
	});
}
