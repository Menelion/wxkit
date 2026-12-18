using System.Runtime.InteropServices;

namespace WxKit.Tests;

internal static unsafe partial class Cocoa {
	private const string ObjC = "/usr/lib/libobjc.A.dylib";

	public static bool HasApplicationMenuItem(string titleStart) => FindApplicationMenuItem(titleStart, out _, out _);

	// The item titles of the installed menu bar's menu with this title, or null when it has none.
	public static List<string>? MenuItemTitles(string menuTitle) {
		nint application = Send(GetClass("NSApplication"), Selector("sharedApplication"));
		nint mainMenu = Send(application, Selector("mainMenu"));
		if (mainMenu == 0) return null;
		long count = SendLong(mainMenu, Selector("numberOfItems"));
		for (long at = 0; at < count; at++) {
			nint top = SendIndex(mainMenu, Selector("itemAtIndex:"), at);
			nint menu = Send(top, Selector("submenu"));
			if (menu == 0 || TitleOf(top) != menuTitle) continue;
			long items = SendLong(menu, Selector("numberOfItems"));
			List<string> titles = [];
			for (long index = 0; index < items; index++) titles.Add(TitleOf(SendIndex(menu, Selector("itemAtIndex:"), index)) ?? "");
			return titles;
		}
		return null;
	}

	private static string? TitleOf(nint item) => Marshal.PtrToStringUTF8(Send(Send(item, Selector("title")), Selector("UTF8String")));

	// Chooses the item of the application menu, the first of the installed menu bar, whose title
	// starts with titleStart, as the user would. Returns false when there is none.
	public static bool ChooseApplicationMenuItem(string titleStart) {
		if (!FindApplicationMenuItem(titleStart, out nint menu, out long index)) return false;
		SendIndex(menu, Selector("performActionForItemAtIndex:"), index);
		return true;
	}

	// Asks a text field for the completions of its text, as its field editor does when the user
	// presses Escape, and returns them.
	public static List<string> CompletionsOf(nint field) {
		nint text = Send(field, Selector("stringValue"));
		nint editor = Send(Send(GetClass("NSTextView"), Selector("alloc")), Selector("init"));
		try {
			SendObject(editor, Selector("setString:"), text);
			long length = SendLong(text, Selector("length"));
			long selected = -1;
			nint matches = SendCompletions(field, Selector("control:textView:completions:forPartialWordRange:indexOfSelectedItem:"), field, editor, 0, new Range(0, length), &selected);
			List<string> found = [];
			long count = SendLong(matches, Selector("count"));
			for (long at = 0; at < count; at++) found.Add(Marshal.PtrToStringUTF8(Send(SendIndex(matches, Selector("objectAtIndex:"), at), Selector("UTF8String"))) ?? "");
			return found;
		} finally {
			Send(editor, Selector("release"));
		}
	}

	// The text VoiceOver reads for a cell of a data view's outline view, which is its value's description.
	public static string? CellDescriptionOf(nint scrollView, long column, long row) {
		nint outline = Send(scrollView, Selector("documentView"));
		nint cell = SendColumnRow(outline, Selector("preparedCellAtColumn:row:"), column, row);
		nint description = Send(Send(cell, Selector("objectValue")), Selector("description"));
		return Marshal.PtrToStringUTF8(Send(description, Selector("UTF8String")));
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
	private static partial nint SendColumnRow(nint receiver, nint selector, long column, long row);

	[LibraryImport(ObjC, EntryPoint = "objc_msgSend")]
	private static partial nint SendObject(nint receiver, nint selector, nint argument);

	[LibraryImport(ObjC, EntryPoint = "objc_msgSend")]
	private static unsafe partial nint SendCompletions(nint receiver, nint selector, nint control, nint textView, nint words, Range range, long* index);

	private readonly record struct Range(long Location, long Length);

	[LibraryImport(ObjC, EntryPoint = "objc_msgSend")]
	private static partial nint SendIndex(nint receiver, nint selector, long index);
}
