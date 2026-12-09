using WxKit.Interop;

namespace WxKit;

public unsafe partial class HyperlinkCtrl {
	/// <summary>
	/// Creates a link that shows <paramref name="label"/> and goes to <paramref name="url"/>, or,
	/// when it is null, to the label, as a link whose label is its address does.
	/// </summary>
	public HyperlinkCtrl(Window parent, string label, Uri? url, int id = StandardId.Any, Point? position = null, Size? size = null, HyperlinkCtrlStyle style = HyperlinkCtrlStyle.Default) : this(CreateNative(parent, label, NativeUri.ToText(url), id, position, size, style)) {
	}

	/// <summary>
	/// Creates a link that shows <paramref name="label"/> and goes to <paramref name="url"/>, given
	/// as text, as in <c>new HyperlinkCtrl(panel, "WxKit", "https://example.com")</c>, which the
	/// control keeps as it is, or, when it is empty, to the label. <see cref="Url"/> gives it back
	/// as a <see cref="Uri"/>.
	/// </summary>
	public HyperlinkCtrl(Window parent, string label, string url, int id = StandardId.Any, Point? position = null, Size? size = null, HyperlinkCtrlStyle style = HyperlinkCtrlStyle.Default) : this(CreateNative(parent, label, url, id, position, size, style)) {
	}

	private static WxkWindow* CreateNative(Window parent, string label, string url, int id, Point? position, Size? size, HyperlinkCtrlStyle style) {
		Application.VerifyAccess();
		ArgumentNullException.ThrowIfNull(parent);
		ArgumentNullException.ThrowIfNull(label);
		ArgumentNullException.ThrowIfNull(url);
		fixed (char* labelText = label)
		fixed (char* urlText = url) {
			return WxKitNative.HyperlinkCtrlCreate((WxkWindow*)parent.Native, id, labelText, NativeString.Length(label), urlText, NativeString.Length(url), position ?? Point.Default, size ?? Size.Default, (long)style);
		}
	}
}
