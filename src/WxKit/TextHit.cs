using WxKit.Interop;

namespace WxKit;

/// <summary>Where a point is in a control's text, which HitTest returns.</summary>
/// <param name="Result">Whether the point is on the text, or where it is beside it.</param>
/// <param name="Position">The position of the character nearest the point, or 0 when the platform can't tell.</param>
public readonly record struct TextHit(TextCtrlHitTestResult Result, int Position);

public unsafe partial class TextCtrl {
	/// <summary>Finds the character shown at a point. Wraps HitTest.</summary>
	public new TextHit HitTest(Point point) {
		long position = 0;
		int result = WxKitNative.TextCtrlHitTest(Native, point, &position);
		return new TextHit((TextCtrlHitTestResult)result, checked((int)position));
	}
}

public unsafe partial class StyledTextCtrl {
	/// <summary>Finds the character shown at a point. Wraps HitTest.</summary>
	public new TextHit HitTest(Point point) {
		long position = 0;
		int result = WxKitNative.StyledTextCtrlHitTest(Native, point, &position);
		return new TextHit((TextCtrlHitTestResult)result, checked((int)position));
	}

	/// <summary>
	/// Finds text between two positions, and returns where the match starts and ends, or null when
	/// there is none. A minimum after the maximum searches backward. Wraps FindText.
	/// </summary>
	public Range? FindText(int minPosition, int maxPosition, string text, StyledTextFindFlags flags = StyledTextFindFlags.None) {
		ArgumentNullException.ThrowIfNull(text);
		int end = 0;
		int start;
		fixed (char* chars = text) start = WxKitNative.StyledTextCtrlFindRange(Native, minPosition, maxPosition, chars, NativeString.Length(text), (int)flags, &end);
		return start >= 0 ? start..end : null;
	}
}
