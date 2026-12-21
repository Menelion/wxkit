using WxKit.Interop;

namespace WxKit;

public unsafe partial class Bitmap {
	/// <summary>Makes a bitmap from an icon, or returns null if it could not. Wraps CopyFromIcon.</summary>
	public static Bitmap? FromIcon(Icon icon) {
		ArgumentNullException.ThrowIfNull(icon);
		Application.VerifyAccess();
		Bitmap bitmap = new(WxKitNative.BitmapNewDefault());
		if (WxKitNative.BitmapCopyFromIcon(bitmap.Native, icon.Native) != 0) return bitmap;
		bitmap.Dispose();
		return null;
	}

	/// <summary>
	/// Makes the bitmap gray, as a disabled control's is, keeping its size and scale.
	/// <see cref="ConvertToDisabled"/> returns a dimmed copy instead.
	/// </summary>
	public void MakeDisabled() => WxKitNative.BitmapMakeDisabled(Native);

	/// <summary>
	/// Scales the bitmap to a size, in pixels, with the fastest quality. To choose the quality, use
	/// <see cref="Image.Rescale"/> on an image.
	/// </summary>
	public void Rescale(Size size) => WxKitNative.BitmapRescale(Native, size);

	/// <summary>
	/// Makes a bitmap whose size is given in device-independent pixels, for a display of this scale,
	/// so it has that many more pixels. Wraps CreateWithDIPSize.
	/// </summary>
	/// <param name="size">The size, in device-independent pixels.</param>
	/// <param name="scale">The display's scale, such as 2 for one of twice the density, which a window's DpiScaleFactor gives.</param>
	/// <param name="depth">The color depth, which is the screen's when left out.</param>
	public static Bitmap FromDipSize(Size size, double scale, int depth = -1) => Create(size, scale, depth, logical: false);

	/// <summary>
	/// Makes a bitmap whose size is given in logical pixels, for a display of this scale. Logical
	/// pixels are the display's own on Windows, and device-independent ones elsewhere. Wraps
	/// CreateWithLogicalSize.
	/// </summary>
	/// <param name="size">The size, in logical pixels.</param>
	/// <param name="scale">The display's scale, such as 2 for one of twice the density.</param>
	/// <param name="depth">The color depth, which is the screen's when left out.</param>
	public static Bitmap FromLogicalSize(Size size, double scale, int depth = -1) => Create(size, scale, depth, logical: true);

	/// <summary>
	/// Saves the bitmap to a file in a format whose handler was added, such as with
	/// <see cref="Image.AddPngHandler"/>. BMP needs no handler, and on Linux, neither does a format
	/// GTK's gdk-pixbuf writes, such as PNG, JPEG, TIFF, or ICO, which the bitmap is saved through
	/// first. Without either, the file isn't created, or changed when it is there. Wraps SaveFile.
	/// </summary>
	/// <exception cref="IOException">The file can't be written, or nothing can write the format.</exception>
	public void Save(string fileName, BitmapType type) {
		ArgumentNullException.ThrowIfNull(fileName);
		WxkObject* native = Native;
		if (WxKitNative.BitmapCanSave((int)type) == 0) throw Image.NoHandler(type.ToString());
		using LogCapture log = LogCapture.Start();
		byte saved;
		fixed (char* text = fileName) saved = WxKitNative.BitmapSaveFile(native, text, NativeString.Length(fileName), (int)type);
		if (saved == 0) throw log.NotSaved(fileName);
	}

	/// <summary>
	/// Loads a bitmap from a file in a format whose handler was added, such as with
	/// <see cref="Image.AddPngHandler"/>, or one the platform reads itself. Wraps LoadFile.
	/// </summary>
	/// <param name="fileName">The file's path.</param>
	/// <param name="type">The format, or null for the platform's default, which finds most from the file.</param>
	/// <exception cref="FileNotFoundException">The file isn't there.</exception>
	/// <exception cref="IOException">The file can't be read, isn't an image, or is in a format whose handler was not added.</exception>
	public static Bitmap FromFile(string fileName, BitmapType? type = null) {
		ArgumentNullException.ThrowIfNull(fileName);
		Application.VerifyAccess();
		using LogCapture log = LogCapture.Start();
		Bitmap bitmap;
		fixed (char* characters = fileName) bitmap = new(WxKitNative.BitmapNewStringBitmapType(characters, (nuint)fileName.Length, (int)(type ?? default), (byte)(type is null ? 0 : 1)));
		if (bitmap.IsOk) return bitmap;
		bitmap.Dispose();
		throw log.NotLoaded(fileName);
	}

	private static Bitmap Create(Size size, double scale, int depth, bool logical) {
		Application.VerifyAccess();
		ArgumentOutOfRangeException.ThrowIfNegativeOrZero(size.Width, nameof(size));
		ArgumentOutOfRangeException.ThrowIfNegativeOrZero(size.Height, nameof(size));
		ArgumentOutOfRangeException.ThrowIfNegativeOrZero(scale);
		Bitmap bitmap = new(WxKitNative.BitmapNewDefault());
		byte created = logical ? WxKitNative.BitmapCreateWithLogicalSize(bitmap.Native, size, scale, depth) : WxKitNative.BitmapCreateWithDIPSize(bitmap.Native, size, scale, depth);
		if (created != 0) return bitmap;
		bitmap.Dispose();
		throw new InvalidOperationException("The bitmap could not be made.");
	}
}
