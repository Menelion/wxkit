using WxKit.Interop;

namespace WxKit;

// A data view's icons are Bitmaps, as what sets them takes, where wxWidgets gives back a wxIcon of
// the bitmap it keeps, which is copied into a bitmap here.

public unsafe partial class DataViewIconText {
	/// <summary>The image shown beside the text, or null for none.</summary>
	public Bitmap? Bitmap {
		get => ToBitmap(WxKitNative.DataViewIconTextGetIcon(Native));
		set => WxKitNative.DataViewIconTextSetBitmapBundle(Native, value is null ? null : value.Native);
	}

	// The bitmap of an icon wxWidgets gave, which is null when it has none.
	internal static Bitmap? ToBitmap(WxkObject* native) {
		using Icon? icon = Icon.Take(native);
		return icon is null ? null : Bitmap.FromIcon(icon);
	}
}

public unsafe partial class DataViewTreeCtrl {
	/// <summary>The item's icon, or null when it has none.</summary>
	public Bitmap? GetItemIcon(DataViewItem item) => DataViewIconText.ToBitmap(WxKitNative.DataViewTreeCtrlGetItemIcon(Native, item.Value));

	/// <summary>The icon a container shows when it is expanded, or null when it has none.</summary>
	public Bitmap? GetItemExpandedIcon(DataViewItem item) => DataViewIconText.ToBitmap(WxKitNative.DataViewTreeCtrlGetItemExpandedIcon(Native, item.Value));

	/// <summary>Sets the item's icon, or takes it away with null.</summary>
	public void SetItemIcon(DataViewItem item, Bitmap? icon) => WxKitNative.DataViewTreeCtrlSetItemIcon(Native, item.Value, icon is null ? null : icon.Native);

	/// <summary>Sets the icon a container shows when it is expanded, or takes it away with null.</summary>
	public void SetItemExpandedIcon(DataViewItem item, Bitmap? icon) => WxKitNative.DataViewTreeCtrlSetItemExpandedIcon(Native, item.Value, icon is null ? null : icon.Native);
}
