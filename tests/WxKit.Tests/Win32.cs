using System.Runtime.InteropServices;

namespace WxKit.Tests;

// Sends windows the messages Windows sends when the user uses a control, so tests can click a
// button or choose a menu item. SendMessage runs the handling before it returns, events included.
internal static partial class Win32 {
	private const uint WmCommand = 0x0111;

	// BM_CLICK only works on a button in the active window, so this sends the BN_CLICKED
	// notification a click makes the button send its parent, which works whether or not it is shown.
	public static void Click(Button button) => SendMessage(button.Parent!.NativeHandle, WmCommand, button.Id & 0xFFFF, button.NativeHandle);

	public static void ChooseMenuItem(Frame frame, MenuItem item) => SendMessage(frame.NativeHandle, WmCommand, item.Id & 0xFFFF, 0);

	// WM_SYSCOMMAND, which choosing an item of a window's system menu sends it.
	public static void ChooseSystemMenuItem(TopLevelWindow window, MenuItem item) => SendMessage(window.NativeHandle, 0x0112, item.Id & 0xFFFF, 0);

	// The module a window belongs to, its GWLP_HINSTANCE, whose name screen readers know the application by.
	public static nint ModuleOf(Window window) => GetWindowLongPtr(window.NativeHandle, -6);

	public static nint ExecutableModule => GetModuleHandle(null);

	// WM_KEYDOWN, with the virtual key code, which for letters is the upper-case letter.
	public static void PressKey(Window window, char key) => SendMessage(window.NativeHandle, 0x0100, key, 0);

	// WM_HOTKEY, which Windows sends the window that registered a hot key when it's pressed, with
	// the hot key's id, and its modifiers, as MOD_ALT, MOD_CONTROL, and MOD_SHIFT, below its virtual key code.
	public static void PressHotKey(Window window, int id, uint modifiers, int virtualKey) => SendMessage(window.NativeHandle, 0x0312, id, (nint)(((uint)virtualKey << 16) | modifiers));

	// WM_VSCROLL, which a window's vertical scroll bar sends it as the user uses it, with what the
	// user did, such as SB_LINEDOWN for a click on its down arrow, and for the thumb, where it is.
	public static void UseScrollBar(Window window, ScrollRequest request, int thumb = 0) => SendMessage(window.NativeHandle, 0x0115, (thumb << 16) | (int)request, 0);

	// What a scroll bar asks for: SB_LINEDOWN, SB_PAGEDOWN, SB_THUMBPOSITION, SB_THUMBTRACK, SB_TOP, and SB_BOTTOM.
	public enum ScrollRequest { LineDown = 1, PageDown = 3, ThumbPosition = 4, ThumbTrack = 5, Top = 6, Bottom = 7 }

	// EM_GETFIRSTVISIBLELINE: the line at the top of a multi-line text control's view.
	public static int FirstVisibleLine(TextCtrl text) => (int)SendMessage(text.NativeHandle, 0x00CE, 0, 0);

	// EM_LINESCROLL, which scrolls a multi-line text control by lines, as the control scrolls itself.
	public static void ScrollLinesOf(TextCtrl text, int lines) => SendMessage(text.NativeHandle, 0x00B6, 0, lines);

	// WM_MOUSEWHEEL, which Windows sends the focused window as the wheel turns, here a notch down
	// with the pointer over the window's middle: the distance, -WHEEL_DELTA, is in wParam's high
	// word, and the pointer's position on the screen in lParam.
	public static void TurnWheelDown(Window window) {
		Size size = window.ClientSize;
		Point point = window.ClientToScreen(new Point(size.Width / 2, size.Height / 2));
		SendMessage(window.NativeHandle, 0x020A, unchecked((nint)(uint)(-120 << 16)), (point.Y << 16) | (point.X & 0xFFFF));
	}

	// WM_KEYDOWN and WM_KEYUP for VK_NEXT, the Page Down key.
	public static void PressPageDown(Window window) {
		SendMessage(window.NativeHandle, 0x0100, 0x22, 0);
		SendMessage(window.NativeHandle, 0x0101, 0x22, unchecked((nint)0xC0000001));
	}

	// Whether Windows has a device to play sounds on, which a machine without speakers or a sound
	// card, such as a CI runner, may not.
	public static bool HasAudioOutput => WaveOutGetNumDevs() > 0;

	// WM_POWERBROADCAST, which Windows sends top-level windows as the system suspends,
	// PBT_APMSUSPEND, and as it resumes after the user woke it, PBT_APMRESUMESUSPEND.
	public static void Suspend(Window window) => SendMessage(window.NativeHandle, 0x0218, 4, 0);

	public static void Resume(Window window) => SendMessage(window.NativeHandle, 0x0218, 7, 0);

	// WM_DISPLAYCHANGE, which Windows sends top-level windows when a display's resolution changes,
	// with the bits per pixel, and the width below the height.
	public static void ChangeDisplay(Window window, int width, int height) => SendMessage(window.NativeHandle, 0x007E, 32, (nint)(((uint)height << 16) | (uint)width));

	// WM_SETTINGCHANGE as Windows sends it when the user changes the cursor size, with the value
	// wxWidgets looks for, 0x2029, which Windows doesn't name.
	public static void ChangeCursorSize(Window window) => SendMessage(window.NativeHandle, 0x001A, 0x2029, 0);

	// WM_SIZING, which Windows sends a window as the user drags its bottom right corner,
	// WMSZ_BOTTOMRIGHT, with the bounds it is to have, which the window can change.
	public static NativeRect Resize(Window window, NativeRect bounds) {
		SendMessage(window.NativeHandle, 0x0214, 8, ref bounds);
		return bounds;
	}

	// Windows's RECT, whose right and bottom are just outside it.
	[StructLayout(LayoutKind.Sequential)]
	public record struct NativeRect(int Left, int Top, int Right, int Bottom);

	[LibraryImport("user32.dll", EntryPoint = "SendMessageW")]
	private static partial nint SendMessage(nint window, uint message, nint wParam, nint lParam);

	[LibraryImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
	private static partial nint GetWindowLongPtr(nint window, int index);

	[LibraryImport("kernel32.dll", EntryPoint = "GetModuleHandleW", StringMarshalling = StringMarshalling.Utf16)]
	private static partial nint GetModuleHandle(string? name);

	// A pixel's color in a device context, as 0x00BBGGRR.
	public static uint PixelOf(nint dc, int x, int y) => GetPixel(dc, x, y);

	public static void SetPixelOf(nint dc, int x, int y, uint color) => SetPixel(dc, x, y, color);

	[LibraryImport("gdi32.dll", EntryPoint = "GetPixel")]
	private static partial uint GetPixel(nint dc, int x, int y);

	[LibraryImport("gdi32.dll", EntryPoint = "SetPixel")]
	private static partial uint SetPixel(nint dc, int x, int y, uint color);

	// A GDI bitmap's size, from its BITMAP.
	public static Size BitmapSizeOf(nint bitmap) {
		NativeBitmap value = default;
		return GetObject(bitmap, Marshal.SizeOf<NativeBitmap>(), ref value) != 0 ? new Size(value.Width, value.Height) : default;
	}

	// Draws an icon at its own size, with DI_NORMAL, and says whether it could.
	public static bool DrawIconOn(nint dc, int x, int y, nint icon) => DrawIconEx(dc, x, y, icon, 0, 0, 0, 0, 3) != 0;

	// Windows's BITMAP.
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
}
