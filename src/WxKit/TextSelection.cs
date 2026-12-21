using WxKit.Interop;

namespace WxKit;

public unsafe partial class TextCtrl {
	/// <summary>
	/// Returns where in the control the character at a position is shown, in pixels, or null where
	/// the platform can't tell: always on macOS, and for a single-line control on Linux. Wraps
	/// PositionToCoords.
	/// </summary>
	public Point? PositionToCoords(int position) {
		Point point = WxKitNative.TextCtrlPositionToCoords(Native, position);
		return point == Point.Default ? null : point;
	}

	private void GetSelection(out int from, out int to) {
		long first = 0;
		long end = 0;
		WxKitNative.TextCtrlGetSelection(Native, &first, &end);
		from = checked((int)first);
		to = checked((int)end);
	}

	/// <summary>Where the selected text starts, or the insertion point when nothing is selected. Setting it keeps the length.</summary>
	public int SelectionStart {
		get {
			GetSelection(out int from, out _);
			return from;
		}
		set => Select(value..(value + SelectionLength));
	}

	/// <summary>How many characters are selected. Setting it keeps the start.</summary>
	public int SelectionLength {
		get {
			GetSelection(out int from, out int to);
			return to - from;
		}
		set {
			int start = SelectionStart;
			Select(start..(start + value));
		}
	}
}

public unsafe partial class ComboBox {
	private void GetSelection(out int from, out int to) {
		long first = 0;
		long end = 0;
		WxKitNative.ComboBoxGetSelectionOutLongOutLong(Native, &first, &end);
		from = checked((int)first);
		to = checked((int)end);
	}

	/// <summary>Where the selected text starts in the text box, or the insertion point when nothing is selected. Setting it keeps the length. <see cref="SelectedIndex"/> is the item chosen.</summary>
	public int SelectionStart {
		get {
			GetSelection(out int from, out _);
			return from;
		}
		set => Select(value..(value + SelectionLength));
	}

	/// <summary>How many characters are selected in the text box. Setting it keeps the start.</summary>
	public int SelectionLength {
		get {
			GetSelection(out int from, out int to);
			return to - from;
		}
		set {
			int start = SelectionStart;
			Select(start..(start + value));
		}
	}
}

public unsafe partial class SearchCtrl {
	private void GetSelection(out int from, out int to) {
		long first = 0;
		long end = 0;
		WxKitNative.SearchCtrlGetSelection(Native, &first, &end);
		from = checked((int)first);
		to = checked((int)end);
	}

	/// <summary>Where the selected text starts, or the insertion point when nothing is selected. Setting it keeps the length.</summary>
	public int SelectionStart {
		get {
			GetSelection(out int from, out _);
			return from;
		}
		set => Select(value..(value + SelectionLength));
	}

	/// <summary>How many characters are selected. Setting it keeps the start.</summary>
	public int SelectionLength {
		get {
			GetSelection(out int from, out int to);
			return to - from;
		}
		set {
			int start = SelectionStart;
			Select(start..(start + value));
		}
	}
}
