using WxKit.Interop;

namespace WxKit;

public unsafe partial class Image {
	/// <summary>
	/// Loads an image from a file in a format whose handler was added, such as with
	/// <see cref="AddPngHandler"/>. BMP needs no handler. Wraps LoadFile.
	/// </summary>
	/// <param name="fileName">The file's path.</param>
	/// <param name="type">The format, or <see cref="BitmapType.Any"/> to find it from the file.</param>
	/// <param name="index">For a format with several images in a file, such as ICO, the one to load, or -1 for the default.</param>
	/// <exception cref="FileNotFoundException">The file isn't there.</exception>
	/// <exception cref="IOException">The file can't be read, isn't an image, or is in a format whose handler was not added.</exception>
	public static Image FromFile(string fileName, BitmapType type = BitmapType.Any, int index = -1) {
		ArgumentNullException.ThrowIfNull(fileName);
		Application.VerifyAccess();
		using LogCapture log = LogCapture.Start();
		fixed (char* characters = fileName) return Loaded(new Image(WxKitNative.ImageNewStringBitmapTypeInt(characters, (nuint)fileName.Length, (int)type, index)), log, fileName);
	}

	/// <summary>Loads an image from a file whose format is given as a MIME type, such as image/png. Wraps LoadFile.</summary>
	/// <param name="fileName">The file's path.</param>
	/// <param name="mimeType">The format's MIME type.</param>
	/// <param name="index">For a format with several images in a file, such as ICO, the one to load, or -1 for the default.</param>
	/// <exception cref="FileNotFoundException">The file isn't there.</exception>
	/// <exception cref="IOException">The file can't be read, isn't an image, or is in a format whose handler was not added.</exception>
	public static Image FromFile(string fileName, string mimeType, int index = -1) {
		ArgumentNullException.ThrowIfNull(fileName);
		ArgumentNullException.ThrowIfNull(mimeType);
		Application.VerifyAccess();
		using LogCapture log = LogCapture.Start();
		fixed (char* characters = fileName, mime = mimeType) return Loaded(new Image(WxKitNative.ImageNewStringStringInt(characters, (nuint)fileName.Length, mime, (nuint)mimeType.Length, index)), log, fileName);
	}

	/// <summary>
	/// Loads an image from a stream that holds a file in a format whose handler was added, such as
	/// with <see cref="AddPngHandler"/>. BMP needs no handler. Reads the stream to its end.
	/// </summary>
	/// <param name="stream">The stream, such as a <see cref="MemoryStream"/> of a PNG file's bytes.</param>
	/// <param name="type">The format, or <see cref="BitmapType.Any"/> to find it from the data.</param>
	/// <param name="index">For a format with several images in a file, such as ICO, the one to load, or -1 for the default.</param>
	/// <exception cref="IOException">The stream can't be read, doesn't hold an image, or holds one in a format whose handler was not added.</exception>
	public static Image FromStream(Stream stream, BitmapType type = BitmapType.Any, int index = -1) {
		ArgumentNullException.ThrowIfNull(stream);
		Application.VerifyAccess();
		ArraySegment<byte> data = StreamBytes.ReadToEnd(stream);
		using LogCapture log = LogCapture.Start();
		Image image = Empty();
		fixed (byte* bytes = data.AsSpan()) _ = WxKitNative.ImageLoadData(image.Native, bytes, (nuint)data.Count, (int)type, index);
		return Loaded(image, log, null);
	}

	internal static Image Empty() => new(WxKitNative.ImageNewDefault());

	internal static IOException NoHandler(string format) => new($"Nothing can write the format {format}. Add its handler first, such as with Image.AddPngHandler.");

	private static Image Loaded(Image image, LogCapture log, string? fileName) {
		if (image.IsOk) return image;
		image.Dispose();
		throw log.NotLoaded(fileName);
	}

	/// <summary>
	/// Saves the image to a stream, as a file in a format whose handler was added, such as with
	/// <see cref="AddPngHandler"/>. BMP needs no handler. Wraps SaveFile.
	/// </summary>
	/// <exception cref="IOException">The stream can't be written, or nothing can write the format.</exception>
	public void Save(Stream stream, BitmapType type) {
		ArgumentNullException.ThrowIfNull(stream);
		Application.VerifyAccess();
		if (WxKitNative.ImageCanSave((int)type, null, 0) == 0) throw NoHandler(type.ToString());
		using LogCapture log = LogCapture.Start();
		nuint size;
		byte* data = WxKitNative.ImageSaveData(Native, (int)type, &size);
		if (data is null) throw log.NotSaved(null);
		try {
			stream.Write(new ReadOnlySpan<byte>(data, checked((int)size)));
		} finally {
			WxKitNative.BytesFree(data);
		}
	}

	/// <summary>
	/// Saves the image to a file in a format whose handler was added, such as with
	/// <see cref="AddPngHandler"/>. BMP needs no handler. Without the handler, the file isn't
	/// created, or changed when it is there. Wraps SaveFile.
	/// </summary>
	/// <exception cref="IOException">The file can't be written, or nothing can write the format.</exception>
	public void Save(string fileName, BitmapType type) {
		ArgumentNullException.ThrowIfNull(fileName);
		WxkObject* native = Native;
		if (WxKitNative.ImageCanSave((int)type, null, 0) == 0) throw NoHandler(type.ToString());
		using LogCapture log = LogCapture.Start();
		byte saved;
		fixed (char* text = fileName) saved = WxKitNative.ImageSaveFileStringBitmapType(native, text, NativeString.Length(fileName), (int)type);
		if (saved == 0) throw log.NotSaved(fileName);
	}

	/// <summary>
	/// Saves the image to a file in a format given as a MIME type, such as image/png, whose handler
	/// was added. Without the handler, the file isn't created, or changed when it is there. Wraps
	/// SaveFile.
	/// </summary>
	/// <exception cref="IOException">The file can't be written, or nothing can write the format.</exception>
	public void Save(string fileName, string mimeType) {
		ArgumentNullException.ThrowIfNull(fileName);
		ArgumentNullException.ThrowIfNull(mimeType);
		WxkObject* native = Native;
		fixed (char* mime = mimeType) {
			if (WxKitNative.ImageCanSave(0, mime, NativeString.Length(mimeType)) == 0) throw NoHandler(mimeType);
		}
		using LogCapture log = LogCapture.Start();
		byte saved;
		fixed (char* text = fileName, mime = mimeType) saved = WxKitNative.ImageSaveFileStringString(native, text, NativeString.Length(fileName), mime, NativeString.Length(mimeType));
		if (saved == 0) throw log.NotSaved(fileName);
	}

	/// <summary>
	/// Saves the image to a file in the format its extension names, such as .png, whose handler was
	/// added. Without the handler, the file isn't created. Wraps SaveFile.
	/// </summary>
	/// <exception cref="IOException">The file can't be written, or nothing can write the format.</exception>
	public void Save(string fileName) {
		ArgumentNullException.ThrowIfNull(fileName);
		WxkObject* native = Native;
		using LogCapture log = LogCapture.Start();
		byte saved;
		fixed (char* text = fileName) saved = WxKitNative.ImageSaveFileString(native, text, NativeString.Length(fileName));
		if (saved == 0) throw log.NotSaved(fileName);
	}
}
