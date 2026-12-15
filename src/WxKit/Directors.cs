using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using WxKit.Interop;

namespace WxKit;

internal interface IDirected {
	void OnNativeFreed();
}

internal static unsafe class Directors {
	private static bool _installed;

	internal static void Install() {
		if (_installed) return;
		_installed = true;
		WxKitNative.DirectorsSetOnFree(&OnFree);
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	private static void OnFree(void* userdata) {
		GCHandle handle = GCHandle.FromIntPtr((nint)userdata);
		try {
			(handle.Target as IDirected)?.OnNativeFreed();
		} catch (Exception error) {
			Application.ReportException(error);
		} finally {
			handle.Free();
		}
	}
}

// Until the constructor runs, and after wxWidgets deletes the object, callbacks find no target and call wxWidgets' member.
internal sealed unsafe class DirectorTarget : IDirected {
	private GCHandle _handle;

	public object? Object { get; set; }

	public void* Userdata {
		get {
			if (!_handle.IsAllocated) _handle = GCHandle.Alloc(this);
			return (void*)GCHandle.ToIntPtr(_handle);
		}
	}

	// A director that couldn't be made never calls onFree, so the handle is freed here.
	public T* Created<T>(T* native) where T : unmanaged {
		if (native is null && _handle.IsAllocated) _handle.Free();
		return native;
	}

	public void OnNativeFreed() => Object = null;

	public static T? Find<T>(void* userdata) where T : class => userdata is not null && GCHandle.FromIntPtr((nint)userdata).Target is DirectorTarget { Object: T found } ? found : null;
}
