using WxKit.Interop;

namespace WxKit;

internal static unsafe class NativeWindowList {
	public static Window[] Take(WxkWindowList* list) {
		if (list is null) return [];
		try {
			Window[] windows = new Window[checked((int)WxKitNative.WindowListGetCount(list))];
			int count = 0;
			for (nuint index = 0; index < (nuint)windows.Length; index++) {
				if (ObjectRegistry.Wrap<Window>(WxKitNative.WindowListItem(list, index)) is Window window) windows[count++] = window;
			}
			if (count < windows.Length) Array.Resize(ref windows, count);
			return windows;
		} finally {
			WxKitNative.WindowListFree(list);
		}
	}
}
