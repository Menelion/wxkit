using System.Runtime.InteropServices;

namespace WxKit.Tests;

internal static partial class Cocoa {
	private const string ObjC = "/usr/lib/libobjc.A.dylib";

	public static bool HasApplicationMenuItem(string titleStart) => FindApplicationMenuItem(titleStart, out _, out _);

	// Chooses the item of the application menu, the first of the installed menu bar, whose title
	// starts with titleStart, as the user would. Returns false when there is none.
	public static bool ChooseApplicationMenuItem(string titleStart) {
		if (!FindApplicationMenuItem(titleStart, out nint menu, out long index)) return false;
		SendIndex(menu, Selector("performActionForItemAtIndex:"), index);
		return true;
	}

	private static bool FindApplicationMenuItem(string titleStart, out nint menu, out long index) {
		menu = 0;
		index = -1;
		nint application = Send(GetClass("NSApplication"), Selector("sharedApplication"));
		nint mainMenu = Send(application, Selector("mainMenu"));
		if (mainMenu == 0 || SendLong(mainMenu, Selector("numberOfItems")) == 0) return false;
		menu = Send(SendIndex(mainMenu, Selector("itemAtIndex:"), 0), Selector("submenu"));
		if (menu == 0) return false;
		long count = SendLong(menu, Selector("numberOfItems"));
		for (long at = 0; at < count; at++) {
			nint item = SendIndex(menu, Selector("itemAtIndex:"), at);
			string? title = Marshal.PtrToStringUTF8(Send(Send(item, Selector("title")), Selector("UTF8String")));
			if (title is null || !title.StartsWith(titleStart, StringComparison.Ordinal)) continue;
			index = at;
			return true;
		}
		return false;
	}

	[LibraryImport(ObjC, EntryPoint = "objc_getClass", StringMarshalling = StringMarshalling.Utf8)]
	private static partial nint GetClass(string name);

	[LibraryImport(ObjC, EntryPoint = "sel_registerName", StringMarshalling = StringMarshalling.Utf8)]
	private static partial nint Selector(string name);

	[LibraryImport(ObjC, EntryPoint = "objc_msgSend")]
	private static partial nint Send(nint receiver, nint selector);

	[LibraryImport(ObjC, EntryPoint = "objc_msgSend")]
	private static partial long SendLong(nint receiver, nint selector);

	[LibraryImport(ObjC, EntryPoint = "objc_msgSend")]
	private static partial nint SendIndex(nint receiver, nint selector, long index);
}
