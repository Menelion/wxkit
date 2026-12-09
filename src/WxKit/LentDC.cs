using WxKit.Interop;

namespace WxKit;

public unsafe partial class DC {
	private DC(WxkObject* native, bool owns) : base(native, owns) {
	}

	// A DC wxWidgets owns, which it lends for the length of a call, such as a printout's page.
	// Disposing it, when the call returns, only stops it being used.
	internal static DC Lend(WxkObject* native) => new(native, owns: false);

	/// <summary>
	/// The platform's own handle for the drawing context, for calling native APIs: an HDC on
	/// Windows, a CGContextRef on macOS, and a cairo_t* on Linux, or 0 when the context has none. It is only valid until the context is disposed, or a
	/// memory DC's bitmap is changed. Wraps GetHandle.
	/// </summary>
	public nint NativeHandle => (nint)WxKitNative.DCGetHandle(Native);

	/// <summary>
	/// Whether text is drawn without its background, which is true to begin with. When it is false,
	/// the text's cells are filled with <see cref="TextBackground"/>, and on Windows, so are the gaps
	/// in a hatched brush's pattern and a dashed pen's line. Wraps GetBackgroundMode and SetBackgroundMode.
	/// </summary>
	public bool IsBackgroundTransparent {
		get => WxKitNative.DCGetBackgroundMode(Native) != (int)BrushStyle.Solid;
		set => WxKitNative.DCSetBackgroundMode(Native, (int)(value ? BrushStyle.Transparent : BrushStyle.Solid));
	}

	/// <summary>
	/// Copies what the DC has drawn into a new bitmap, the application's to dispose, or returns
	/// null where the platform or the kind of DC can't, such as a printer's. Wraps GetAsBitmap.
	/// </summary>
	/// <param name="area">The part to copy, in device units, or null for all of it.</param>
	public Bitmap? ToBitmap(Rect? area = null) {
		Bitmap? whole = Bitmap.Take(WxKitNative.DCGetAsBitmap(Native));
		if (whole is null || area is not Rect part) return whole;
		using (whole) return whole.GetSubBitmap(part);
	}

	/// <summary>Where the device's origin is, in device units, which is its top left corner to begin with.</summary>
	public Point DeviceOrigin {
		get => WxKitNative.DCGetDeviceOrigin(Native);
		set => WxKitNative.DCSetDeviceOrigin(Native, value.X, value.Y);
	}

	/// <summary>Where the logical origin is, in logical units.</summary>
	public Point LogicalOrigin {
		get => WxKitNative.DCGetLogicalOrigin(Native);
		set => WxKitNative.DCSetLogicalOrigin(Native, value.X, value.Y);
	}

	/// <summary>How much the application scales what it draws, across and down, which is 1 and 1 to begin with.</summary>
	public (double X, double Y) UserScale {
		get {
			double x = 0;
			double y = 0;
			WxKitNative.DCGetUserScale(Native, &x, &y);
			return (x, y);
		}
		set => WxKitNative.DCSetUserScale(Native, value.X, value.Y);
	}

	/// <summary>How much the device scales logical units, across and down, which the mapping mode sets.</summary>
	public (double X, double Y) LogicalScale {
		get {
			double x = 0;
			double y = 0;
			WxKitNative.DCGetLogicalScale(Native, &x, &y);
			return (x, y);
		}
		set => WxKitNative.DCSetLogicalScale(Native, value.X, value.Y);
	}
}
