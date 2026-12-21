namespace WxKit.Generator.Tweaks;

internal static class Lists {
	public static void Apply(Binding.Tweaks tweaks) {
		tweaks.Class("wxTreeCtrl")
			.Summary("GetItemState", "Returns the item's state, which is the index of its image in the list <see cref=\"SetStateImages\"/> sets, or <see cref=\"TreeItemState.None\"/>.")
			.Summary("SetItemState", "Sets the item's state, which is the index of its image in the list <see cref=\"SetStateImages\"/> sets, or one of <see cref=\"TreeItemState\"/>'s.");
		tweaks.Class("wxTreeCtrl").NonNullReturn("AddRoot", "AppendItem", "InsertItem", "PrependItem");
		tweaks.Class("wxTreeListCtrl").NonNullReturn("AppendItem", "InsertItem", "PrependItem", "GetRootItem");
		tweaks.Class("wxGenericDirCtrl").NonNullReturn("GetRootId");
		tweaks.Enum("wxListColumnFormat", "ListColumnAlignment");
		foreach (string indexed in (string[])["wxListCtrl", "wxListView", "wxListEvent", "wxListItem", "wxTextCtrl", "wxComboBox", "wxBitmapComboBox", "wxSearchCtrl", "wxSpinCtrl", "wxStyledTextCtrl"]) tweaks.Class(indexed, value => value.IntIndexes());
		tweaks.ConstantEnum("ListItemState", "wxLIST_STATE_", isFlags: true);
		tweaks.ConstantEnum("ListItemMask", "wxLIST_MASK_", isFlags: true);
		tweaks.ConstantEnum("ListNextItem", "wxLIST_NEXT_");
		tweaks.ConstantEnum("ListArrangement", "wxLIST_ALIGN_");
		tweaks.ConstantEnum("ListRect", "wxLIST_RECT_");
		tweaks.ConstantEnum("ListFindDirection", "wxLIST_FIND_");
		tweaks.Class("wxListCtrl")
			.DiscardResult("Arrange", "DeleteAllColumns", "DeleteAllItems", "DeleteColumn", "DeleteItem", "EnsureVisible", "ScrollList", "SetColumn", "SetColumnWidth", "SetItem", "SetItemColumnImage", "SetItemData", "SetItemImage", "SetItemPosition", "SetItemState")
			.CheckIndex("DeleteItem", "item", "ItemCount")
			.CheckIndex("EnsureVisible", "item", "ItemCount")
			.CheckIndex("SetItemPosition", "item", "ItemCount")
			.CheckIndex("DeleteColumn", "col", "Columns.Count")
			.CheckIndex("SetColumn", "col", "Columns.Count");
		tweaks.Class("wxTreeListCtrl").DiscardResult("DeleteColumn");
		tweaks.Class("wxListCtrl", list => list
			.ParameterEnum("SetItemState", "state", "ListItemState")
			.ParameterEnum("SetItemState", "stateMask", "ListItemState")
			.ParameterEnum("GetItemState", "stateMask", "ListItemState")
			.ParameterEnum("GetItemState", "return", "ListItemState")
			.ParameterEnum("GetNextItem", "geometry", "ListNextItem")
			.ParameterEnum("GetNextItem", "state", "ListItemState")
			.ParameterEnum("Arrange", "flag", "ListArrangement")
			.ParameterEnum("GetItemRect", "code", "ListRect")
			.ParameterEnum("GetSubItemRect", "code", "ListRect")
			.ParameterEnum("FindItem", "direction", "ListFindDirection")
			.ParameterEnum("InsertColumn", "format", "wxListColumnFormat")
			.ParameterName("InsertColumn", "format", "alignment")
			.ParameterName("AppendColumn", "format", "alignment")
			.ParameterEnum("SetSingleStyle", "style", "ListCtrlStyle")
			.Director("OnGetItemText", "OnGetItemImage", "OnGetItemColumnImage", "OnGetItemIsChecked")
			.Ignore("SetItemPtrData")
			.Rename("GetItemRect", "TryGetItemRect")
			.Rename("GetSubItemRect", "TryGetSubItemRect")
			.Rename("GetColumnOrder", "GetColumnPosition")
			.Rename("GetColumnIndexFromOrder", "GetColumnAtPosition"));
		tweaks.Class("wxListView");
		tweaks.Class("wxListItem", item => item.ValueObject().Property("Data", "GetData")
			.ParameterEnum("GetState", "return", "ListItemState")
			.ParameterEnum("SetState", "state", "ListItemState")
			.ParameterEnum("SetStateMask", "stateMask", "ListItemState")
			.ParameterEnum("GetMask", "return", "ListItemMask")
			.ParameterEnum("SetMask", "mask", "ListItemMask"));
		tweaks.Class("wxListEvent", e => e.ParameterEnum("GetMask", "return", "ListItemMask"));
		// SetItemData is hand-written, since wxTreeCtrl doesn't delete the data it replaces. wxMSW
		// only calls OnCompareItems on a class derived from wxTreeCtrl, so the director is one.
		// GetFirstChild and GetNextChild share a cookie, which can't cross, so the hand-written
		// GetChildren calls them in the shim.
		tweaks.Class("wxTreeCtrl", tree => tree
			.Director("OnCompareItems")
			.DirectorClassInfo()
			.Ignore("SetItemData", "OnCompareItems", "GetFirstChild", "GetNextChild")
			.ParameterName("GetSelections", "selection", "selections")
			.Rename("GetBoundingRect", "TryGetBoundingRect"));
		tweaks.Class("wxTreeEvent").IgnoreEvent("EVT_TREE_GET_INFO", "EVT_TREE_SET_INFO");
		tweaks.Enum("wxDataViewColumnFlags", "DataViewColumnFlags", isFlags: true);
		tweaks.Class("wxDataViewColumn", column => column
			.InheritUnboundBases()
			.NoConstructors()
			.Ignore("GetRenderer", "SetFlag", "ClearFlag", "ToggleFlag", "ChangeFlag", "HasFlag")
			.ParameterEnum("SetFlags", "flags", "wxDataViewColumnFlags")
			.ParameterEnum("GetFlags", "return", "wxDataViewColumnFlags"));
		// Deleting columns is hand-written, to mark their objects destroyed, and DeleteColumn's shim
		// deletes the column the generic control only drops.
		tweaks.Class("wxDataViewCtrl", view => view
			.ParameterName("GetSelections", "sel", "selections")
			.ParameterName("SetSelections", "sel", "selections")
			.DiscardUnboundReturns()
			.Internal("AssociateModel", "ClearColumns")
			.Ignore("GetModel", "AppendColumn", "PrependColumn", "InsertColumn", "GetSortingColumns", "DeleteColumn")
			.ParameterEnum("AppendTextColumn", "flags", "wxDataViewColumnFlags")
			.ParameterEnum("AppendToggleColumn", "flags", "wxDataViewColumnFlags")
			.ParameterEnum("AppendProgressColumn", "flags", "wxDataViewColumnFlags")
			.ParameterEnum("AppendIconTextColumn", "flags", "wxDataViewColumnFlags")
			.ParameterEnum("AppendBitmapColumn", "flags", "wxDataViewColumnFlags")
			.ParameterEnum("AppendDateColumn", "flags", "wxDataViewColumnFlags")
			.ParameterEnum("PrependTextColumn", "flags", "wxDataViewColumnFlags")
			.ParameterEnum("PrependToggleColumn", "flags", "wxDataViewColumnFlags")
			.ParameterEnum("PrependProgressColumn", "flags", "wxDataViewColumnFlags")
			.ParameterEnum("PrependIconTextColumn", "flags", "wxDataViewColumnFlags")
			.ParameterEnum("PrependBitmapColumn", "flags", "wxDataViewColumnFlags")
			.ParameterEnum("PrependDateColumn", "flags", "wxDataViewColumnFlags"));
		tweaks.Class("wxDataViewListCtrl", view => view
			.DiscardUnboundReturns()
			.Ignore("GetStore", "AppendColumn", "PrependColumn", "InsertColumn")
			.ParameterEnum("AppendTextColumn", "flags", "wxDataViewColumnFlags")
			.ParameterEnum("AppendToggleColumn", "flags", "wxDataViewColumnFlags")
			.ParameterEnum("AppendProgressColumn", "flags", "wxDataViewColumnFlags")
			.ParameterEnum("AppendIconTextColumn", "flags", "wxDataViewColumnFlags"));
		// The interface headers leave out its wxWithImages base.
		tweaks.Class("wxDataViewTreeCtrl", view => view.Bases("wxDataViewCtrl", "wxWithImages").DiscardUnboundReturns().Ignore("GetStore", "GetImageList", "SetImageList", "GetUpdatedImageListFor"));
		tweaks.Class("wxDataViewEvent", dataViewEvent => dataViewEvent
			.ParameterEnum("SetDragFlags", "flags", "DragFlags")
			.ParameterEnum("GetDragFlags", "return", "DragFlags"));
		tweaks.Class("wxDataViewIconText").ValueObject();
		tweaks.Class("wxDataViewIconText").Ignore("SetIcon").Internal("GetIcon", "SetBitmapBundle");
		tweaks.Class("wxDataViewTreeCtrl").Internal("GetItemIcon", "GetItemExpandedIcon", "SetItemIcon", "SetItemExpandedIcon");
		// A model is reference counted, so .NET releases its reference with DecRef.
		tweaks.Class("wxDataViewModel", model => model
			.Handwritten()
			.Plain()
			.InheritUnboundBases()
			.Internal("wxDataViewModel", "DecRef", "ItemAdded", "ItemDeleted", "ItemChanged", "ValueChanged", "Cleared", "Resort")
			.InternalDirector("GetValue", "SetValue", "GetParent", "IsContainer", "GetChildren", "IsEnabled", "GetAttr", "HasContainerColumns", "HasDefaultCompare")
			.InternalDirectorWithBase("Compare"));
		tweaks.Class("wxDataViewVirtualListModel", model => model
			.Handwritten()
			.Plain("wxDataViewModel")
			.NoBase()
			.InheritUnboundBases()
			.Internal("wxDataViewVirtualListModel", "Reset", "RowAppended", "RowPrepended", "RowInserted", "RowDeleted", "RowChanged", "RowValueChanged", "GetCount", "GetItem", "GetRow")
			.InternalDirector("GetValueByRow", "SetValueByRow", "IsEnabledByRow", "GetAttrByRow", "Compare"));
		foreach (string control in (string[])["wxTreeListCtrl", "wxTreeListEvent", "wxGenericDirCtrl", "wxFileCtrl", "wxFileCtrlEvent", "wxEditableListBox"]) {
			tweaks.Class(control);
		}
		tweaks.Class("wxGenericDirCtrl", tree => tree
			.Ignore("Init")
			.StylesPrefixed("DIRCTRL")
			.ParameterName("wxGenericDirCtrl", "dir", "directory")
			.Property("RootItem", "GetRootId")
			.Rename("ReCreateTree", "RecreateTree"));
		tweaks.Class("wxFileCtrl").ParameterName("wxFileCtrl", "wildCard", "wildcard");
		tweaks.Class("wxEditableListBox").Rename("GetDelButton", "DeleteButton");
	}
}
