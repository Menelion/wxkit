using System.Collections.Concurrent;
using WxKit.Interop;

namespace WxKit;

// wxWidgets objects and reference counts are only released on the GUI thread. One the garbage
// collector lets go of anywhere else, as a finalizer does, waits in a queue that one post drains,
// however much is in it, rather than costing a post each. Running from the event loop also keeps
// an object alive through any native call the GUI thread is in the middle of with it. Once the
// application has ended, wxWidgets is gone, and what waits goes with the process.
internal static unsafe class GuiThreadRelease {
	private static readonly ConcurrentQueue<(nint Native, bool IsModel)> Pending = new();
	private static readonly Action DrainPending = Drain;
	private static int _posted;

	internal static void Free(WxkObject* native) => Release((nint)native, isModel: false);

	internal static void DecRef(WxkDataViewModel* model) => Release((nint)model, isModel: true);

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

	// Clears the flag before draining, so what is queued from then on posts again or is drained here.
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
