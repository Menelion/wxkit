using WxKit.Interop;

namespace WxKit;

internal static unsafe class NativeString {
	// The text follows the length header.
	internal static string Take(WxkString* text) {
		if (text is null) return string.Empty;
		try {
			return new string((char*)(text + 1), 0, checked((int)text->Length));
		} finally {
			WxKitNative.StringFree(text);
		}
	}

	// The shim frees it.
	internal static WxkString* Create(string? text) {
		if (string.IsNullOrEmpty(text)) return null;
		fixed (char* data = text) return WxKitNative.StringNew(data, Length(text));
	}

	internal static nuint Length(string text) => (nuint)text.Length;
}
