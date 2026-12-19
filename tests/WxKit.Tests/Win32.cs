using System.Runtime.InteropServices;

namespace WxKit.Tests;

internal static partial class Win32 {
	private const uint WmCommand = 0x0111;

	public static void CloseMenu() => _ = EndMenu();

	[LibraryImport("user32.dll", EntryPoint = "EndMenu")]
	private static partial int EndMenu();

	// BM_CLICK needs the active window, so this sends the BN_CLICKED a click makes instead.
	public static void Click(Button button) => SendMessage(button.Parent!.NativeHandle, WmCommand, button.Id & 0xFFFF, button.NativeHandle);

	// WM_SYSCOMMAND
	public static void ChooseSystemMenuItem(TopLevelWindow window, MenuItem item) => SendMessage(window.NativeHandle, 0x0112, item.Id & 0xFFFF, 0);

	public static void ChooseMenuItem(TopLevelWindow window, MenuItem item) => SendMessage(window.NativeHandle, WmCommand, item.Id & 0xFFFF, 0);

	// GWLP_HINSTANCE
	public static nint ModuleOf(Window window) => GetWindowLongPtr(window.NativeHandle, -6);

	public static bool IsWindow(nint window) => IsWindowNative(window) != 0;

	[LibraryImport("user32.dll", EntryPoint = "IsWindow")]
	private static partial int IsWindowNative(nint window);

	public static nint ExecutableModule => GetModuleHandle(null);

	// WM_KEYDOWN, whose key code for a letter is its upper case.
	public static void PressKey(Window window, char key) => SendMessage(window.NativeHandle, 0x0100, key, 0);

	// WM_KEYDOWN through the message queue, where wxWidgets gives a frame's accelerators a key before its window.
	public static void PostKeyDown(Window window, int virtualKey) {
		if (PostMessage(window.NativeHandle, 0x0100, virtualKey, 1) == 0) throw new InvalidOperationException("PostMessage failed.");
	}

	// WM_CHAR, as a typed character reaches the control.
	public static void TypeCharacter(Window window, char character) => SendMessage(window.NativeHandle, 0x0102, character, 1);

	// WM_HOTKEY, with the modifiers below the virtual key.
	public static void PressHotKey(Window window, int id, uint modifiers, int virtualKey) => SendMessage(window.NativeHandle, 0x0312, id, (nint)(((uint)virtualKey << 16) | modifiers));

	// WM_VSCROLL
	public static void UseScrollBar(Window window, ScrollRequest request, int thumb = 0) => SendMessage(window.NativeHandle, 0x0115, (thumb << 16) | (int)request, 0);

	public enum ScrollRequest { LineDown = 1, PageDown = 3, ThumbPosition = 4, ThumbTrack = 5, Top = 6, Bottom = 7 }

	// EM_GETFIRSTVISIBLELINE
	public static int FirstVisibleLine(TextCtrl text) => (int)SendMessage(text.NativeHandle, 0x00CE, 0, 0);

	// EM_LINESCROLL
	public static void ScrollLinesOf(TextCtrl text, int lines) => SendMessage(text.NativeHandle, 0x00B6, 0, lines);

	// EM_GETLINECOUNT, which has RichEdit lay out every line.
	public static void LayOutLines(TextCtrl text) => SendMessage(text.NativeHandle, 0x00BA, 0, 0);

	// EM_GETSCROLLPOS, in pixels from the top left of the text.
	public static Point ScrollPositionOf(TextCtrl text) {
		NativePoint point = default;
		SendMessage(text.NativeHandle, 0x04DD, 0, ref point);
		return new Point(point.X, point.Y);
	}

	// EM_SETSCROLLPOS, which RichEdit takes to the pixel, part way into a line too.
	public static void ScrollTo(TextCtrl text, Point position) {
		NativePoint point = new(position.X, position.Y);
		SendMessage(text.NativeHandle, 0x04DE, 0, ref point);
	}

	// EM_SETSEL, which puts the caret at end, before start when end is less.
	public static void Select(TextCtrl text, int start, int end) => SendMessage(text.NativeHandle, 0x00B1, start, end);

	public static void SelectIn(nint edit, int start, int end) => SendMessage(edit, 0x00B1, start, end);

	public static nint EditOf(ComboBox combo) => FindWindowEx(combo.NativeHandle, 0, "Edit", null);

	// LB_GETCARETINDEX
	public static int CaretIndexOf(ListBox list) => (int)SendMessage(list.NativeHandle, 0x019F, 0, 0);

	// LB_SETCARETINDEX
	public static void SetCaretIndexOf(ListBox list, int index) => SendMessage(list.NativeHandle, 0x019E, index, 0);

