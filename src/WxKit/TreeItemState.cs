namespace WxKit;

/// <summary>The states <see cref="TreeCtrl.SetItemState"/> takes besides the index of a state image.</summary>
public static class TreeItemState {
	/// <summary>No state, which shows no state image. Wraps wxTREE_ITEMSTATE_NONE.</summary>
	public const int None = -1;

	/// <summary>The state after the item's, going around from the last to the first. Wraps wxTREE_ITEMSTATE_NEXT.</summary>
	public const int Next = -2;

	/// <summary>The state before the item's, going around from the first to the last. Wraps wxTREE_ITEMSTATE_PREV.</summary>
	public const int Previous = -3;
}
