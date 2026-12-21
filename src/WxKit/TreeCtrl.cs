using WxKit.Interop;

namespace WxKit;

public unsafe partial class TreeCtrl {
	/// <summary>The item last clicked or otherwise selected, which null leaves no item.</summary>
	public TreeItemId? FocusedItem {
		get => TreeItemId.OrNull(WxKitNative.TreeCtrlGetFocusedItem(Native));
		set {
			if (value is TreeItemId item) {
				WxKitNative.TreeCtrlSetFocusedItem(Native, item.Value);
			} else {
				WxKitNative.TreeCtrlClearFocusedItem(Native);
			}
		}
	}

	/// <summary>
	/// The item's children in order, none when it has none, as wxTreeCtrl's GetFirstChild and
	/// GetNextChild give them. The list is taken when called, so the tree can change while a loop
	/// goes through it, such as one that deletes some of them.
	/// </summary>
	public IReadOnlyList<TreeItemId> GetChildren(TreeItemId item) => NativeNumbers.TakeTreeItems(WxKitNative.TreeCtrlGetChildren(Native, item.Value));
}
