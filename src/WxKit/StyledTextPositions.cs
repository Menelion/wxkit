using WxKit.Interop;

namespace WxKit;

public unsafe partial class StyledTextCtrl {
	/// <summary>
	/// The position of a character of <see cref="Value"/>, which is what the control's other members take. Positions
	/// count the bytes of UTF-8 before them, so the two differ after the first character that isn't ASCII. An index
	/// between the two halves of a surrogate pair gives where the pair starts.
	/// </summary>
	/// <exception cref="ArgumentOutOfRangeException">The index is negative, or greater than the length of the text.</exception>
	public int PositionFromIndex(int index) {
		ArgumentOutOfRangeException.ThrowIfNegative(index);
		if (index == 0) return 0;
		WxkWindow* native = Native;
		int position = WxKitNative.StyledTextCtrlPositionRelativeCodeUnits(native, 0, index);
		if (position > 0) return position;
		ArgumentOutOfRangeException.ThrowIfGreaterThan(index, IndexFromPosition(Length));
		return PositionFromIndex(index - 1);
	}

	/// <summary>The index in <see cref="Value"/> of the character at a position. The opposite of <see cref="PositionFromIndex"/>.</summary>
	/// <exception cref="ArgumentOutOfRangeException">The position is negative, or greater than <see cref="Length"/>.</exception>
	public int IndexFromPosition(int position) {
		ArgumentOutOfRangeException.ThrowIfNegative(position);
		ArgumentOutOfRangeException.ThrowIfGreaterThan(position, Length);
		return WxKitNative.StyledTextCtrlCountCodeUnits(Native, 0, position);
	}
}
