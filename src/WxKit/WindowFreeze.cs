using WxKit.Interop;

namespace WxKit;

/// <summary>Keeps a window from being redrawn until it is disposed. <see cref="Window.Freeze"/> makes one.</summary>
public sealed unsafe class WindowFreeze : IDisposable {
	private Window? _window;

	internal WindowFreeze(Window window) {
		WxKitNative.WindowFreeze(window.Native);
		_window = window;
	}

	/// <summary>Lets the window be redrawn again, once every freeze of it is disposed. Wraps Thaw.</summary>
	public void Dispose() {
		if (_window is null) return;
		if (!_window.IsDisposed) WxKitNative.WindowThaw(_window.Native);
		_window = null;
	}
}
