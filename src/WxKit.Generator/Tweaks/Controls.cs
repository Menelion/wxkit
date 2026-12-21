namespace WxKit.Generator.Tweaks;

internal static class Controls {
	public static void Apply(Binding.Tweaks tweaks) {
		tweaks.Class("wxButton", button => button.Event("EVT_BUTTON", "Click"));
		tweaks.Class("wxStaticText");
		// Spell checking needs gspell on Linux, which WxKit leaves out.
		tweaks.Class("wxTextCtrl", text => text.Event("EVT_TEXT", "TextChanged").Ignore("EnableProofCheck", "GetProofCheckOptions").IgnoreEvent("EVT_TEXT_URL"));
		tweaks.Enum("wxTextCtrlFileType", "TextFileType");
		tweaks.Class("wxTextCtrl").Internal("LoadFile", "SaveFile", "PositionToCoords", "HitTest").ParameterEnum("LoadFile", "fileType", "wxTextCtrlFileType").ParameterEnum("SaveFile", "fileType", "wxTextCtrlFileType");
		foreach (string entry in (string[])["wxTextCtrl", "wxComboBox", "wxSearchCtrl", "wxStyledTextCtrl"]) {
			tweaks.Class(entry)
				.Rename("SetSelection", "Select")
				.ParameterRange("SetSelection", "from", "to")
				.ParameterRange("GetRange", "from", "to")
				.ParameterRange("Remove", "from", "to")
				.ParameterRange("Replace", "from", "to")
				.Summary("SetSelection", "Selects a range of the text, such as 5..10, whose end isn't selected, or .. for all of it.")
				.Summary("GetRange", "Returns the text in a range, such as 5..10, whose end isn't included.")
				.Summary("Remove", "Removes the text in a range, such as 5..10, whose end stays.")
				.Summary("Replace", "Replaces the text in a range, such as 5..10, whose end stays.");
		}
		tweaks.Class("wxSpinCtrl")
			.Rename("SetSelection", "Select")
			.ParameterRange("SetSelection", "from", "to", "TextValue.Length")
			.Summary("SetSelection", "Selects a range of the text in the control, such as 0..2, whose end isn't selected, or .. for all of it.");
		foreach (string entry in (string[])["wxTextCtrl", "wxComboBox", "wxSearchCtrl"]) tweaks.Class(entry).Internal("GetMargins").InternalOverload("SetMargins", "pt", "const wxPoint &");
		foreach (string control in (string[])[
			"wxControl", "wxAnyButton", "wxControlWithItems", "wxCheckBox", "wxRadioButton", "wxRadioBox",
			"wxChoice", "wxComboBox", "wxListBox", "wxCheckListBox", "wxSpinCtrl", "wxSpinCtrlDouble",
			"wxSpinButton", "wxSlider", "wxGauge", "wxStaticBox", "wxStaticLine", "wxToggleButton",
			"wxHyperlinkCtrl", "wxScrollBar", "wxCollapsiblePane", "wxSearchCtrl", "wxStatusBar",
			"wxBookCtrlBase", "wxNotebook", "wxSplitterWindow",
			"wxStaticBitmap", "wxBitmapButton", "wxBitmapToggleButton", "wxCommandLinkButton",
			"wxListbook", "wxChoicebook", "wxTreebook", "wxToolbook", "wxSimplebook",
			"wxInfoBar", "wxActivityIndicator", "wxBitmapComboBox", "wxRearrangeList", "wxRearrangeCtrl",
			"wxBannerWindow", "wxMiniFrame", "wxRearrangeDialog",
		]) {
			tweaks.Class(control);
		}
		// Hand-written constructors make the label default to the address on every port.
		tweaks.Class("wxHyperlinkCtrl").Ignore("wxHyperlinkCtrl").ParameterUri("GetURL", "return").ParameterUri("SetURL", "url");
		tweaks.Class("wxHyperlinkEvent").ParameterUri("GetURL", "return");
		// The control deletes an item's data, so a detached one would never be freed.
		foreach (string container in (string[])["wxControlWithItems", "wxChoice", "wxComboBox", "wxListBox"]) tweaks.Class(container).Ignore("DetachClientObject");
		foreach (string container in (string[])["wxControlWithItems", "wxChoice", "wxComboBox", "wxListBox"]) {
			tweaks.Class(container)
				.Rename("GetSelection", "SelectedIndex")
				.Rename("GetStringSelection", "SelectedItem")
				.Rename("GetClientObject", "GetItemData")
				.Rename("SetClientObject", "SetItemData")
				.ParameterName("Append", "clientData", "data")
				.ParameterName("Insert", "clientData", "data")
				.Ignore("HasClientData", "HasClientObjectData", "HasClientUntypedData", "GetCount", "GetString", "SetString", "GetStrings");
		}
		tweaks.Class("wxBitmapComboBox").ParameterName("Append", "clientData", "data").ParameterName("Insert", "clientData", "data");
		foreach (string items in (string[])["wxChoice", "wxComboBox", "wxListBox", "wxCheckListBox"]) tweaks.Class(items).OptionalItems();
		tweaks.Class("wxRadioBox").Ignore("GetCount", "GetString", "GetStrings").Rename("GetSelection", "SelectedIndex").Rename("GetStringSelection", "SelectedItem");
		tweaks.Class("wxListBox").IgnoreOverload("SetFirstItem", "string", "const wxString &").Property("TopItem", "GetTopItem", "SetFirstItem").Rename("GetSelections", "SelectedIndices").Rename("SetStringSelection", "SetSelected");
		tweaks.Class("wxCheckListBox").Rename("GetCheckedItems", "CheckedIndices");
		tweaks.Class("wxSingleChoiceDialog").Rename("GetSelection", "SelectedIndex").Rename("GetStringSelection", "SelectedItem");
		tweaks.Class("wxMultiChoiceDialog").Rename("GetSelections", "SelectedIndices");
		// A radio box without items fails wxWidgets' check of its rows or columns.
		tweaks.Class("wxRadioBox").IgnoreOverload("wxRadioBox", "n", "int");
		tweaks.Class("wxSearchCtrl", search => search
			.NullableParameter("SetMenu", "menu")
			.AddEvent("EVT_TEXT", "wxEVT_TEXT", "wxCommandEvent", "TextChanged"));
		tweaks.Class("wxCheckBox").Ignore("IsChecked").Property("IsChecked", "GetValue", "SetValue");
		tweaks.Class("wxRadioButton").Property("IsChecked", "GetValue", "SetValue");
		tweaks.Class("wxToggleButton").Property("IsChecked", "GetValue", "SetValue");
		// IsEmpty is ambiguous between the list and the text.
		tweaks.Class("wxComboBox").Event("EVT_TEXT", "TextChanged").Ignore("IsEmpty");
		tweaks.Class("wxBitmapComboBox").IgnoreEvent("EVT_TEXT");
		tweaks.Class("wxSlider").Rename("GetSelStart", "SelectionStart").Rename("GetSelEnd", "SelectionEnd").Rename("ClearSel", "ClearSelection");
		tweaks.Class("wxSlider").ParameterName("wxSlider", "minValue", "min").ParameterName("wxSlider", "maxValue", "max").ParameterName("SetRange", "minValue", "min").ParameterName("SetRange", "maxValue", "max");
		foreach (string spin in (string[])["wxSpinCtrl", "wxSpinCtrlDouble"]) {
			// The constructor is hand-written, since wxWidgets' text, when given, replaces the number.
			tweaks.Class(spin)
				.Internal(spin, "GetMin", "GetMax")
				.Property("TextValue", "GetTextValue", "SetValue")
				.ParameterName("SetRange", "minVal", "min")
				.ParameterName("SetRange", "maxVal", "max");
		}
		tweaks.Class("wxSpinButton").Internal("GetMin", "GetMax");
		tweaks.Class("wxSplitterWindow").ParameterEnum("SetSplitMode", "mode", "SplitMode");
		tweaks.ConstantEnumOf("StatusBarFieldStyle", isFlags: false, "wxSB_NORMAL", "wxSB_FLAT", "wxSB_RAISED", "wxSB_SUNKEN");
		tweaks.Class("wxStatusBar", bar => bar
			.ParameterName("SetStatusWidths", "widths_field", "widths")
			.ParameterEnum("GetStatusStyle", "return", "StatusBarFieldStyle")
			.Internal("SetStatusStyles"));
		tweaks.Class("wxPickerBase", picker => picker.Ignore("CreateBase"));
		tweaks.Class("wxColourPickerCtrl", picker => picker
			.StylesPrefixed("CLRP")
			.Event("EVT_COLOURPICKER_CHANGED", "ColorChanged")
			.Event("EVT_COLOURPICKER_CURRENT_CHANGED", "CurrentColorChanged")
			.Event("EVT_COLOURPICKER_DIALOG_CANCELLED", "DialogCanceled"));
		tweaks.Class("wxFilePickerCtrl", picker => picker
			.Event("EVT_FILEPICKER_CHANGED", "PathChanged")
			.ParameterName("SetInitialDirectory", "dir", "directory"));
		tweaks.Class("wxDirPickerCtrl", picker => picker
			.StylesPrefixed("DIRP")
			.Event("EVT_DIRPICKER_CHANGED", "PathChanged")
			.ParameterName("SetInitialDirectory", "dir", "directory"));
		tweaks.Class("wxFontPickerCtrl", picker => picker
			.StylesPrefixed("FNTP")
			.Event("EVT_FONTPICKER_CHANGED", "FontChanged"));
		tweaks.Class("wxColourPickerEvent", e => e.Ignore("SetColour"));
		tweaks.Class("wxFileDirPickerEvent", e => e.Ignore("SetPath"));
		tweaks.Class("wxFontPickerEvent", e => e.Ignore("SetFont"));
		tweaks.Class("wxBitmapButton", button => button.Event("EVT_BUTTON", "Click").Ignore("CreateCloseButton"));
		// The adaptor, which the control deletes, is hand-written, as is naming the buttons, which read as symbols.
		tweaks.Class("wxAddRemoveCtrl").Ignore("SetAdaptor", "SetButtonsToolTips").Summary("wxAddRemoveCtrl", "Creates the control, which has its buttons once SetItemsControl gives it the control that shows the items.");
		tweaks.Class("wxStaticBitmap", bitmap => bitmap.ParameterName("wxStaticBitmap", "label", "bitmap").NullableParameter("wxStaticBitmap", "label"));
		tweaks.Class("wxBookCtrlBase").DiscardResult("AddPage", "DeleteAllPages", "DeletePage", "InsertPage", "RemovePage", "SetPageImage", "SetPageText");
		tweaks.Class("wxTreebook").DiscardResult("AddSubPage", "InsertSubPage", "CollapseNode", "ExpandNode");
		tweaks.Class("wxToolbook").DiscardResult("EnablePage");
		tweaks.Class("wxSimplebook").DiscardResult("ShowNewPage");
		tweaks.Class("wxStatusBar").DiscardResult("AddFieldControl");
		tweaks.Class("wxTreebook", book => book.ParameterName("AddSubPage", "bSelect", "select").ParameterName("InsertSubPage", "bSelect", "select"));
		tweaks.Class("wxInfoBar", bar => bar
			.ParameterName("AddButton", "btnid", "buttonId")
			.ParameterName("HasButtonId", "btnid", "buttonId")
			.ParameterName("RemoveButton", "btnid", "buttonId")
			.ParameterName("ShowMessage", "msg", "message")
			.ParameterName("ShowMessage", "flags", "icon")
			.ParameterEnum("ShowMessage", "flags", "MessageIcon")
			.ParameterName("ShowMessageFor", "msg", "message")
			.ParameterName("ShowMessageFor", "flags", "icon")
			.ParameterEnum("ShowMessageFor", "flags", "MessageIcon")
			.Internal("ShowMessageFor", "ShowCloseButton"));
		tweaks.Enum("wxInfoBar::ShowButton", "InfoBarCloseButton");
		tweaks.Class("wxStaticBox").GuardOverload("defined(wxHAS_WINDOW_LABEL_IN_STATIC_BOX)", "wxStaticBox", "label", "wxWindow *");
		tweaks.Class("wxValidator", validator => validator.Owned().NoConstructors().Ignore("SetWindow", "Clone"));
		tweaks.Class("wxTextValidator", validator => validator
			.Owned()
			.Ignore("Clone", "OnChar")
			.Internal("IsValid")
			.ParameterEnum("wxTextValidator", "style", "wxTextValidatorStyle")
			.ParameterEnum("SetStyle", "style", "wxTextValidatorStyle")
			.ParameterEnum("GetStyle", "return", "wxTextValidatorStyle"));
		// Adding and deleting tools is hand-written, to take the label first and to mark deleted tools' objects destroyed. A tool's own setters don't
		// change what the toolbar shows, so its state goes through the toolbar's members.
		// EVT_MENU repeats EVT_TOOL, and a Menu event would hide the Menu class.
		tweaks.Class("wxToolBar", toolBar => toolBar
			.IgnoreEvent("EVT_MENU", "EVT_TOOL")
			.Ignore("OnLeftClick", "OnMouseEnter")
			.Internal("DeleteTool", "DeleteToolByPos", "ClearTools", "SetDropdownMenu", "InsertTool", "GetToolsCount", "GetToolByPos", "SetToolNormalBitmap", "SetToolDisabledBitmap")
			.Internal("GetToolEnabled", "EnableTool", "GetToolState", "ToggleTool", "GetToolShortHelp", "SetToolShortHelp", "GetToolLongHelp", "SetToolLongHelp")
			.Ignore("CreateTool", "CreateSeparator", "RemoveTool", "GetToolClientData", "SetToolClientData", "AddTool", "AddCheckTool", "AddRadioTool", "GetToolPos"));
		tweaks.EventType("wxEVT_TOOL", "wxCommandEvent");
		tweaks.HandwrittenEvent("wxEVT_TOOL", "wxToolBar", "ToolClicked");
		tweaks.Class("wxToolBarToolBase", tool => tool
			.Named("ToolBarTool")
			.NoConstructors()
			.Only("GetId", "GetControl", "GetKind", "GetLabel", "GetNormalBitmap", "GetDisabledBitmap", "IsButton", "IsControl", "IsSeparator", "IsStretchableSpace", "CanBeToggled", "GetToolBar")
			.Internal("GetToolBar", "GetNormalBitmap", "GetDisabledBitmap"));
		// On macOS it can be a wxButtonToolBar, which isn't a wxToolBar.
		tweaks.Class("wxToolbook").Ignore("GetToolBar");
		tweaks.Class("wxDatePickerCtrl", picker => picker
			.ParameterName("wxDatePickerCtrl", "dt", "date")
			.ParameterName("SetRange", "dt1", "earliest")
			.ParameterName("SetRange", "dt2", "latest"));
		tweaks.Class("wxTimePickerCtrl", picker => picker
			.ParameterName("SetTime", "min", "minute")
			.ParameterName("SetTime", "sec", "second")
			.Ignore("GetTime")
			.Internal("wxTimePickerCtrl", "GetValue", "SetValue", "SetTime"));
		// The headers list the double click as EVT_CALENDAR.
		tweaks.Class("wxCalendarCtrl", calendar => calendar
			.Internal("GetHeaderColourFg", "GetHeaderColourBg", "GetHighlightColourFg", "GetHighlightColourBg", "GetHolidayColourFg", "GetHolidayColourBg", "SetHeaderColours", "SetHighlightColours", "SetHolidayColours")
			.ParameterName("SetDateRange", "lowerdate", "earliest")
			.ParameterName("SetDateRange", "upperdate", "latest")
			.Event("EVT_CALENDAR_SEL_CHANGED", "SelectionChanged")
			.Event("EVT_CALENDAR_PAGE_CHANGED", "PageChanged")
			.Event("EVT_CALENDAR_WEEK_CLICKED", "WeekClicked")
			.Event("EVT_CALENDAR_WEEKDAY_CLICKED", "WeekDayClicked")
			.AddEvent("EVT_CALENDAR", "wxEVT_CALENDAR_DOUBLECLICKED", "wxCalendarEvent", "DateActivated", "A day was double clicked in the calendar, or chosen by pressing Return.")
			.Rename("ResetAttr", "ResetAttributes"));
		tweaks.Class("wxDateEvent", e => e.Ignore("SetDate"));
		// wxWidgets numbers the days of the week from Sunday, as DayOfWeek does.
		tweaks.Class("wxCalendarEvent", e => e.Ignore("SetWeekDay").Property("DayOfWeek", "GetWeekDay").ParameterEnum("GetWeekDay", "return", "DayOfWeek"));
	}
}