	// TTM_GETDELAYTIME of each of this thread's tooltip controls: TTDT_INITIAL, TTDT_AUTOPOP, and TTDT_RESHOW.
	public static IEnumerable<(int Delay, int Duration, int Reshow)> ToolTipDelays() {
		uint thread = GetCurrentThreadId();
		for (nint window = FindWindowEx(0, 0, "tooltips_class32", null); window != 0; window = FindWindowEx(0, window, "tooltips_class32", null)) {
			if (GetWindowThreadProcessId(window, out _) == thread) yield return ((int)SendMessage(window, 0x0415, 3, 0), (int)SendMessage(window, 0x0415, 2, 0), (int)SendMessage(window, 0x0415, 1, 0));
		}
	}

	[LibraryImport("kernel32.dll", EntryPoint = "GetCurrentThreadId")]
	private static partial uint GetCurrentThreadId();

	[LibraryImport("user32.dll", EntryPoint = "GetWindowThreadProcessId")]
	private static partial uint GetWindowThreadProcessId(nint window, out uint process);

	[LibraryImport("user32.dll", EntryPoint = "FindWindowExW", StringMarshalling = StringMarshalling.Utf16)]
	private static partial nint FindWindowEx(nint parent, nint after, string? className, string? windowName);

	public static Point CaretPosition => GetCaretPos(out NativePoint point) != 0 ? new Point(point.X, point.Y) : new Point(-1, -1);

	[StructLayout(LayoutKind.Sequential)]
	private record struct NativePoint(int X, int Y);

	[LibraryImport("user32.dll", EntryPoint = "GetCaretPos")]
	private static partial int GetCaretPos(out NativePoint point);

	// WM_MOUSEWHEEL, -WHEEL_DELTA at the window's middle.
	public static void TurnWheelDown(Window window) {
		Size size = window.ClientSize;
		Point point = window.ClientToScreen(new Point(size.Width / 2, size.Height / 2));
		SendMessage(window.NativeHandle, 0x020A, unchecked((nint)(uint)(-120 << 16)), (point.Y << 16) | (point.X & 0xFFFF));
	}

	// WM_KEYDOWN and WM_KEYUP for VK_NEXT.
	public static void PressPageDown(Window window) {
		SendMessage(window.NativeHandle, 0x0100, 0x22, 0);
		SendMessage(window.NativeHandle, 0x0101, 0x22, unchecked((nint)0xC0000001));
	}

	public static bool HasAudioOutput => WaveOutGetNumDevs() > 0;

	// WM_POWERBROADCAST, with PBT_APMSUSPEND and PBT_APMRESUMESUSPEND.
	public static void Suspend(Window window) => SendMessage(window.NativeHandle, 0x0218, 4, 0);

	public static void Resume(Window window) => SendMessage(window.NativeHandle, 0x0218, 7, 0);

	// WM_QUERYENDSESSION, to this window alone, with ENDSESSION_LOGOFF when signing out. Returns whether it may end.
	public static bool QueryEndSession(Window window, bool loggingOff) => SendMessage(window.NativeHandle, 0x0011, 0, loggingOff ? unchecked((nint)0x80000000u) : 0) != 0;

	// WM_ENDSESSION, to this window alone, saying whether the session ends.
	public static void EndSession(Window window, bool ending, bool loggingOff) => SendMessage(window.NativeHandle, 0x0016, ending ? 1 : 0, loggingOff ? unchecked((nint)0x80000000u) : 0);

	// WM_DISPLAYCHANGE, with the bits per pixel, and the width below the height.
	public static void ChangeDisplay(Window window, int width, int height) => SendMessage(window.NativeHandle, 0x007E, 32, (nint)(((uint)height << 16) | (uint)width));

	// WM_SETTINGCHANGE with 0x2029, which wxWidgets reads as a cursor size change and Windows doesn't name.
	public static void ChangeCursorSize(Window window) => SendMessage(window.NativeHandle, 0x001A, 0x2029, 0);

	// WM_SIZING, with WMSZ_BOTTOMRIGHT.
	public static NativeRect Resize(Window window, NativeRect bounds) {
		SendMessage(window.NativeHandle, 0x0214, 8, ref bounds);
		return bounds;
	}

	// RECT, whose right and bottom are exclusive.
	[StructLayout(LayoutKind.Sequential)]
	public record struct NativeRect(int Left, int Top, int Right, int Bottom);

	[LibraryImport("user32.dll", EntryPoint = "SendMessageW")]
	private static partial nint SendMessage(nint window, uint message, nint wParam, nint lParam);

