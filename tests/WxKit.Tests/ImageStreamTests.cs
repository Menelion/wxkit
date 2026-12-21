namespace WxKit.Tests;

public class ImageStreamTests {
	private static readonly byte[] PngSignature = [0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A];

	[Fact]
	public Task SavesAndLoadsAPng() => Gui.Run(() => {
		Image.AddPngHandler();
		using Image original = Pattern();
		using MemoryStream saved = new();
		original.Save(saved, BitmapType.Png);
		Assert.Equal(PngSignature, saved.ToArray()[..8]);
		saved.Position = 0;
		using Image loaded = Image.FromStream(saved);
		Assert.Equal(new Size(4, 3), loaded.Size);
		Assert.Equal((byte)200, loaded.GetRgb(new Point(1, 2)).R);
		Assert.Equal((byte)100, loaded.GetRgb(new Point(3, 0)).G);
		Assert.Equal(saved.Length, saved.Position);
	});

	[Fact]
	public Task LoadsNothingPastAStreamsEnd() => Gui.Run(() => {
		Image.AddPngHandler();
		using Image original = Pattern();
		using MemoryStream saved = new();
		original.Save(saved, BitmapType.Png);
		saved.Position = saved.Length + 1000;
		Assert.Throws<IOException>(() => Image.FromStream(saved, BitmapType.Png));
	});

	// No test adds the TGA handler.
	[Fact]
	public Task SavesNothingInAFormatWithoutAHandler() => Gui.Run(() => {
		string folder = Directory.CreateTempSubdirectory("wxkit-save-").FullName;
		try {
			string kept = Path.Combine(folder, "kept.tga");
			File.WriteAllBytes(kept, [1, 2, 3]);
			string missing = Path.Combine(folder, "missing.tga");
			using Image image = Pattern();
			Assert.Throws<IOException>(() => image.Save(kept, BitmapType.Tga));
			Assert.Throws<IOException>(() => image.Save(kept, "image/tga"));
			Assert.Throws<IOException>(() => image.Save(missing, BitmapType.Tga));
			Assert.Throws<IOException>(() => image.Save(missing, "image/tga"));
			Assert.Throws<IOException>(() => image.Save(missing));
			Assert.Throws<IOException>(() => image.Save(Path.Combine(folder, "unknown.extension")));
			using Bitmap bitmap = new(image);
			Assert.Throws<IOException>(() => bitmap.Save(kept, BitmapType.Tga));
			Assert.Throws<IOException>(() => bitmap.Save(missing, BitmapType.Tga));
			Assert.Equal([1, 2, 3], File.ReadAllBytes(kept));
			Assert.False(File.Exists(missing));
			string bmp = Path.Combine(folder, "saved.bmp");
			bitmap.Save(bmp, BitmapType.Bmp);
			image.Save(Path.Combine(folder, "by-extension.bmp"));
			Assert.Equal("BM"u8.ToArray(), File.ReadAllBytes(bmp)[..2]);
		} finally {
			Directory.Delete(folder, recursive: true);
		}
	});

	// No test adds the JPEG handler, so only wxGTK's gdk-pixbuf path can write JPEG.
	[Fact]
	public Task SavesABitmapThroughGdkPixbufOnLinux() => Gui.Run(() => {
		string folder = Directory.CreateTempSubdirectory("wxkit-save-").FullName;
		try {
			string bitmapFile = Path.Combine(folder, "bitmap.jpg");
			string imageFile = Path.Combine(folder, "image.jpg");
			using Image image = Pattern();
			using Bitmap bitmap = new(image);
			if (OperatingSystem.IsLinux()) bitmap.Save(bitmapFile, BitmapType.Jpeg);
			else Assert.Throws<IOException>(() => bitmap.Save(bitmapFile, BitmapType.Jpeg));
			Assert.Equal(OperatingSystem.IsLinux(), File.Exists(bitmapFile));
			if (OperatingSystem.IsLinux()) Assert.Equal(new byte[] { 0xFF, 0xD8 }, File.ReadAllBytes(bitmapFile)[..2]);
			Assert.Throws<IOException>(() => image.Save(imageFile, BitmapType.Jpeg));
			Assert.False(File.Exists(imageFile));
		} finally {
			Directory.Delete(folder, recursive: true);
		}
	});

