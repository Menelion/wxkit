using WxKit.Interop;

namespace WxKit;

internal static unsafe class NativeUri {
	internal static Uri? Take(WxkString* text) => FromText(NativeString.Take(text));

	internal static Uri? FromText(string text) {
		if (text.Length == 0) return null;
		if (Uri.TryCreate(text, UriKind.Absolute, out Uri? absolute)) return absolute;
		return Uri.TryCreate(text, UriKind.Relative, out Uri? relative) ? relative : null;
	}

	internal static string ToText(Uri? address) => address is null ? string.Empty : address.IsAbsoluteUri ? address.AbsoluteUri : address.OriginalString;
}
