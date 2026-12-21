using WxKit.Interop;

namespace WxKit;

public unsafe partial class DataViewListCtrl {
	/// <summary>
	/// A cell's value: text, a <see cref="bool"/> in a toggle column, a number, a <see cref="Bitmap"/>, an
	/// <see cref="Icon"/>, or a <see cref="DataViewIconText"/>. Whole numbers come back as a <see cref="long"/>.
	/// </summary>
	/// <exception cref="ArgumentOutOfRangeException">The control has no such row or column.</exception>
	public object? this[int row, int column] {
		get {
			using NativeVariant value = new(null);
			ReadCell(value.Handle, row, column);
			return NativeVariant.Get(value.Handle);
		}
		set {
			ReadCell(null, row, column);
			using NativeVariant native = new(value);
			WxKitNative.DataViewListCtrlSetValue(Native, native.Handle, (uint)row, (uint)column);
		}
	}

	private void ReadCell(WxkVariant* value, int row, int column) {
		if (WxKitNative.DataViewListCtrlReadValue(Native, value, row, column) != 0) return;
		bool isRow = row >= 0 && row < ItemCount;
		throw new ArgumentOutOfRangeException(isRow ? nameof(column) : nameof(row), isRow ? column : row, $"The control has no such {(isRow ? "column" : "row")}.");
	}
}
