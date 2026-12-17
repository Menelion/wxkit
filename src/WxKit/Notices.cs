using WxKit.Interop;

namespace WxKit;

/// <summary>
/// A tooltip with a title, an icon, and a pointer at the window it is about, which stays until the
/// user clicks, types, or the time is up, as for telling the user what is wrong with what they
/// typed. Set it up, then call <see cref="ShowFor"/>. Wraps wxRichToolTip.
/// </summary>
/// <example>
/// <code>
/// new RichToolTip("Caps Lock is on", "The password might come out wrong.") { Icon = MessageIcon.Warning }.ShowFor(password);
/// </code>
/// </example>
public sealed unsafe class RichToolTip {
	/// <summary>A tooltip with a title, which can be empty, and a message, which can have more than one line.</summary>
	public RichToolTip(string title, string message) {
		ArgumentNullException.ThrowIfNull(title);
		ArgumentNullException.ThrowIfNull(message);
		Title = title;
		Message = message;
	}

	/// <summary>The title, in bold above the message, or empty for none.</summary>
	public string Title { get; set; }

	/// <summary>The message.</summary>
	public string Message { get; set; }

	/// <summary>The standard icon beside the title, <see cref="MessageIcon.Information"/> unless set, or <see cref="MessageIcon.None"/> for none. <see cref="Bitmap"/> takes its place when set.</summary>
	public MessageIcon Icon { get; set; } = MessageIcon.Information;

	/// <summary>A picture beside the title in place of <see cref="Icon"/>, or null for the icon.</summary>
	public Bitmap? Bitmap { get; set; }

	/// <summary>The tooltip's background, or null for the platform's.</summary>
	public Color? BackgroundColor { get; set; }

	/// <summary>The font of the title, or null for the platform's.</summary>
	public Font? TitleFont { get; set; }

	/// <summary>Where the tooltip's pointer is, which says where it is beside the window. <see cref="TipKind.Auto"/> lets wxWidgets choose.</summary>
	public TipKind TipKind { get; set; } = TipKind.Auto;

	/// <summary>How long the tooltip stays, or <see cref="TimeSpan.Zero"/>, the default, for until the user does something.</summary>
	public TimeSpan Timeout { get; set; }

	/// <summary>How long after <see cref="ShowFor"/> the tooltip appears.</summary>
	public TimeSpan Delay { get; set; }

	/// <summary>
	/// Shows the tooltip pointing at the window, or at a rectangle of it, in its client
	/// coordinates. It goes by itself, and the object can be shown again, for another window or
	/// after a change.
	/// </summary>
	public void ShowFor(Window window, Rect? area = null) {
		ArgumentNullException.ThrowIfNull(window);
		WxkWindow* target = window.Native;
		uint timeout = Milliseconds(Timeout, nameof(Timeout));
		uint delay = Milliseconds(Delay, nameof(Delay));
		WxkRichToolTip* tip;
		fixed (char* title = Title)
		fixed (char* message = Message) {
			tip = WxKitNative.RichToolTipNew(title, NativeString.Length(Title), message, NativeString.Length(Message));
		}
		try {
			if (Bitmap is not null) WxKitNative.RichToolTipSetIconBitmap(tip, Bitmap.Native);
			else WxKitNative.RichToolTipSetIconInt(tip, (int)Icon);
			if (BackgroundColor is not null) WxKitNative.RichToolTipSetBackgroundColour(tip, Color.ToNative(BackgroundColor));
			if (TitleFont is not null) WxKitNative.RichToolTipSetTitleFont(tip, TitleFont.Native);
			WxKitNative.RichToolTipSetTipKind(tip, (int)TipKind);
			if (timeout != 0 || delay != 0) WxKitNative.RichToolTipSetTimeout(tip, timeout, delay);
			if (area is Rect rect) WxKitNative.RichToolTipShowForRect(tip, target, rect);
			else WxKitNative.RichToolTipShowFor(tip, target);
		} finally {
			// The shown tooltip outlives this object.
			WxKitNative.RichToolTipDelete(tip);
		}
	}

	private static uint Milliseconds(TimeSpan time, string name) {
		if (time < TimeSpan.Zero || time.TotalMilliseconds > uint.MaxValue) throw new ArgumentOutOfRangeException(name, time, "The time must be from 0 to about 49 days.");
		return (uint)time.TotalMilliseconds;
	}
}

/// <summary>
/// A small window that says the application is busy, shown from when it is made until it is
/// disposed, as in <c>using BusyInfo busy = new("Loading the catalog...", frame);</c>, around work
/// that keeps the application from handling events. It shows a busy cursor too. Wraps wxBusyInfo.
/// </summary>
/// <remarks>
/// The window is only drawn when it is made, and when <see cref="Update"/> changes its text, since
/// the application handles no events while it is busy. For work that takes long, prefer a
/// <see cref="ProgressDialog"/>, which can show how far it has got, or doing the work off the GUI
/// thread.
/// </remarks>
public sealed unsafe class BusyInfo : IDisposable {
	private WxkBusyInfo* _native;
	private readonly Window? _window;

