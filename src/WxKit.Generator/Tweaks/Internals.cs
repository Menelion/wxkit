namespace WxKit.Generator.Tweaks;

internal static class Internals {
	public static void Apply(Binding.Tweaks tweaks) {
		tweaks.Class("wxWindow").Ignore(
			"AddChild", "RemoveChild", "SetContainingSizer", "PushEventHandler", "PopEventHandler", "RemoveEventHandler", "SetNextHandler", "SetPreviousHandler",
			"OnInternalIdle", "InformFirstDirection", "CacheBestSize", "AcceptsFocus", "AcceptsFocusFromKeyboard", "AcceptsFocusRecursively");
		foreach (string sizer in (string[])["wxBoxSizer", "wxGridSizer", "wxFlexGridSizer", "wxStaticBoxSizer", "wxStdDialogButtonSizer", "wxWrapSizer", "wxGridBagSizer"]) tweaks.Class(sizer).Ignore("CalcMin", "RepositionChildren");
		tweaks.Class("wxBoxSizer").Ignore("InformFirstDirection");
		tweaks.Class("wxWrapSizer").Ignore("InformFirstDirection");
		tweaks.Class("wxPanel").Ignore("AcceptsFocus");
		tweaks.Class("wxSplitterWindow").Ignore("OnSashPositionChange", "OnDoubleClickSash", "OnUnsplit");
		tweaks.Class("wxImage").Ignore("CleanUpHandlers", "InitStandardHandlers");
		tweaks.Class("wxBitmap").Ignore("CleanUpHandlers", "InitStandardHandlers");
		tweaks.Class("wxDC").Ignore("StartDoc", "EndDoc", "StartPage", "EndPage");
		tweaks.Class("wxPaintDC").Internal("wxPaintDC");
		tweaks.Class("wxMenuBar").Ignore("Attach", "Detach");
		tweaks.Class("wxEvent").Ignore("GetEventUserData", "GetEventCategory", "IsCommandEvent");
		tweaks.Class("wxDialog").Ignore(
			"CanDoLayoutAdaptation", "DoLayoutAdaptation", "EnableLayoutAdaptation", "IsLayoutAdaptationEnabled", "GetLayoutAdaptationDone", "SetLayoutAdaptationDone",
			"GetLayoutAdaptationLevel", "SetLayoutAdaptationLevel", "GetLayoutAdaptationMode", "SetLayoutAdaptationMode");
		tweaks.Class("wxStyledTextCtrl").Ignore("DoDragEnter", "DoDragOver", "DoDragLeave", "DoDropText");
		tweaks.Class("wxStyledTextCtrl").Ignore("GetText", "SetText", "GetTextLength", "GetCurrentPos", "SetCurrentPos");
		tweaks.Class("wxScrolledWindow").Ignore("PrepareDC");
		Repeats(tweaks);
		Forms(tweaks);
		Properties(tweaks);
	}

