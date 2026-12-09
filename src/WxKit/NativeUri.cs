using WxKit.Interop;

namespace WxKit;

// An address wxWidgets holds as text is a Uri, and no address, which wxWidgets holds as empty
// text, is null. An address goes in as Uri.AbsoluteUri, escaped as a browser wants it, or as the
// text of a relative one. Text coming back that isn't an absolute address, such as one an
// application set, is a relative Uri holding the text, and text that can't be either, such as
// "http://a b", is null rather than an exception.
internal static unsafe class NativeUri {
	internal static Uri? Take(WxkString* text) => FromText(NativeString.Take(text));

	internal static Uri? FromText(string text) {
		if (text.Length == 0) return null;
		if (Uri.TryCreate(text, UriKind.Absolute, out Uri? absolute)) return absolute;
		return Uri.TryCreate(text, UriKind.Relative, out Uri? relative) ? relative : null;
	}

	internal static string ToText(Uri? address) => address is null ? string.Empty : address.IsAbsoluteUri ? address.AbsoluteUri : address.OriginalString;
}
