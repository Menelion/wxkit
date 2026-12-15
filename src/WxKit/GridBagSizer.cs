using WxKit.Interop;

namespace WxKit;

// wxWidgets asserts on a taken cell and deletes a sizer it couldn't add, so each Add checks first.
public unsafe partial class GridBagSizer {
	/// <summary>Adds a window at a cell. Returns false when an item is there already, which leaves the window out.</summary>
	public bool Add(Window window, GridPosition position, GridSpan? span = null, SizerFlags flags = default) {
		ArgumentNullException.ThrowIfNull(window);
		GridSpan cells = span ?? GridSpan.Default;
		if (IsTaken(position, cells)) return false;
		WxKitNative.GridBagSizerAddWindowGridPositionGridSpanIntInt(Native, window.Native, position, cells, flags.FlagsValue, Border(flags));
		return true;
	}

	/// <summary>Adds a sizer at a cell, which then belongs to this one. Returns false when an item is there already, which leaves the sizer out.</summary>
	public bool Add(Sizer sizer, GridPosition position, GridSpan? span = null, SizerFlags flags = default) {
		ArgumentNullException.ThrowIfNull(sizer);
		GridSpan cells = span ?? GridSpan.Default;
		if (IsTaken(position, cells)) return false;
		WxKitNative.GridBagSizerAddSizerGridPositionGridSpanIntInt(Native, Adopt(sizer), position, cells, flags.FlagsValue, Border(flags));
		return true;
	}

	/// <summary>Adds empty space of a size at a cell. Returns false when an item is there already.</summary>
	public bool AddSpacer(Size size, GridPosition position, GridSpan? span = null, SizerFlags flags = default) {
		GridSpan cells = span ?? GridSpan.Default;
		if (IsTaken(position, cells)) return false;
		WxKitNative.GridBagSizerAddIntIntGridPositionGridSpanIntInt(Native, size.Width, size.Height, position, cells, flags.FlagsValue, Border(flags));
		return true;
	}

	private bool IsTaken(GridPosition position, GridSpan span) => WxKitNative.GridBagSizerCheckForIntersection(Native, position, span) != 0;
}