	private static void Forms(Binding.Tweaks tweaks) {
		tweaks.Class("wxFont").Ignore("MakeBold", "MakeItalic", "MakeLarger", "MakeSmaller", "MakeStrikethrough", "MakeUnderlined", "Scale")
			.Rename("Bold", "WithBold").Rename("Italic", "WithItalic").Rename("Underlined", "WithUnderline").Rename("Strikethrough", "WithStrikethrough")
			.Rename("Larger", "WithLargerSize").Rename("Smaller", "WithSmallerSize").Rename("Scaled", "WithScaledSize");
		// wxWidgets' constructors take rows or columns first by how many follow, so this one is hand-written.
		foreach (string grid in (string[])["wxGridSizer", "wxFlexGridSizer"]) tweaks.Class(grid).IgnoreOverload(grid, "vgap", "int").InternalOverload(grid, "gap", "const wxSize &");
		tweaks.Class("wxWindow").IntParameter("FindWindow", "id").IntParameter("FindWindowById", "id");
		tweaks.Class("wxStyledTextCtrl").Property("LinesOnScreen", "LinesOnScreen");
		tweaks.Class("wxEvent").Property("ShouldPropagate", "ShouldPropagate");
		foreach (string text in (string[])["wxTextCtrl", "wxStyledTextCtrl"]) {
			tweaks.Class(text).Ignore("MarkDirty", "DiscardEdits");
			tweaks.Class(text).Rename("PositionToXY", "TryGetColumnAndLine").ParameterName("PositionToXY", "x", "column").ParameterName("PositionToXY", "y", "line")
				.Rename("XYToPosition", "PositionFromColumnAndLine").ParameterName("XYToPosition", "x", "column").ParameterName("XYToPosition", "y", "line");
		}
		tweaks.Class("wxMouseEvent", e => {
			foreach (string kind in (string[])["Dragging", "Entering", "Leaving", "Moving", "Magnify"]) e.Property("Is" + kind, kind);
			foreach (string button in (string[])["Left", "Middle", "Right", "Aux1", "Aux2"]) {
				e.Property($"Is{button}Down", button + "Down").Property($"Is{button}Up", button + "Up").Property($"Is{button}DoubleClick", button + "DClick").Property($"Is{button}ButtonPressed", button + "IsDown");
			}
		});
	}