	[Fact]
	public Task SavesABmpWithoutAHandler() => Gui.Run(() => {
		using Image original = Pattern();
		using MemoryStream saved = new();
		original.Save(saved, BitmapType.Bmp);
		Assert.Equal("BM"u8.ToArray(), saved.ToArray()[..2]);
		saved.Position = 0;
		using Image loaded = Image.FromStream(saved, BitmapType.Bmp);
		Assert.Equal((byte)200, loaded.GetRgb(new Point(1, 2)).R);
	});

	[Fact]
	public Task SaysWhenDataIsNotAnImage() => Gui.Run(() => {
		Image.AddPngHandler();
		Assert.Throws<IOException>(() => Image.FromStream(new MemoryStream("not an image"u8.ToArray())));
		Assert.Throws<IOException>(() => Image.FromStream(new MemoryStream()));
	});

	[Fact]
	public Task ReadsFromWhereAStreamIs() => Gui.Run(() => {
		Image.AddPngHandler();
		using Image original = Pattern();
		using MemoryStream png = new();
		original.Save(png, BitmapType.Png);
		using MemoryStream prefixed = new();
		prefixed.Write("junk"u8);
		png.WriteTo(prefixed);
		prefixed.Position = 4;
		using Image fromMemory = Image.FromStream(prefixed, BitmapType.Png);
		using BufferedStream buffered = new(new MemoryStream(png.ToArray()));
		using Image fromStream = Image.FromStream(buffered);
		Assert.Equal((byte)100, fromStream.GetRgb(new Point(3, 0)).G);
	});

	[Fact]
	public Task SavesABitmapAsBytesForAnotherLibrary() => Gui.Run(() => {
		Image.AddPngHandler();
		using Image original = Pattern();
		using Bitmap bitmap = new(original);
		using Image? converted = bitmap.ConvertToImage();
		Assert.NotNull(converted);
		using MemoryStream png = new();
		converted.Save(png, BitmapType.Png);
		Assert.Equal(PngSignature, png.ToArray()[..8]);
	});

	[Fact]
	public Task SaysWhyAFileCantBeLoadedOrSaved() => Gui.WithFrame(frame => {
		string folder = Directory.CreateTempSubdirectory("wxkit-files-").FullName;
		try {
			string missing = Path.Combine(folder, "missing.bmp");
			Assert.Equal(missing, Assert.Throws<FileNotFoundException>(() => Image.FromFile(missing)).FileName);
			Assert.Throws<FileNotFoundException>(() => Bitmap.FromFile(missing));
			Assert.Throws<FileNotFoundException>(() => Icon.AllFromFile(missing));
			string wrong = Path.Combine(folder, "wrong.bmp");
			File.WriteAllText(wrong, "not an image");
			IOException error = Assert.Throws<IOException>(() => Image.FromFile(wrong));
			string opening = $"'{wrong}' could not be loaded. ";
			Assert.StartsWith(opening, error.Message);
			Assert.True(error.Message.Length > opening.Length);
			using Image image = Pattern();
			string nowhere = Path.Combine(folder, "nowhere", "saved.bmp");
			Assert.Contains("nowhere", Assert.Throws<IOException>(() => image.Save(nowhere, BitmapType.Bmp)).Message);
			TextCtrl text = new(frame, "hello", style: TextCtrlStyle.MultiLine);
			Assert.Throws<IOException>(() => text.Save());
			Assert.Throws<IOException>(() => text.Save(nowhere));
			Assert.Throws<FileNotFoundException>(() => text.Load(missing));
			string saved = Path.Combine(folder, "saved.txt");
			text.Save(saved);
			text.Value = "goodbye";
			text.Load(saved);
			Assert.Equal("hello", text.Value);
			text.AppendText(" again");
			text.Save();
			Assert.Equal("hello again", File.ReadAllText(saved).TrimEnd());
			StyledTextCtrl editor = new(frame);
			editor.Load(saved);
			Assert.StartsWith("hello again", editor.Value);
			editor.Save(saved);
			Assert.Throws<IOException>(() => editor.Save(nowhere));
			Assert.Throws<FileNotFoundException>(() => editor.Load(missing));
		} finally {
			Directory.Delete(folder, recursive: true);
		}
	});

	private static Image Pattern() {
		Image image = new(4, 3);
		image.SetRgb(new Point(1, 2), new Color(200, 0, 0));
		image.SetRgb(new Point(3, 0), new Color(0, 100, 0));
		return image;
	}
}
