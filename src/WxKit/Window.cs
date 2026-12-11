using WxKit.Interop;

namespace WxKit;

// The parts of Window the generator cannot write: the sizer the window owns, which WxKit tracks so
// it knows when wxWidgets destroys it, and the platform's own handle.
/// <remarks>
/// wxWidgets owns every window. A child belongs to its parent and is destroyed with it, and a
/// top-level window is destroyed when it closes. Call <see cref="Destroy"/> to destroy one yourself.
/// </remarks>
public unsafe partial class Window {
	private Sizer? _sizer;

	/// <summary>
	/// The platform's own handle for the window, for calling native APIs: an HWND on Windows, an
	/// NSView* on macOS, and a GtkWidget* on Linux. It is only valid until the window is destroyed.
	/// </summary>
	public nint NativeHandle => (nint)WxKitNative.WindowGetHandle(Native);

	// The label a screen reader names the window by: the static text just before it, past any live
	// region, whose text is announced rather than read as a label.
	internal StaticText? LabelBefore() {
		Window? sibling = PreviousSibling;
		while (sibling is LiveRegion) sibling = sibling.PreviousSibling;
		return sibling as StaticText;
	}

	/// <summary>
	/// The sizer that lays out the window's children, or null for none. A sizer belongs to the
	/// window it is set on: replacing it, or destroying the window, destroys it.
	/// </summary>
	public Sizer? Sizer {
		get {
			_ = Native;
			return _sizer;
		}
		set {
			WxkWindow* native = Native;
			if (ReferenceEquals(value, _sizer)) return;
			value?.Attach(this);
			WxKitNative.WindowSetSizer(native, value is null ? null : value.Native, 1);
			_sizer?.MarkDestroyed();
			_sizer = value;
		}
	}

	internal WxkWindow* Native => (WxkWindow*)Handle;

	/// <summary>
	/// Where the window is and how big, relative to its parent, or to the screen for a top-level
	/// window. Setting it moves and sizes the window. Wraps GetRect and SetSize.
	/// </summary>
	public Rect Rect {
		get => WxKitNative.WindowGetRect(Native);
		set => WxKitNative.WindowSetSizeRect(Native, value);
	}

	/// <summary>
	/// Names the window for screen readers, in place of the name the platform gives it, such as
	/// for a button that shows only an icon. Wraps SetAccessibleName, which wxWidgets only
	/// implements on Windows, so on Linux and macOS WxKit sets the name through ATK and
	/// NSAccessibility.
	/// </summary>
	public void SetAccessibleName(string name) {
		ArgumentNullException.ThrowIfNull(name);
		fixed (char* text = name) WxKitNative.WindowSetAccessibleName(Native, text, NativeString.Length(name));
	}

	/// <summary>
	/// The tooltip that shows when the pointer rests on the window, which is empty when it has
	/// none, and setting it empty takes it away. A button that shows only an icon is named by its
	/// tooltip for screen readers, unless <see cref="SetAccessibleName"/> gave it a name. Wraps
	/// GetToolTipText, SetToolTip, and UnsetToolTip.
	/// </summary>
	public string ToolTipText {
		get => NativeString.Take(WxKitNative.WindowGetToolTipText(Native));
		set {
			ArgumentNullException.ThrowIfNull(value);
			if (value.Length == 0) {
				WxKitNative.WindowUnsetToolTip(Native);
				return;
			}
			fixed (char* chars = value) WxKitNative.WindowSetToolTip(Native, chars, NativeString.Length(value));
		}
	}

	private protected override void OnDestroyed() {
		_sizer?.MarkDestroyed();
		_sizer = null;
	}

	internal static WxkWindow* NativeOf(Window? window) => window is null ? null : window.Native;
}

// The menu bar a frame owns, which WxKit keeps so the getter returns the same object.
public unsafe partial class Frame {
	private MenuBar? _menuBar;

	/// <summary>The frame's menu bar. Setting it gives the menu bar to the frame, which destroys it along with itself, or when another replaces it.</summary>
	public MenuBar? MenuBar {
		get {
			WxkWindow* native = Native;
			// A frame WxKit didn't make, such as one from XRC, may have a menu bar already.
			if (_menuBar is null || _menuBar.IsDisposed) _menuBar = ObjectRegistry.Wrap<MenuBar>(WxKitNative.FrameGetMenuBar(native));
			return _menuBar;
		}
		set {
			WxkWindow* native = Native;
			MenuBar? replaced = MenuBar;
			if (ReferenceEquals(value, replaced)) return;
			WxKitNative.FrameSetMenuBar(native, NativeOf(value));
			_menuBar = value;
			// wxWidgets only detaches the menu bar it replaces, so the frame destroys it, as it would have
			// with itself.
			if (replaced is not null && !replaced.IsDisposed) replaced.Destroy();
		}
	}
}

// A scrolled window's scroll bars, refreshed unless told not to, which wxWidgets says as noRefresh.
public unsafe partial class ScrolledWindow {
	/// <summary>
	/// Sets up vertical and/or horizontal scrollbars: the pixels a unit scrolls, the units the
	/// window scrolls through, and the position to scroll to, in units, refreshing the window unless
	/// <paramref name="refresh"/> is false. Wraps SetScrollbars.
	/// </summary>
	public void SetScrollBars(int pixelsPerUnitX, int pixelsPerUnitY, int unitsX, int unitsY, int xPosition = 0, int yPosition = 0, bool refresh = true) => WxKitNative.ScrolledWindowSetScrollbars(Native, pixelsPerUnitX, pixelsPerUnitY, unitsX, unitsY, xPosition, yPosition, refresh ? (byte)0 : (byte)1);
}