	private static void Properties(Binding.Tweaks tweaks) {
		tweaks.Class("wxWindow").Internal("GetWindowStyleFlag", "SetWindowStyleFlag").Ignore("GetWindowStyle", "SetWindowStyle", "HasFlag", "ToggleWindowStyle");
		tweaks.Class("wxListCtrl").Ignore("SetWindowStyleFlag");
		tweaks.Class("wxMessageDialog").StylesKeptApart();
		// wxWidgets documents the text entry dialog's styles only in prose.
		tweaks.Class("wxTextEntryDialog").StylesKeptApart()
			.Style("wxOK", "Ok", "Show an OK button.")
			.Style("wxCANCEL", "Cancel", "Show a Cancel button.")
			.Style("wxCENTRE", "Center", "Center the dialog on its parent, or on the screen without one.")
			.Style("wxTE_MULTILINE", "MultiLine", "The text can have more than one line.")
			.Style("wxTE_PASSWORD", "Password", "The text is shown as password characters.")
			.Style("wxTextEntryDialogStyle", "Default", "OK and Cancel buttons, and centered, which is what the dialog has when no styles are given.");
		foreach (string dialog in (string[])["wxSingleChoiceDialog", "wxMultiChoiceDialog"]) {
			tweaks.Class(dialog)
				.Style("wxCAPTION", "Caption", "Puts a caption on the dialog.")
				.Style("wxSYSTEM_MENU", "SystemMenu", "Shows a system menu.")
				.Style("wxCLOSE_BOX", "CloseBox", "Shows a close box.")
				.Style("wxRESIZE_BORDER", "ResizeBorder", "The dialog can be resized.")
				.Style("wxCHOICEDLG_STYLE", "Default", "A resizable dialog with a caption, a system menu, a close box, and OK and Cancel buttons, centered, which is what the dialog has when no styles are given.");
		}
		tweaks.Class("wxTreeCtrl").Ignore("SetWindowStyle");
		tweaks.Class("wxListItem").LongParameter("SetData", "data").IgnoreOverload("SetData", "data", "void *").Property("Data", "GetData", "SetData");
		tweaks.Class("wxListCtrl").LongParameter("SetItemData", "data");
		// An EventHandler property would hide System.EventHandler in every window class.
		tweaks.Class("wxWindow").Ignore("GetEventHandler", "SetEventHandler");
		tweaks.Class("wxTextValidator").Ignore("HasFlag");
		tweaks.Enum("wxTextValidatorStyle", "TextValidatorStyle", isFlags: true);
		tweaks.Class("wxFont").ParameterName("SetSymbolicSizeRelativeTo", "base", "baseSize");
		tweaks.Class("wxWindow").Ignore("SetFocusFromKbd", "GetMinSizeFromKnownDirection", "AdjustForLayoutDirection", "UseBackgroundColour", "UseForegroundColour").IgnoreOverload("GetBorder", "flags", "long");
		tweaks.Class("wxTopLevelWindow").Ignore("ShouldPreventAppExit", "GetTmpDefaultItem", "SetTmpDefaultItem");
		tweaks.Class("wxImage").Ignore("Destroy", "RemoveHandler");
		tweaks.Class("wxBitmap").Ignore("RemoveHandler");
		tweaks.Class("wxBitmapToggleButton").Ignore("GetValue", "SetValue");
		foreach (string positioned in (string[])["wxMouseEvent", "wxKeyEvent", "wxSetCursorEvent"]) tweaks.Class(positioned).Ignore("GetX", "GetY");
		tweaks.Class("wxScrolledWindow").Ignore("GetVirtualSize");
		tweaks.Class("wxDropFilesEvent").Ignore("GetNumberOfFiles");
		tweaks.Class("wxListBox").Ignore("InsertItems");
		tweaks.Class("wxRadioBox").Ignore("Select");
		foreach (string items in (string[])["wxChoice", "wxComboBox", "wxControlWithItems", "wxListBox"]) tweaks.Class(items).Ignore("Select");
		tweaks.Class("wxSearchCtrl").Ignore("GetDescriptiveText", "SetDescriptiveText");
		tweaks.Class("wxListEvent").Ignore("GetLabel");
		tweaks.Class("wxPen").Ignore("IsNonTransparent");
		tweaks.Class("wxBrush").Ignore("IsNonTransparent");
		tweaks.Class("wxControl").IgnoreOverload("GetLabelText", "label", "const wxString &");
		foreach (string topLevel in (string[])["wxTopLevelWindow", "wxDialog"]) tweaks.Class(topLevel).Ignore("SetIcons");
		tweaks.Class("wxWindow").Ignore("GetMinWidth", "GetMaxWidth", "GetMinHeight", "GetMaxHeight", "HasExtraStyle");
		tweaks.Class("wxStaticBox").Ignore("Enable");
		// These cut the text by character, where the control's positions count bytes.
		tweaks.Class("wxStyledTextCtrl").Ignore("GetStringSelection", "GetRange").Property("SelectedText", "GetSelectedText").Rename("GetTextRange", "GetRange").ParameterRange("GetTextRange", "startPos", "endPos").Summary("GetTextRange", "Returns the text in a range, such as 5..10, whose end isn't included.");
		tweaks.ExcludeEnumMembers("wxSystemColour", "wxSYS_COLOUR_BTNHILIGHT", "wxSYS_COLOUR_3DHILIGHT");
		tweaks.ExcludeEnumMembers("wxKeyModifier", "wxMOD_CMD", "wxMOD_WIN", "wxMOD_ALL");
		tweaks.ExcludeEnumMembers("wxBrushStyle", "wxBRUSHSTYLE_FIRST_HATCH", "wxBRUSHSTYLE_LAST_HATCH");
		tweaks.ExcludeEnumMembers("wxPenStyle", "wxPENSTYLE_FIRST_HATCH", "wxPENSTYLE_LAST_HATCH");
		tweaks.ExcludeEnumMembers("wxFontEncoding", "wxFONTENCODING_MACMIN", "wxFONTENCODING_MACMAX");
		tweaks.Class("wxWindow").IgnoreStyle("wxBORDER_DOUBLE");
		tweaks.Class("wxMessageDialog").IgnoreStyle("wxICON_HAND", "wxICON_EXCLAMATION");
		tweaks.ExcludeEnumMembers("wxBorder", "wxBORDER_DOUBLE");
		tweaks.ExcludeEnumMembers("wxBitmapType", "wxBITMAP_TYPE_RESOURCE");
		tweaks.ExcludeEnumMembers("wxKeyCode", "WXK_COMMAND", "WXK_LAUNCH_APP1", "WXK_LAUNCH_APP2");
		tweaks.ExcludeEnumMembers("wxSystemMetric", "wxSYS_CURSOR_X", "wxSYS_CURSOR_Y");
		foreach (string frame in (string[])["wxFrame", "wxMiniFrame"]) tweaks.Class(frame).IgnoreStyle("wxICONIZE");
		tweaks.Class("wxSplitterWindow").IgnoreStyle("wxSP_3DBORDER");
		tweaks.Class("wxTextCtrl").IgnoreStyle("wxHSCROLL");
		tweaks.AllowEnumAlias("Alignment", "Left", "Top");
		tweaks.AllowEnumAlias("KeyCode", "ControlH", "ControlI", "ControlM");
		tweaks.AllowEnumAlias("SystemColor", "Background", "ThreeDFace", "FrameBackground", "ThreeDShadow", "ThreeDHighlight");
		tweaks.AllowEnumAlias("FontEncoding", "ShiftJis", "Gb2312", "EucKr", "Big5", "Vietnamese", "Johab");
		tweaks.AllowEnumAlias("FileDialogStyle", "Default");
		tweaks.AllowEnumAlias("FileCtrlStyle", "Default");
		tweaks.AllowEnumAlias("ToolBarStyle", "Default");
		tweaks.Class("wxCheckBox").Property("CheckState", "Get3StateValue", "Set3StateValue").Property("IsThreeState", "Is3State").Property("IsThirdStateAllowedForUser", "Is3rdStateAllowedForUser");
		tweaks.Class("wxListCtrl").Property("IsInReportView", "InReportView");
		tweaks.Class("wxIdleEvent").Property("IsMoreRequested", "MoreRequested", "RequestMore");
		tweaks.Class("wxWindow").Property("InheritsBackgroundColor", "InheritsBackgroundColour").Property("InheritsForegroundColor", "InheritsForegroundColour").Property("IsThemeEnabled", "GetThemeEnabled", "SetThemeEnabled");
		tweaks.Class("wxCollapsiblePaneEvent").Property("IsCollapsed", "GetCollapsed");
		tweaks.Class("wxButton").Property("IsAuthenticationNeeded", "GetAuthNeeded", "SetAuthNeeded");
		tweaks.Class("wxFont").Property("IsStrikethrough", "GetStrikethrough", "SetStrikethrough");
		tweaks.Class("wxTopLevelWindow").Property("OsxIsModified", "OSXIsModified", "OSXSetModified");
		tweaks.Class("wxDataViewCtrl").Property("IsMultiColumnSortAllowed", "IsMultiColumnSortAllowed", "AllowMultiColumnSort");
		tweaks.Class("wxDataViewColumn").Internal("IsSortOrderAscending", "SetSortOrder");
		tweaks.Class("wxListCtrl").Internal("GetSortIndicator", "IsAscendingSortIndicator", "ShowSortIndicator", "RemoveSortIndicator", "GetUpdatedAscendingSortIndicator");
		tweaks.NameEnumMember("wxCHK_UNDETERMINED", "Indeterminate");
		tweaks.NameEnumMember("wxSYS_DCLICK_MSEC", "DoubleClickTime");
		tweaks.NameEnumMember("wxSYS_CARET_ON_MSEC", "CaretOnTime");
		tweaks.NameEnumMember("wxSYS_CARET_OFF_MSEC", "CaretOffTime");
		tweaks.NameEnumMember("wxSYS_CARET_TIMEOUT_MSEC", "CaretTimeout");
		tweaks.Class("wxBitmap").Property("HasAlpha", "HasAlpha", "UseAlpha");
		tweaks.Class("wxValidator").Property("IsSilent", "IsSilent", "SuppressBellOnError");
		tweaks.Class("wxRichMessageDialog").Property("DetailedText", "GetDetailedText", "ShowDetailedText");
		tweaks.Class("wxMenuBar").Property("MacCommonMenuBar", "MacGetCommonMenuBar", "MacSetCommonMenuBar").Property("OsxAppleMenu", "OSXGetAppleMenu");
		tweaks.Class("wxUpdateUIEvent").Property("CheckState", "Get3StateValue", "Set3StateValue").Property("IsThreeState", "Is3State").Property("IsChecked", "GetChecked", "Check").Property("IsEnabled", "GetEnabled", "Enable").Property("IsShown", "GetShown", "Show")
			.HidesInherited("IsChecked", "Text");
		tweaks.Class("wxDC").Internal("MinX", "MaxX", "MinY", "MaxY");
		tweaks.Class("wxFlexGridSizer").ParameterEnum("GetFlexibleDirection", "return", "Orientation").ParameterEnum("SetFlexibleDirection", "direction", "Orientation");
		tweaks.Class("wxWindow").ParameterEnum("GetScrollbarSize", "orient", "Orientation").ParameterEnum("EnableTouchEvents", "eventsMask", "TouchEvents");
		tweaks.ConstantEnum("TouchEvents", "wxTOUCH_", isFlags: true);
		tweaks.Class("wxInfoBar").ParameterMilliseconds("GetEffectDuration", "return").ParameterMilliseconds("SetEffectDuration", "duration");
		tweaks.Class("wxTreeListCtrl").ParameterEnum("AppendColumn", "flags", "wxDataViewColumnFlags");
		tweaks.Class("wxRichMessageDialog").ParameterEnum("GetFooterIcon", "return", "MessageIcon").ParameterEnum("SetFooterIcon", "icon", "MessageIcon");
		tweaks.Class("wxWebView").IntIndexes();
		foreach (string dialog in (string[])["wxMessageDialog", "wxRichMessageDialog"]) tweaks.Class(dialog).Property("Style", "GetMessageDialogStyle").HidesInherited("Style");
		tweaks.Class("wxSplitterEvent").Internal("GetX", "GetY");
		tweaks.Class("wxGridBagSizer").InternalOverload("wxGridBagSizer", "vgap", "int");
		tweaks.NameEnumMember("wxWRAPSIZER_DEFAULT_FLAGS", "Default");
		tweaks.NameEnumMember("wxPRINTER_NO_ERROR", "None");
		tweaks.NameEnumMember("wxSYS_OEM_FIXED_FONT", "OemFixed");
		tweaks.NameEnumMember("wxSYS_ANSI_FIXED_FONT", "AnsiFixed");
		tweaks.NameEnumMember("wxSYS_ANSI_VAR_FONT", "AnsiVariable");
		tweaks.NameEnumMember("wxSYS_SYSTEM_FONT", "System");
		tweaks.NameEnumMember("wxSYS_DEVICE_DEFAULT_FONT", "DeviceDefault");
		tweaks.NameEnumMember("wxSYS_DEFAULT_GUI_FONT", "DefaultGui");
		tweaks.Enum("wxWebViewNavigationActionFlags", "WebViewNavigationAction");
		tweaks.Enum("wxWebViewReloadFlags", "WebViewReload");
		foreach (string text in (string[])["wxTextCtrl", "wxSearchCtrl"]) tweaks.Class(text).Property("SelectedText", "GetStringSelection");
		tweaks.Class("wxListEvent").Property("Position", "GetPoint");
		tweaks.Class("wxTreeEvent").Property("Position", "GetPoint");
		tweaks.Class("wxSpinEvent").Ignore("GetPosition");
		tweaks.Class("wxListItem").Property("Index", "GetId", "SetId").Property("Alignment", "GetAlign", "SetAlign");
		tweaks.Class("wxFileCtrlEvent").Property("FileName", "GetFile").Property("FileNames", "GetFiles");
		tweaks.Class("wxTextCtrl").Property("LineCount", "GetNumberOfLines");
		tweaks.Class("wxStyledTextCtrl").Property("LineCount", "GetNumberOfLines");
		tweaks.Class("wxRadioBox").Rename("Enable", "EnableItem").Rename("Show", "ShowItem");
		tweaks.Class("wxTreeCtrl").IgnoreEvent("EVT_TREE_GET_INFO", "EVT_TREE_SET_INFO").Rename("Delete", "DeleteItem").Internal("GetFocusedItem", "SetFocusedItem", "ClearFocusedItem");
		tweaks.Class("wxTreeListCtrl").Rename("Select", "SelectItem").Rename("Unselect", "UnselectItem");
		tweaks.Class("wxMouseEvent").Rename("ButtonDClick", "ButtonDoubleClick");
		foreach (string member in (string[])["AddFieldControl", "GetFieldRect", "GetStatusText", "SetStatusText"]) tweaks.Class("wxStatusBar").ParameterName(member, "i", "field");
		foreach (string member in (string[])["GetStatusStyle", "GetStatusWidth"]) tweaks.Class("wxStatusBar").ParameterName(member, "n", "field");
		foreach (string member in (string[])["PushStatusText", "PopStatusText", "SetStatusText"]) tweaks.Class("wxFrame").ParameterName(member, "number", "field");
		tweaks.Class("wxFrame").ParameterName("CreateStatusBar", "number", "fieldCount");
		tweaks.Class("wxListView").ParameterName("Select", "on", "select");
		foreach (string member in (string[])["AppendContainer", "InsertContainer", "PrependContainer"]) tweaks.Class("wxDataViewTreeCtrl").ParameterName(member, "expanded", "expandedIcon").NullForNegative(member, "icon").NullForNegative(member, "expanded");
		foreach (string member in (string[])["AppendItem", "InsertItem", "PrependItem"]) tweaks.Class("wxDataViewTreeCtrl").NullForNegative(member, "icon");
		foreach (string member in (string[])["Show", "GetItemHelpText", "SetItemHelpText", "SetItemToolTip"]) tweaks.Class("wxRadioBox").ParameterName(member, "item", "index");
		tweaks.Class("wxFileDialog").ParameterName("AddShortcut", "flags", "placement");
		tweaks.EnumMember("FileDialogShortcut", "Default", 0, "Where the platform puts it, which is after the others", "0, which wxWidgets takes as wxFD_SHORTCUT_BOTTOM");
		tweaks.Class("wxScrolledWindow").Internal("SetScrollbars");
		tweaks.Class("wxFont").ParameterName("Scaled", "x", "factor");
		tweaks.Class("wxBitmapComboBox").OptionalItems();
		tweaks.Class("wxNumberEntryDialog").IntIndexes();
		tweaks.Class("wxCollapsiblePane").Property("IsCollapsed", "IsCollapsed", "Collapse");
		tweaks.Class("wxListCtrl").Property("HasCheckBoxes", "HasCheckBoxes", "EnableCheckBoxes");
		tweaks.Class("wxSearchCtrl").Property("IsSearchButtonVisible", "IsSearchButtonVisible", "ShowSearchButton").Property("IsCancelButtonVisible", "IsCancelButtonVisible", "ShowCancelButton");
		foreach (string setting in (string[])["AutoHide", "CancelAtStart", "ChooseSingle", "DropRestOfWord", "IgnoreCase", "MaxHeight", "MaxWidth", "Multi", "Order", "Separator", "TypeSeparator"]) {
			tweaks.Class("wxStyledTextCtrl").Property($"AutoComp{setting}", $"AutoCompGet{setting}", $"AutoCompSet{setting}");
		}
		tweaks.Class("wxStyledTextCtrl")
			.Property("AutoCompCaseInsensitiveBehavior", "AutoCompGetCaseInsensitiveBehaviour", "AutoCompSetCaseInsensitiveBehaviour")
			.Property("AutoCompCurrent", "AutoCompGetCurrent")
			.Property("AutoCompCurrentText", "AutoCompGetCurrentText")
			.Property("CallTipPosAtStart", "CallTipPosAtStart", "CallTipSetPosAtStart")
			.Property("IsAutoCompActive", "AutoCompActive")
			.Property("IsCallTipActive", "CallTipActive")
			.Property("IsSelectionRectangle", "SelectionIsRectangle");
		tweaks.Class("wxSplitterWindow").Internal("GetSashPosition", "SetSashPosition");
		tweaks.Class("wxBookCtrlBase").Internal("GetSelection", "SetSelection", "ChangeSelection", "GetPageCount", "GetPage");
		// IndexedList gives these by index as lists.
		tweaks.Class("wxDataViewCtrl").Internal("GetColumnCount", "GetColumn").Ignore("GetColumnPosition");
		tweaks.Class("wxListCtrl").Internal("GetColumnCount");
		tweaks.Class("wxListView").Ignore("GetFirstSelected", "GetNextSelected");
		tweaks.Class("wxMenuBar").Internal("GetMenuCount", "GetMenu");
		tweaks.Class("wxInfoBar").Internal("GetButtonCount", "GetButtonId");
		tweaks.Class("wxColourData").Internal("GetCustomColour", "SetCustomColour");
		tweaks.Class("wxNotebook").Ignore("GetSelection", "SetSelection", "ChangeSelection");
		tweaks.Class("wxTreebook").Ignore("GetSelection");
		tweaks.Class("wxImage").Internal("GetMaskRed", "GetMaskGreen", "GetMaskBlue", "SetMaskColour", "HasMask", "SetMask");
		tweaks.Class("wxWindow").Internal("GetToolTipText", "UnsetToolTip");
		tweaks.Class("wxImage").Internal("GetRed", "GetGreen", "GetBlue", "GetAlpha", "SetAlpha", "SetRGB", "IsTransparent", "Replace", "ConvertToMono", "SetMaskFromImage", "Resize", "Size")
			.InternalOverload("ConvertAlphaToMask", "mr", "unsigned char");
		tweaks.Class("wxBitmap").Ignore("Create", "CreateScaled").Internal("CreateWithDIPSize", "CreateWithLogicalSize");
		tweaks.Class("wxImage").Ignore("Create");
		tweaks.Class("wxListCtrl").Internal("GetItem", "GetColumn");
		tweaks.Class("wxDialog").Internal("ShowModal", "ShowWindowModal");
		foreach (string dialog in (string[])["wxColourDialog", "wxDirDialog", "wxFileDialog", "wxFontDialog", "wxMessageDialog", "wxMultiChoiceDialog", "wxRichMessageDialog", "wxSingleChoiceDialog", "wxTextEntryDialog"]) tweaks.Class(dialog).Ignore("ShowModal");
		tweaks.Class("wxWindow").Internal("Destroy");
		tweaks.Class("wxDC").Internal("GetDeviceOrigin", "SetDeviceOrigin", "GetLogicalOrigin", "SetLogicalOrigin");
		tweaks.Class("wxMemoryDC").Property("SelectedBitmap", "GetSelectedBitmap", "SelectObject");
		tweaks.Class("wxListView").Property("FocusedItem", "GetFocusedItem", "Focus");
		tweaks.Class("wxWindow").Property("IsInputMethodEnabled", "IsInputMethodEnabled", "EnableInputMethod");
		tweaks.Class("wxInfoBar").Internal("GetShowEffect", "GetHideEffect", "SetShowHideEffects");
	}