	/// <summary>
	/// Shows the text, centered on the parent, or on the screen without one, with a title above it,
	/// an icon beside it, and colors of its own when they are given.
	/// </summary>
	/// <param name="text">What the application is doing.</param>
	/// <param name="parent">The window to center on, or null for the screen.</param>
	/// <param name="title">A title above the text, or empty for none.</param>
	/// <param name="icon">An icon beside the text, or null for none.</param>
	/// <param name="foregroundColor">The text's color, or null for the platform's.</param>
	/// <param name="backgroundColor">The window's color, or null for the platform's.</param>
	/// <param name="opacity">From 0, see-through, to 255, opaque, or null for opaque.</param>
	public BusyInfo(string text, Window? parent = null, string title = "", Icon? icon = null, Color? foregroundColor = null, Color? backgroundColor = null, byte? opacity = null) {
		ArgumentNullException.ThrowIfNull(text);
		ArgumentNullException.ThrowIfNull(title);
		Application.VerifyAccess();
		fixed (char* label = text)
		fixed (char* heading = title) {
			_native = WxKitNative.BusyInfoNewWithFlags(parent is null ? null : parent.Native, heading, NativeString.Length(title), label, NativeString.Length(text), icon is null ? null : icon.Native, Color.ToNative(foregroundColor), Color.ToNative(backgroundColor), opacity ?? -1);
		}
		if (_native is null) throw new InvalidOperationException("wxWidgets could not show the busy information.");
		_window = ObjectRegistry.Wrap<Window>(WxKitNative.BusyInfoGetNewWindow());
	}

	/// <summary>Changes the text, which is shown at once, unless the parent has been destroyed, and the window with it. Wraps UpdateLabel.</summary>
	public void Update(string text) {
		ArgumentNullException.ThrowIfNull(text);
		ObjectDisposedException.ThrowIf(_native is null, this);
		Application.VerifyAccess();
		if (_window is { IsDisposed: true }) return;
		fixed (char* label = text) WxKitNative.BusyInfoUpdateLabel(_native, label, NativeString.Length(text));
	}

	/// <summary>Hides the window, and the busy cursor.</summary>
	public void Dispose() {
		if (_native is null) return;
		Application.VerifyAccess();
		// wxBusyInfo's destructor uses its window, so once that is gone, its few bytes are left.
		if (_window is not { IsDisposed: true }) WxKitNative.BusyInfoDelete(_native);
		_native = null;
	}
}

/// <summary>
/// Shows how far work has got on the application's taskbar button on Windows, and its Dock icon on
/// macOS, from when it is made until it is disposed. Linux shows nothing, as
/// <see cref="IsAvailable"/> says. Wraps wxAppProgressIndicator.
/// </summary>
public sealed unsafe class AppProgressIndicator : IDisposable {
	private WxkAppProgressIndicator* _native;

	/// <summary>
	/// An indicator for the parent's taskbar button, or for every top-level window's without one,
	/// that goes from 0 to <paramref name="maxValue"/>. It shows nothing until <see cref="SetValue"/>
	/// or <see cref="Pulse"/>.
	/// </summary>
	public AppProgressIndicator(Window? parent = null, int maxValue = 100) {
		ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxValue);
		Application.VerifyAccess();
		_native = WxKitNative.AppProgressIndicatorNew(parent is null ? null : parent.Native, maxValue);
		if (_native is null) throw new InvalidOperationException("wxWidgets could not make the progress indicator.");
	}

	private WxkAppProgressIndicator* Native {
		get {
			ObjectDisposedException.ThrowIf(_native is null, this);
			Application.VerifyAccess();
			return _native;
		}
	}

	/// <summary>Whether the platform shows the progress, which Windows and macOS do and Linux doesn't.</summary>
	public bool IsAvailable => WxKitNative.AppProgressIndicatorIsAvailable(Native) != 0;

	/// <summary>Shows how far the work has got, from 0 to the maximum.</summary>
	public void SetValue(int value) {
		WxkAppProgressIndicator* native = Native;
		ArgumentOutOfRangeException.ThrowIfNegative(value);
		WxKitNative.AppProgressIndicatorSetValue(native, value);
	}

	/// <summary>Changes the maximum, the value that shows the work is done.</summary>
	public void SetRange(int maxValue) {
		WxkAppProgressIndicator* native = Native;
		ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxValue);
		WxKitNative.AppProgressIndicatorSetRange(native, maxValue);
	}

	/// <summary>Shows that the work goes on, without saying how far it has got, until <see cref="SetValue"/>.</summary>
	public void Pulse() => WxKitNative.AppProgressIndicatorPulse(Native);

	/// <summary>Takes the progress off the taskbar button.</summary>
	public void Dispose() {
		if (_native is null) return;
		Application.VerifyAccess();
		WxKitNative.AppProgressIndicatorDelete(_native);
		_native = null;
	}
}
