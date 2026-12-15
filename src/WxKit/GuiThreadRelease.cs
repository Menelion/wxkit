using System.Collections.Concurrent;
using WxKit.Interop;

namespace WxKit;

// wxWidgets objects and reference counts must be released on the GUI thread.
internal static unsafe class GuiThreadRelease {
	private static readonly ConcurrentQueue<(nint Native, bool IsModel)> Pending = new();
	private static readonly Action DrainPending = Drain;
	private static int _posted;

	internal static void Free(WxkObject* native) => Release((nint)native, isModel: false);

	internal static void DecRef(WxkDataViewModel* model) => Release((nint)model, isModel: true);

	internal static void Reset() {
		Pending.Clear();
		Volatile.Write(ref _posted, 0);
	}

	private static void Release(nint native, bool isModel) {
		if (Application.IsGuiThread) {
			Run(native, isModel);
			return;
		}
		Pending.Enqueue((native, isModel));
		if (Interlocked.Exchange(ref _posted, 1) == 0 && !Application.TryPost(DrainPending)) {
			Pending.Clear();
			Volatile.Write(ref _posted, 0);
		}
	}

	// Cleared before draining, so anything queued later posts again or is drained here.
	private static void Drain() {
		Volatile.Write(ref _posted, 0);
		while (Pending.TryDequeue(out (nint Native, bool IsModel) item)) Run(item.Native, item.IsModel);
	}

	private static void Run(nint native, bool isModel) {
		if (isModel) {
			WxKitNative.DataViewModelDecRef((WxkDataViewModel*)native);
		} else {
			WxKitNative.ObjectFree((WxkObject*)native);
		}
	}
}