	private static void Repeats(Binding.Tweaks tweaks) {
		foreach (string held in (string[])["wxKeyEvent", "wxMouseEvent"]) tweaks.Class(held).Ignore("AltDown", "ControlDown", "MetaDown", "ShiftDown", "CmdDown");
		foreach (string convert in (string[])["FromDIP", "ToDIP", "FromPhys", "ToPhys"]) tweaks.Class("wxWindow").IgnoreOverload(convert, "w", "const wxWindow *");
		tweaks.Class("wxDialog").Ignore("SetIcon");
		tweaks.Class("wxStaticText").Ignore("SetLabel");
		tweaks.Class("wxTopLevelWindow").Ignore("SetMinSize", "SetMaxSize");
		tweaks.Class("wxInfoBar").Ignore("SetFont");
		tweaks.Class("wxListCtrl").Ignore("SetBackgroundColour");
		tweaks.Class("wxAnyButton").IgnoreOverload("SetBitmapMargins", "x", "wxCoord");
		tweaks.Class("wxToolBar").IgnoreOverload("SetMargins", "x", "int");
		tweaks.Class("wxControl").IgnoreOverload("GetSizeFromTextSize", "xlen", "int");
		tweaks.Class("wxTopLevelWindow").IgnoreOverload("SetSizeHints", "minW", "int");
		tweaks.Class("wxWindow").IgnoreOverload("SetSizeHints", "minW", "int").IgnoreOverload("SetClientSize", "rect", "const wxRect &")
			.Internal("GetRect").InternalOverload("SetSize", "rect", "const wxRect &");
		tweaks.Class("wxDC")
			.IgnoreOverload("DeviceToLogicalRel", "x", "int")
			.IgnoreOverload("LogicalToDeviceRel", "x", "int")
			.IgnoreOverload("DrawArc", "xStart", "wxCoord")
			.Internal("Blit", "StretchBlit", "CalcBoundingBox", "DrawSpline");
		tweaks.Class("wxImage").Internal("Paste");
		// Loading and saving are hand-written, to throw what wxWidgets logs, and so that a format without a handler leaves the file alone.
		tweaks.Class("wxBitmap").InternalEmptyConstructor().InternalOverload("wxBitmap", "name", "const wxString &").Internal("LoadFile", "SaveFile");
		tweaks.Class("wxBitmap").Internal("CopyFromIcon", "MakeDisabled", "Rescale");
		tweaks.Class("wxImage").InternalEmptyConstructor().InternalOverload("wxImage", "name", "const wxString &").Internal("LoadFile", "SaveFile").Summary("GetType", "The format the image was loaded from, or last saved in.");
		tweaks.Class("wxIcon").InternalEmptyConstructor().InternalOverload("wxIcon", "name", "const wxString &").Internal("LoadFile", "CopyFromBitmap");
		tweaks.Class("wxCursor").InternalEmptyConstructor().InternalOverload("wxCursor", "hotSpotX", "int").InternalOverload("wxCursor", "name", "const wxString &");
		tweaks.Class("wxPrintout").Internal("SetLogicalOrigin", "OffsetLogicalOrigin");
		tweaks.Class("wxStyledTextCtrl").Internal("CharPositionFromPoint", "CharPositionFromPointClose", "PositionFromPointClose");
		tweaks.Class("wxToolBar").Internal("FindToolForPosition");
		tweaks.Class("wxWindow").Internal("WarpPointer");
		tweaks.Class("wxBrush").IgnoreOverload("SetColour", "red", "unsigned char");
		tweaks.Class("wxPen").IgnoreOverload("SetColour", "red", "unsigned char");
		tweaks.Class("wxColourPickerCtrl").IgnoreOverload("SetColour", "colname", "const wxString &");
		foreach (string entry in (string[])["wxTextCtrl", "wxComboBox", "wxSearchCtrl", "wxStyledTextCtrl"]) tweaks.Class(entry).InternalOverload("GetSelection", "from", "long *");
		tweaks.Class("wxStyledTextCtrl").Ignore("GetModify", "GetLine", "LineLength", "GetLineCount", "GetReadOnly", "SetReadOnly").Rename("Clear", "DeleteSelection");
	}
}
