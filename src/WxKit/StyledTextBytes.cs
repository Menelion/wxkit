using WxKit.Interop;

namespace WxKit;

public unsafe partial class StyledTextCtrl {
	/// <summary>Copies <paramref name="text"/> to the clipboard, rather than what is selected.</summary>
	public void CopyText(string text) {
		ArgumentNullException.ThrowIfNull(text);
		fixed (char* characters = text) {
			WxKitNative.StyledTextCtrlCopyText(Native, characters, NativeString.Length(text));
		}
	}

	/// <summary>Changes the text being inserted, in a <see cref="Modified"/> handler for <see cref="StyledTextModificationFlags.InsertCheck"/>.</summary>
	public void ChangeInsertion(string text) {
		ArgumentNullException.ThrowIfNull(text);
		fixed (char* characters = text) {
			WxKitNative.StyledTextCtrlChangeInsertion(Native, characters, NativeString.Length(text));
		}
	}

	/// <summary>The style of each UTF-8 byte of a line's annotation, or all 0 when one style covers it, as <see cref="AnnotationGetStyle"/> gives.</summary>
	public byte[] AnnotationGetStyles(int line) => GetLineStyles(line, margin: false);

	/// <summary>Styles each UTF-8 byte of a line's annotation, once its text is set.</summary>
	/// <exception cref="ArgumentException">There isn't one style for each byte.</exception>
	public void AnnotationSetStyles(int line, ReadOnlySpan<byte> styles) => SetLineStyles(line, styles, margin: false);

	/// <summary>The style of each UTF-8 byte of a line's margin text, or all 0 when one style covers it, as <see cref="MarginGetStyle"/> gives.</summary>
	public byte[] MarginGetStyles(int line) => GetLineStyles(line, margin: true);

	/// <summary>Styles each UTF-8 byte of a line's margin text, once its text is set.</summary>
	/// <exception cref="ArgumentException">There isn't one style for each byte.</exception>
	public void MarginSetStyles(int line, ReadOnlySpan<byte> styles) => SetLineStyles(line, styles, margin: true);

	private byte[] GetLineStyles(int line, bool margin) {
		WxkWindow* native = Native;
		byte flag = margin ? (byte)1 : (byte)0;
		byte[] styles = new byte[WxKitNative.StyledTextCtrlGetLineTextLength(native, flag, line)];
		if (styles.Length == 0) return styles;
		fixed (byte* bytes = styles) WxKitNative.StyledTextCtrlGetLineStyles(native, flag, line, bytes);
		return styles;
	}

	// Scintilla reads a style for every byte of the text, however many it is given.
	private void SetLineStyles(int line, ReadOnlySpan<byte> styles, bool margin) {
		WxkWindow* native = Native;
		byte flag = margin ? (byte)1 : (byte)0;
		int length = WxKitNative.StyledTextCtrlGetLineTextLength(native, flag, line);
		if (styles.Length != length) throw new ArgumentException($"The text is {length} bytes of UTF-8, and {styles.Length} styles were given for it.", nameof(styles));
		if (length == 0) return;
		fixed (byte* bytes = styles) WxKitNative.StyledTextCtrlSetLineStyles(native, flag, line, bytes);
	}
}
