using System.Runtime.InteropServices;

namespace WxKit.Tests;

// Calls GTK past wxWidgets, for tests of what wxWidgets didn't do itself.
internal static partial class Gtk {
	public static void SetClipboardText(string text) => SetText(GetDefault(GetDisplay()), text, -1);

	[LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_display_get_default")]
	private static partial nint GetDisplay();

	[LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_clipboard_get_default")]
	private static partial nint GetDefault(nint display);

	[LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_clipboard_set_text", StringMarshalling = StringMarshalling.Utf8)]
	private static partial void SetText(nint clipboard, string text, int length);
}