	[LibraryImport("user32.dll", EntryPoint = "PostMessageW")]
	private static partial int PostMessage(nint window, uint message, nint wParam, nint lParam);

	[LibraryImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
	private static partial nint GetWindowLongPtr(nint window, int index);

	[LibraryImport("kernel32.dll", EntryPoint = "GetModuleHandleW", StringMarshalling = StringMarshalling.Utf16)]
	private static partial nint GetModuleHandle(string? name);

	// As 0x00BBGGRR.
	public static uint PixelOf(nint dc, int x, int y) => GetPixel(dc, x, y);

	public static void SetPixelOf(nint dc, int x, int y, uint color) => SetPixel(dc, x, y, color);

	[LibraryImport("gdi32.dll", EntryPoint = "GetPixel")]
	private static partial uint GetPixel(nint dc, int x, int y);

	[LibraryImport("gdi32.dll", EntryPoint = "SetPixel")]
	private static partial uint SetPixel(nint dc, int x, int y, uint color);

	public static Size BitmapSizeOf(nint bitmap) {
		NativeBitmap value = default;
		return GetObject(bitmap, Marshal.SizeOf<NativeBitmap>(), ref value) != 0 ? new Size(value.Width, value.Height) : default;
	}

	// DI_NORMAL
	public static bool DrawIconOn(nint dc, int x, int y, nint icon) => DrawIconEx(dc, x, y, icon, 0, 0, 0, 0, 3) != 0;

	[StructLayout(LayoutKind.Sequential)]
	private record struct NativeBitmap(int Type, int Width, int Height, int WidthBytes, ushort Planes, ushort BitsPixel, nint Bits);

	[LibraryImport("gdi32.dll", EntryPoint = "GetObjectW")]
	private static partial int GetObject(nint handle, int size, ref NativeBitmap value);

	[LibraryImport("user32.dll", EntryPoint = "DrawIconEx")]
	private static partial int DrawIconEx(nint dc, int x, int y, nint icon, int width, int height, uint step, nint brush, uint flags);

	[LibraryImport("winmm.dll", EntryPoint = "waveOutGetNumDevs")]
	private static partial uint WaveOutGetNumDevs();

	[LibraryImport("user32.dll", EntryPoint = "SendMessageW")]
	private static partial nint SendMessage(nint window, uint message, nint wParam, ref NativeRect lParam);

	[LibraryImport("user32.dll", EntryPoint = "SendMessageW")]
	private static partial nint SendMessage(nint window, uint message, nint wParam, ref NativePoint lParam);

	// The drag loop is modal and needs the mouse, so this calls the IDropTarget OLE keeps in an undocumented window property.
	public static unsafe int DropClipboardOn(TextCtrl text) {
		nint target = GetProp(text.NativeHandle, "OleDropTargetInterface");
		if (target == 0) throw new InvalidOperationException("The control has no OLE drop target.");
		Marshal.ThrowExceptionForHR(OleGetClipboard(out nint data));
		try {
			// IDropTarget's methods after IUnknown's three: DragEnter, DragOver, DragLeave, Drop.
			void** methods = *(void***)target;
			var dragEnter = (delegate* unmanaged[Stdcall]<nint, nint, uint, long, uint*, int>)methods[3];
			var dragLeave = (delegate* unmanaged[Stdcall]<nint, int>)methods[5];
			var drop = (delegate* unmanaged[Stdcall]<nint, nint, uint, long, uint*, int>)methods[6];
			Point at = text.ClientToScreen(new Point(5, 5));
			long point = ((long)at.Y << 32) | (uint)at.X;
			// MK_LBUTTON, DROPEFFECT_COPY
			uint effect = 1;
			Marshal.ThrowExceptionForHR(dragEnter(target, data, 1, point, &effect));
			if (effect == 0) {
				Marshal.ThrowExceptionForHR(dragLeave(target));
				return 0;
			}
			effect = 1;
			Marshal.ThrowExceptionForHR(drop(target, data, 1, point, &effect));
			return (int)effect;
		} finally {
			Marshal.Release(data);
		}
	}

	public static bool ClipboardIsFree => GetOpenClipboardWindow() == 0;

	[LibraryImport("user32.dll", EntryPoint = "GetOpenClipboardWindow")]
	private static partial nint GetOpenClipboardWindow();

	[LibraryImport("user32.dll", EntryPoint = "GetPropW", StringMarshalling = StringMarshalling.Utf16)]
	private static partial nint GetProp(nint window, string name);

	[LibraryImport("ole32.dll", EntryPoint = "OleGetClipboard")]
	private static partial int OleGetClipboard(out nint data);
}
