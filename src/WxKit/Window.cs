using WxKit.Interop;

namespace WxKit;

/// <remarks>
/// wxWidgets owns every window. A child belongs to its parent and is destroyed with it, and a
/// top-level window is destroyed when it closes. Call <see cref="Destroy"/> to destroy one yourself.
/// </remarks>
public unsafe partial class Window {
	private Sizer? _sizer;
	private string? _accessibleName;
	private bool _acceptsDroppedFiles;

	/// <summary>
	/// The platform's own handle for the window, for calling native APIs: an HWND on Windows, an
	/// NSView* on macOS, and a GtkWidget* on Linux. It is only valid until the window is destroyed.
	/// </summary>
	public nint NativeHandle => (nint)WxKitNative.WindowGetHandle(Native);

	// Live regions are skipped: their text is announced, not read as a label.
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
			value?.Claim(this);
			WxKitNative.WindowSetSizer(native, value is null ? null : value.Native, 1);
			_sizer?.MarkDestroyed();
			_sizer = value;
		}
	}

	internal WxkWindow* Native => (WxkWindow*)Handle;

	/// <summary>
	/// Destroys the window, at once, or for a top-level window, once the event loop is idle. A
	/// dialog that is shown modally is closed, as if canceled, and destroyed once it has. Wraps
	/// Destroy.
	/// </summary>
	/// <remarks>
	/// Once wxWidgets is destroying the window or its parent, as while <see cref="Destroying"/> is
	/// raised, it does nothing and returns false: wxWidgets destroys the window anyway, and
	/// destroying it again would free it twice.
	/// </remarks>
	public bool Destroy() {
		if (this is Dialog dialog && dialog.DestroyOnceClosed()) return true;
		if (IsBeingDeleted) return false;
		TakeFromParent();
		return WxKitNative.WindowDestroy(Native) != 0;
	}

	private EventHandler? _destroying;
	private bool _destroyingBound;

	/// <summary>
	/// Raised once, as wxWidgets begins to destroy the window, while it and its native window,
	/// <see cref="NativeHandle"/>, still exist: when it is destroyed, or its parent is, as a frame is
	/// when it closes. A parent raises it before its children, and every window raises it before
	/// <see cref="EvtHandler.Disposed"/>. Wraps wxEVT_DESTROY, for this window alone, though wxWidgets
	/// sends a child's on to its parent.
	/// </summary>
	/// <remarks>
	/// A handler is for undoing what the application set on the native window, such as a property
	/// a native API keeps for the handle, which is too late by <see cref="EvtHandler.Disposed"/>.
	/// The window can still be read, but it is going: <see cref="Destroy"/> does nothing, and for a
	/// top-level window, the members of the class derived from <see cref="TopLevelWindow"/> may
	/// already be gone in wxWidgets, as its destructor has run.
	/// </remarks>
	public event EventHandler? Destroying {
		add {
			if (value is null) return;
			if (!_destroyingBound) {
				AddHandler(EventType.Destroying, StandardId.Any, StandardId.Any, OnDestroyEvent, this);
				_destroyingBound = true;
			}
			_destroying += value;
		}
		remove {
			if (IsDisposed) return;
			Application.VerifyAccess();
			_destroying -= value;
		}
	}

	private void OnDestroyEvent(object? sender, CommandEventArgs e) {
		// Left for the window's other handlers and its parent's, as wxWidgets sends it on.
		e.Skip();
		if (!ReferenceEquals(e.Source, this)) return;
		EventHandler? destroying = _destroying;
		_destroying = null;
		destroying?.Invoke(this, EventArgs.Empty);
	}

	// wxWidgets leaves these with a child destroyed on its own, and a frame on Windows with its menu showing.
	private void TakeFromParent() {
		if (this is MenuBar { Frame: Frame frame }) WxKitNative.FrameSetMenuBar(frame.Native, null);
		else if (Parent is BookCtrlBase book && book.FindPage(this) is int page and >= 0) book.RemovePage(page);
		else if (Parent is SplitterWindow splitter && (this == splitter.Window1 || this == splitter.Window2) && !splitter.Unsplit(this)) WxKitNative.SplitterWindowInitialize(splitter.Native, null);
	}

	/// <summary>
	/// Where the window is and how big, relative to its parent, or to the screen for a top-level
	/// window. Setting it moves and sizes the window. Wraps GetRect and SetSize.
	/// </summary>
	public Rect Rect {
		get => WxKitNative.WindowGetRect(Native);
		set => WxKitNative.WindowSetSizeRect(Native, value);
	}

	/// <summary>
	/// The window's name for screen readers, in place of the name the platform gives it, such as
	/// for a button that shows only an icon, or null when it hasn't been set. Setting it null, or
	/// empty, takes the name away. Wraps SetAccessibleName, which wxWidgets only
	/// implements on Windows, so on Linux and macOS WxKit sets the name through ATK and
	/// NSAccessibility. On Windows 11, once a <see cref="WebView"/> has been created in the
	/// process, a control with an accessible object of its own, such as a rich
	/// <see cref="TextCtrl"/>, keeps its role and text but isn't named, since the MSAA dynamic
	/// annotation that names it has no effect from then on.
	/// </summary>
	public string? AccessibleName {
		get => _accessibleName;
		set {
			string name = value ?? string.Empty;
			fixed (char* text = name) WxKitNative.WindowSetAccessibleName(Native, text, NativeString.Length(name));
			_accessibleName = value;
		}
	}

	/// <summary>
	/// Keeps the window from being redrawn until what it returns is disposed, as in
	/// <c>using (list.Freeze()) Fill(list);</c>, so that many changes show at once, without flicker.
	/// Freezes nest. Wraps Freeze.
	/// </summary>
	public WindowFreeze Freeze() => new(this);

	/// <summary>
	/// Whether files can be dropped on the window, which raises its FilesDropped event. A
	/// <see cref="DropTarget"/> takes other data too. Wraps DragAcceptFiles.
	/// </summary>
	public bool AcceptsDroppedFiles {
		get => _acceptsDroppedFiles;
		set {
			WxKitNative.WindowDragAcceptFiles(Native, value ? (byte)1 : (byte)0);
			_acceptsDroppedFiles = value;
		}
	}

	/// <summary>
	/// The tooltip that shows when the pointer rests on the window, which is empty when it has
	/// none, and setting it empty takes it away. A button that shows only an icon is named by its
	/// tooltip for screen readers, unless <see cref="AccessibleName"/> gave it a name. Wraps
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
			if (value is { IsAttached: true }) throw new InvalidOperationException("The menu bar already belongs to another frame.");
			WxKitNative.FrameSetMenuBar(native, NativeOf(value));
			_menuBar = value;
			// wxWidgets only detaches the replaced menu bar, so destroy it.
			if (replaced is not null && !replaced.IsDisposed) replaced.Destroy();
		}
	}
}

public unsafe partial class ScrolledWindow {
	/// <summary>
	/// Sets up vertical and/or horizontal scrollbars: the pixels a unit scrolls, the units the
	/// window scrolls through, and the position to scroll to, in units, refreshing the window unless
	/// <paramref name="refresh"/> is false. Wraps SetScrollbars.
	/// </summary>
	public void SetScrollBars(int pixelsPerUnitX, int pixelsPerUnitY, int unitsX, int unitsY, int xPosition = 0, int yPosition = 0, bool refresh = true) => WxKitNative.ScrolledWindowSetScrollbars(Native, pixelsPerUnitX, pixelsPerUnitY, unitsX, unitsY, xPosition, yPosition, refresh ? (byte)0 : (byte)1);
}
