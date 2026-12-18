using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using WxKit.Interop;

namespace WxKit;

/// <summary>
/// Anything that receives events: windows, menus, and timers. Wraps wxEvtHandler. Every member
/// must be used on the GUI thread, and throws <see cref="ObjectDisposedException"/> once wxWidgets
/// has destroyed the object, except <see cref="IsDisposed"/>.
/// </summary>
public abstract unsafe class EvtHandler {
	private WxkEvtHandler* _native;
	private Dictionary<(int Type, int Id, int LastId), EventSlot>? _slots;
	private CancellationTokenSource? _disposedSource;

	// Too late to catch a wrong thread here: constructors check before creating the native object.
	private protected EvtHandler(WxkEvtHandler* native) {
		Application.VerifyAccess();
		if (native is null) throw new InvalidOperationException($"wxWidgets could not create the {GetType().Name}.");
		_native = native;
		ObjectRegistry.Register(this, native);
		// Off Windows, screen readers need a control linked to the label before it.
		if (this is Control control and not StaticText && !OperatingSystem.IsWindows() && control.LabelBefore() is StaticText label) WxKitNative.WindowLinkLabel((WxkWindow*)native, label.Native);
		if (this is Window) WxKitNative.WindowNameIconButtons((WxkWindow*)native);
		if (this is ProgressDialog) WxKitNative.ProgressDialogWatchParent((WxkWindow*)native);
	}

	/// <summary>Whether wxWidgets has destroyed the object, after which nothing else on it can be used.</summary>
	public bool IsDisposed => _native is null;

	/// <summary>
	/// Raised once, as wxWidgets destroys the object: a window when it or its parent is destroyed,
	/// as a frame is when it closes, and a menu with its menu bar, or when it is disposed.
	/// <see cref="IsDisposed"/> is true by then, so the object can't be used any more.
	/// </summary>
	/// <remarks>
	/// A handler is for letting go of what the application kept for the object, such as a
	/// subscription to an event elsewhere, or a file it had open. It runs while wxWidgets is still
	/// destroying the windows around it, children before their parent, so it shouldn't use other
	/// windows. Top-level windows still open when the application ends are destroyed as it ends,
	/// and raise it then. Other objects wxWidgets never destroyed, such as a menu on no menu bar,
	/// don't raise it. To undo something on a window's native window, which is gone by then, use
	/// <see cref="Window.Destroying"/>.
	/// </remarks>
	public event EventHandler? Disposed;

	/// <summary>
	/// A token that is canceled as wxWidgets destroys the object, just before
	/// <see cref="Disposed"/> is raised, or that is canceled already if it has. Give it to the work
	/// an event handler awaits, so that the work stops when its window goes away, rather than
	/// finishing and then using the window. An <see cref="OperationCanceledException"/> for this
	/// token that gets back to the event loop, such as from an <c>async</c> event handler, is not
	/// reported to <see cref="Application.UnhandledException"/>: the work was only for the object.
	/// </summary>
	/// <example>
	/// <code>
	/// button.Click += async (_, _) => {
	/// 	string text = await http.GetStringAsync(address, frame.DisposedToken);
	/// 	status.Label = text;
	/// };
	/// </code>
	/// </example>
	public CancellationToken DisposedToken {
		get {
			Application.VerifyAccess();
			if (_native is null) return QuietCancellation.Canceled;
			_disposedSource ??= new CancellationTokenSource();
			return _disposedSource.Token;
		}
	}

	internal WxkEvtHandler* NativeHandler => Handle;

	private protected WxkEvtHandler* Handle {
		get {
			Application.VerifyAccess();
			return _native is not null ? _native : throw new ObjectDisposedException(GetType().Name, $"wxWidgets has destroyed this {GetType().Name}.");
		}
	}

	/// <summary>Calls <paramref name="handler"/> for every event of <paramref name="type"/> this object receives.</summary>
	public void Bind<TEventArgs>(EventType<TEventArgs> type, EventHandler<TEventArgs> handler) where TEventArgs : NativeEventArgs => Bind(type, StandardId.Any, StandardId.Any, handler);

	/// <summary>Calls <paramref name="handler"/> for events of <paramref name="type"/> from the window or menu item with <paramref name="id"/>.</summary>
	public void Bind<TEventArgs>(EventType<TEventArgs> type, int id, EventHandler<TEventArgs> handler) where TEventArgs : NativeEventArgs => Bind(type, id, id, handler);

	/// <summary>Calls <paramref name="handler"/> for events of <paramref name="type"/> from ids <paramref name="id"/> to <paramref name="lastId"/>, inclusive.</summary>
	public void Bind<TEventArgs>(EventType<TEventArgs> type, int id, int lastId, EventHandler<TEventArgs> handler) where TEventArgs : NativeEventArgs {
		ArgumentNullException.ThrowIfNull(type);
		ArgumentNullException.ThrowIfNull(handler);
		AddHandler(type, id, lastId, handler, this);
	}

	/// <summary>Stops calling <paramref name="handler"/> for events of <paramref name="type"/>, as <see cref="Bind{TEventArgs}(EventType{TEventArgs}, EventHandler{TEventArgs})"/> began to.</summary>
	public void Unbind<TEventArgs>(EventType<TEventArgs> type, EventHandler<TEventArgs> handler) where TEventArgs : NativeEventArgs => Unbind(type, StandardId.Any, StandardId.Any, handler);

