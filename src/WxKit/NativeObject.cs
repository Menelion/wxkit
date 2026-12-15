using System.Runtime.InteropServices;
using WxKit.Interop;

namespace WxKit;

/// <summary>
/// A wxWidgets object WxKit owns, rather than a window wxWidgets owns: a value such as a font, a
/// bitmap, or an image, which shares its data by reference counting, or a drawing context. Dispose
/// it when you are done with it, which a drawing context needs promptly, or let the garbage
/// collector free it, which happens on the GUI thread.
/// </summary>
public abstract unsafe class NativeObject : IDisposable {
	private readonly ValueHandle _handle;

	private protected NativeObject(WxkObject* native) : this(native, owns: true) {
	}

	private protected NativeObject(WxkObject* native, bool owns) {
		if (native is null) throw new InvalidOperationException($"wxWidgets could not create the {GetType().Name}.");
		_handle = new ValueHandle(native) { Owns = owns };
	}

	/// <summary>Whether the object has been disposed, after which nothing else on it can be used.</summary>
	public bool IsDisposed => _handle.IsClosed;

	internal WxkObject* Native {
		get {
			Application.VerifyAccess();
			return !_handle.IsClosed ? (WxkObject*)_handle.DangerousGetHandle() : throw new ObjectDisposedException(GetType().Name);
		}
	}

	/// <summary>Releases the native object, or this object's reference to it, at once rather than when the object is collected.</summary>
	public void Dispose() {
		_handle.Dispose();
		GC.SuppressFinalize(this);
	}

	internal void Disown() => _handle.Owns = false;

	internal void Invalidate() => _handle.SetHandleAsInvalid();

	// wxWidgets reference counts aren't thread safe, so references are released on the GUI thread.
	private sealed class ValueHandle : SafeHandle {
		public ValueHandle(WxkObject* native) : base(0, ownsHandle: true) => SetHandle((nint)native);

		public bool Owns { get; set; } = true;

		public override bool IsInvalid => handle == 0;

		protected override bool ReleaseHandle() {
			if (Owns) GuiThreadRelease.Free((WxkObject*)handle);
			return true;
		}
	}
}
