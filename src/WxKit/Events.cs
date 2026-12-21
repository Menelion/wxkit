using WxKit.Interop;

namespace WxKit;

/// <remarks>
/// An event only exists while its handlers run: after they return, every member throws
/// <see cref="ObjectDisposedException"/>, so copy out anything you need later, such as before an
/// <c>await</c>. A handler consumes its event unless it calls <see cref="Skip"/>, which lets
/// wxWidgets keep processing it, so a command event reaches the parent windows.
/// </remarks>
public unsafe partial class NativeEventArgs : EventArgs {
	private WxkEvent* _native;
	private readonly EvtHandler? _source;

	internal NativeEventArgs(WxkEvent* native) {
		_native = native;
		_source = ObjectRegistry.Find(WxKitNative.EventGetEventObject(native));
	}

	// The object the event is from, if WxKit wrapped it before the event, without wrapping one.
	internal EvtHandler? Source => _source;

	/// <summary>
	/// The object, usually a window, the event is from, or null when it is from none, or a handler
	/// has destroyed it. Wraps GetEventObject.
	/// </summary>
	public EvtHandler? EventObject {
		get {
			WxkEvent* native = Handle;
			if (_source is not null) return _source.IsDisposed ? null : _source;
			return ObjectRegistry.Wrap<EvtHandler>(WxKitNative.EventGetEventObject(native));
		}
	}

	private protected WxkEvent* Handle {
		get {
			Application.VerifyAccess();
			return _native is not null ? _native : throw new ObjectDisposedException(GetType().Name, "An event can only be used while its handlers run.");
		}
	}

	internal virtual void OnHandled() {
	}

	internal virtual void OnFinished() {
	}

	// wxWidgets would go on handling a skipped event in the destroyed object.
	internal void Invalidate(EvtHandler receiver) {
		if ((receiver.IsDisposed || _source is { IsDisposed: true }) && IsSkipped) Skip(false);
		_native = null;
	}
}

/// <remarks>
/// Paint on <see cref="DC"/>, which the event makes the first time a handler asks for it, and
/// disposes when the handlers return. A handler that leaves the painting to wxWidgets, such as
/// one on a control that draws itself, calls <see cref="NativeEventArgs.Skip"/> instead.
/// </remarks>
public unsafe partial class PaintEventArgs {
	private PaintDC? _dc;

	/// <summary>The DC to paint the window's client area on, which only lasts while the handlers run.</summary>
	public PaintDC DC {
		get {
			_ = Handle;
			return _dc ??= EventObject is Window window ? new PaintDC(WxKitNative.PaintDCNew((WxkWindow*)window.Native)) : throw new InvalidOperationException("The paint event is not a window's.");
		}
	}

	// Windows resends an unpainted paint event forever, so make a paint DC if the handler didn't.
	internal override void OnHandled() {
		if (_dc is null && !IsSkipped && EventObject is Window) _ = DC;
	}

	internal override void OnFinished() {
		_dc?.Dispose();
		_dc = null;
	}
}

/// <remarks>
/// Unlike other events, the window closes after the handlers return unless one of them sets
/// <see cref="Cancel"/>.
/// </remarks>
public unsafe partial class CloseEventArgs {
	/// <summary>Whether to keep the window open. Setting it to true throws when <see cref="CanCancel"/> is false.</summary>
	public bool Cancel {
		get => WxKitNative.CloseEventGetVeto(Handle) != 0;
		set {
			if (value && !CanCancel) throw new InvalidOperationException("This close cannot be canceled.");
			WxKitNative.CloseEventVeto(Handle, value ? (byte)1 : (byte)0);
		}
	}

	// wxWidgets only closes when the handler destroys or skips, so a close that isn't canceled closes, as .NET developers expect.
	internal override void OnHandled() {
		if (!Cancel) Skip();
	}
}

public unsafe partial class NotifyEventArgs {
	/// <summary>
	/// Whether to keep the change the event tells of from happening, for an event raised before
	/// one. It starts as true for the events that need a handler to agree, which are a tree's
	/// drags and a web view's downloads. Wraps Veto, Allow, and IsAllowed.
	/// </summary>
	public bool Cancel {
		get => WxKitNative.NotifyEventIsAllowed(Handle) == 0;
		set {
			if (value) WxKitNative.NotifyEventVeto(Handle);
			else WxKitNative.NotifyEventAllow(Handle);
		}
	}
}