	/// <summary>Stops calling <paramref name="handler"/> for events of <paramref name="type"/> from <paramref name="id"/>, as <see cref="Bind{TEventArgs}(EventType{TEventArgs}, int, EventHandler{TEventArgs})"/> began to.</summary>
	public void Unbind<TEventArgs>(EventType<TEventArgs> type, int id, EventHandler<TEventArgs> handler) where TEventArgs : NativeEventArgs => Unbind(type, id, id, handler);

	/// <summary>Stops calling <paramref name="handler"/> for events of <paramref name="type"/> from ids <paramref name="id"/> to <paramref name="lastId"/>, as <see cref="Bind{TEventArgs}(EventType{TEventArgs}, int, int, EventHandler{TEventArgs})"/> began to.</summary>
	public void Unbind<TEventArgs>(EventType<TEventArgs> type, int id, int lastId, EventHandler<TEventArgs> handler) where TEventArgs : NativeEventArgs {
		ArgumentNullException.ThrowIfNull(type);
		RemoveHandler(type, id, lastId, handler);
	}

	private List<object>? _keptAlive;

	internal void KeepAlive(object value) => (_keptAlive ??= []).Add(value);

	// wxWidgets never unbinds the functor: with no handlers it skips the event, and it goes with this object.
	internal void AddHandler<TEventArgs>(EventType<TEventArgs> type, int id, int lastId, EventHandler<TEventArgs>? handler, object sender) where TEventArgs : NativeEventArgs {
		if (handler is null) return;
		WxkEvtHandler* native = Handle;
		(int, int, int) key = (type.Value, id, lastId);
		_slots ??= [];
		if (!_slots.TryGetValue(key, out EventSlot? slot)) {
			slot = new EventSlot<TEventArgs>(type, this);
			GCHandle handle = GCHandle.Alloc(slot);
			if (WxKitNative.EvtHandlerBind(native, key.Item1, id, lastId, &Dispatch, (void*)GCHandle.ToIntPtr(handle), &Release) == 0) {
				handle.Free();
				throw new InvalidOperationException("wxWidgets could not bind the event.");
			}
			_slots.Add(key, slot);
		}
		((EventSlot<TEventArgs>)slot).Add(sender, handler);
	}

	internal void RemoveHandler<TEventArgs>(EventType<TEventArgs> type, int id, int lastId, EventHandler<TEventArgs>? handler, object? sender = null) where TEventArgs : NativeEventArgs {
		if (handler is null || _native is null) return;
		Application.VerifyAccess();
		if (_slots is not null && _slots.TryGetValue((type.Value, id, lastId), out EventSlot? slot)) ((EventSlot<TEventArgs>)slot).Remove(sender ?? this, handler);
	}

	// For an object whose handlers are bound here, such as a menu item, once it is gone.
	internal void RemoveHandlersFrom(object sender) {
		if (_slots is null) return;
		foreach (EventSlot slot in _slots.Values) slot.RemoveAll(sender);
	}

	internal void OnNativeDestroyed(bool raise = true) {
		_native = null;
		_slots = null;
		OnDestroyed();
		CancellationTokenSource? disposedSource = _disposedSource;
		_disposedSource = null;
		EventHandler? disposed = Disposed;
		Disposed = null;
		if (!raise) return;
		if (disposedSource is not null) QuietCancellation.Cancel(disposedSource);
		disposed?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>Runs once wxWidgets has destroyed the object, so derived classes can mark what it owned as gone too.</summary>
	private protected virtual void OnDestroyed() {
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	private static void Dispatch(void* userdata, WxkEvent* native) {
		EventSlot slot = (EventSlot)GCHandle.FromIntPtr((nint)userdata).Target!;
		try {
			slot.Dispatch(native);
		} catch (Exception error) {
			Application.ReportException(error);
		}
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	private static void Release(void* userdata) => GCHandle.FromIntPtr((nint)userdata).Free();

	private abstract class EventSlot {
		public abstract void Dispatch(WxkEvent* native);

		public abstract void RemoveAll(object sender);
	}

	private sealed class EventSlot<TEventArgs>(EventType<TEventArgs> type, EvtHandler receiver) : EventSlot where TEventArgs : NativeEventArgs {
		private (object Sender, EventHandler<TEventArgs> Handler)[] _handlers = [];

		public void Add(object sender, EventHandler<TEventArgs> handler) => _handlers = [.. _handlers, (sender, handler)];

		public void Remove(object sender, EventHandler<TEventArgs> handler) {
			for (int index = _handlers.Length - 1; index >= 0; index--) {
				if (_handlers[index].Sender != sender || !_handlers[index].Handler.Equals(handler)) continue;
				_handlers = [.. _handlers.AsSpan(0, index), .. _handlers.AsSpan(index + 1)];
				return;
			}
		}

		public override void RemoveAll(object sender) => _handlers = Array.FindAll(_handlers, entry => entry.Sender != sender);

		public override void Dispatch(WxkEvent* native) {
			(object Sender, EventHandler<TEventArgs> Handler)[] handlers = _handlers;
			if (handlers.Length == 0) {
				WxKitNative.EventSkip(native, 1);
				return;
			}
			TEventArgs e = type.Create(native);
			try {
				foreach ((object sender, EventHandler<TEventArgs> handler) in handlers) handler(sender, e);
				e.OnHandled();
			} finally {
				e.OnFinished();
				e.Invalidate(receiver);
			}
		}
	}
}
