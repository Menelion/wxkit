using WxKit.Interop;

namespace WxKit;

// wxWidgets asserts on a taken cell and deletes a sizer it couldn't add, so each Add checks first.
public unsafe partial class GridBagSizer {
	/// <summary>Adds a window at a cell.</summary>
	/// <exception cref="InvalidOperationException">An item is in the cells already, which <see cref="CheckForIntersection"/> tells.</exception>
	public void Add(Window window, GridPosition position, GridSpan? span = null, SizerFlags flags = default) {
		ArgumentNullException.ThrowIfNull(window);
		GridSpan cells = span ?? GridSpan.Default;
		ThrowIfTaken(position, cells);
		WxKitNative.GridBagSizerAddWindowGridPositionGridSpanIntInt(Native, window.Native, position, cells, flags.FlagsValue, Border(flags));
	}

	/// <summary>Adds a sizer at a cell, which then belongs to this one.</summary>
	/// <exception cref="InvalidOperationException">An item is in the cells already, which <see cref="CheckForIntersection"/> tells.</exception>
	public void Add(Sizer sizer, GridPosition position, GridSpan? span = null, SizerFlags flags = default) {
		ArgumentNullException.ThrowIfNull(sizer);
		GridSpan cells = span ?? GridSpan.Default;
		ThrowIfTaken(position, cells);
		WxKitNative.GridBagSizerAddSizerGridPositionGridSpanIntInt(Native, Adopt(sizer), position, cells, flags.FlagsValue, Border(flags));
	}

	/// <summary>Adds empty space of a size at a cell.</summary>
	/// <exception cref="InvalidOperationException">An item is in the cells already, which <see cref="CheckForIntersection"/> tells.</exception>
	public void AddSpacer(Size size, GridPosition position, GridSpan? span = null, SizerFlags flags = default) {
		GridSpan cells = span ?? GridSpan.Default;
		ThrowIfTaken(position, cells);
		WxKitNative.GridBagSizerAddIntIntGridPositionGridSpanIntInt(Native, size.Width, size.Height, position, cells, flags.FlagsValue, Border(flags));
	}

	/// <summary>Moves an item to another cell.</summary>
	/// <exception cref="InvalidOperationException">Another item is in the cells already.</exception>
	public void SetItemPosition(Window window, GridPosition position) {
		ArgumentNullException.ThrowIfNull(window);
		GridPosition current = GetItemPosition(window);
		ThrowIfTaken(position, GetItemSpan(window), current);
		WxKitNative.GridBagSizerSetItemPositionWindowGridPosition(Native, window.Native, position);
	}

	/// <summary>Moves an item to another cell.</summary>
	/// <exception cref="InvalidOperationException">Another item is in the cells already.</exception>
	public void SetItemPosition(Sizer sizer, GridPosition position) {
		ArgumentNullException.ThrowIfNull(sizer);
		GridPosition current = GetItemPosition(sizer);
		ThrowIfTaken(position, GetItemSpan(sizer), current);
		WxKitNative.GridBagSizerSetItemPositionSizerGridPosition(Native, (WxkSizer*)sizer.Native, position);
	}

	/// <summary>Moves an item to another cell.</summary>
	/// <exception cref="InvalidOperationException">Another item is in the cells already.</exception>
	public void SetItemPosition(int index, GridPosition position) {
		GridPosition current = GetItemPosition(index);
		ThrowIfTaken(position, GetItemSpan(index), current);
		WxKitNative.GridBagSizerSetItemPositionSizeTGridPosition(Native, checked((nuint)index), position);
	}

	/// <summary>Sets how many rows and columns an item spans.</summary>
	/// <exception cref="InvalidOperationException">Another item is in the cells already.</exception>
	public void SetItemSpan(Window window, GridSpan span) {
		ArgumentNullException.ThrowIfNull(window);
		GridPosition current = GetItemPosition(window);
		ThrowIfTaken(current, span, current);
		WxKitNative.GridBagSizerSetItemSpanWindowGridSpan(Native, window.Native, span);
	}

	/// <summary>Sets how many rows and columns an item spans.</summary>
	/// <exception cref="InvalidOperationException">Another item is in the cells already.</exception>
	public void SetItemSpan(Sizer sizer, GridSpan span) {
		ArgumentNullException.ThrowIfNull(sizer);
		GridPosition current = GetItemPosition(sizer);
		ThrowIfTaken(current, span, current);
		WxKitNative.GridBagSizerSetItemSpanSizerGridSpan(Native, (WxkSizer*)sizer.Native, span);
	}

	/// <summary>Sets how many rows and columns an item spans.</summary>
	/// <exception cref="InvalidOperationException">Another item is in the cells already.</exception>
	public void SetItemSpan(int index, GridSpan span) {
		GridPosition current = GetItemPosition(index);
		ThrowIfTaken(current, span, current);
		WxKitNative.GridBagSizerSetItemSpanSizeTGridSpan(Native, checked((nuint)index), span);
	}

	private void ThrowIfTaken(GridPosition position, GridSpan span) {
		if (WxKitNative.GridBagSizerCheckForIntersection(Native, position, span) != 0) throw Taken(position);
	}

	// wxWidgets asserts when the item can't move, so this looks first. No two items start at one cell, so moving is where the item being changed starts.
	private void ThrowIfTaken(GridPosition position, GridSpan span, GridPosition moving) {
		int count = ItemCount;
		for (int index = 0; index < count; index++) {
			GridPosition other = GetItemPosition(index);
			if (other == moving) continue;
			GridSpan cells = GetItemSpan(index);
			if (other.Row < position.Row + span.Rows && position.Row < other.Row + cells.Rows && other.Column < position.Column + span.Columns && position.Column < other.Column + cells.Columns) throw Taken(position);
		}
	}

	private static InvalidOperationException Taken(GridPosition position) => new($"Another item is in the cells at row {position.Row}, column {position.Column}.");
}
