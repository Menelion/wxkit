using WxKit.Interop;

namespace WxKit;

public unsafe partial class Icon {
	/// <summary>
	/// Loads an icon from a file, and returns null if it could not, such as when the file is
	/// missing or is not an icon.
	/// </summary>
	/// <param name="fileName">The file's path.</param>
	/// <param name="type">The format, or null for the platform's default, which is ICO on Windows.</param>
	/// <param name="desiredSize">For a file with several sizes, the size to load, or null for the default.</param>
	public static Icon? FromFile(string fileName, BitmapType? type = null, Size? desiredSize = null) {
		ArgumentNullException.ThrowIfNull(fileName);
		Application.VerifyAccess();
		Size size = desiredSize ?? new Size(-1, -1);
		Icon icon;
		using (QuietLog.Start()) fixed (char* characters = fileName) icon = new(WxKitNative.IconNewStringBitmapTypeIntInt(characters, (nuint)fileName.Length, (int)(type ?? default), (byte)(type is null ? 0 : 1), size.Width, size.Height));
		if (icon.IsOk) return icon;
		icon.Dispose();
		return null;
	}

	/// <summary>
	/// Loads every icon in a file, such as each size an ICO file holds, and returns none if it could
	/// not, such as when the file is missing or is not an icon. ICO, CUR, and ANI files can always be
	/// read, and other formats once their handler is added, such as with <see cref="Image.AddPngHandler"/>.
	/// </summary>
	/// <param name="fileName">The file's path.</param>
	/// <param name="type">The format, or null to tell it from the file.</param>
	public static IReadOnlyList<Icon> AllFromFile(string fileName, BitmapType? type = null) {
		ArgumentNullException.ThrowIfNull(fileName);
		Application.VerifyAccess();
		WxKitNative.ImageAddIconHandler();
		WxkObject* bundle;
		using (QuietLog.Start()) fixed (char* characters = fileName) bundle = WxKitNative.IconBundleFromFile(characters, NativeString.Length(fileName), (int)(type ?? BitmapType.Any));
		return IconBundle.Take(bundle);
	}

	/// <summary>Makes an icon from a bitmap, such as one drawn or loaded from a PNG file.</summary>
	public static Icon FromBitmap(Bitmap bitmap) {
		ArgumentNullException.ThrowIfNull(bitmap);
		Application.VerifyAccess();
		Icon icon = new(WxKitNative.IconNewDefault());
		WxKitNative.IconCopyFromBitmap(icon.Native, bitmap.Native);
		return icon;
	}
}

public unsafe partial class Cursor {
	/// <summary>
	/// Loads a cursor from a file, and returns null if it could not, such as when the file is
	/// missing or is not a cursor or an image.
	/// </summary>
	/// <param name="fileName">The file's path.</param>
	/// <param name="type">The format, or null for the platform's default, which is CUR on Windows.</param>
	/// <param name="hotSpot">Where in the cursor it points, for a format that doesn't say, such as PNG.</param>
	public static Cursor? FromFile(string fileName, BitmapType? type = null, Point hotSpot = default) {
		ArgumentNullException.ThrowIfNull(fileName);
		Application.VerifyAccess();
		Cursor cursor;
		using (QuietLog.Start()) fixed (char* characters = fileName) cursor = new(WxKitNative.CursorNewStringBitmapTypeIntInt(characters, (nuint)fileName.Length, (int)(type ?? default), (byte)(type is null ? 0 : 1), hotSpot.X, hotSpot.Y));
		if (cursor.IsOk) return cursor;
		cursor.Dispose();
		return null;
	}
}
