namespace WxKit.Generator.Tweaks;

// The controls most applications use, pickers, validators, toolbars, and dates.
internal static class Controls {
	public static void Apply(Binding.Tweaks tweaks) {
		tweaks.Class("wxButton", button => button.Event("EVT_BUTTON", "Click"));
		tweaks.Class("wxStaticText");
		// Spell checking needs gspell on Linux, which WxKit leaves out for now, so there it does nothing.
		tweaks.Class("wxTextCtrl", text => text.Event("EVT_TEXT", "TextChanged").Guard("wxUSE_SPELLCHECK", "EnableProofCheck"));
		// A file's type is plain text, RTF, which only macOS reads and writes, or either by its extension.
		tweaks.Enum("wxTextCtrlFileType", "TextFileType");
		tweaks.Class("wxTextCtrl").ParameterEnum("LoadFile", "fileType", "wxTextCtrlFileType").ParameterEnum("SaveFile", "fileType", "wxTextCtrlFileType");
		// The margins left of the text and above it are a Size, as a tool bar's and a button's
		// bitmap's are, where wxWidgets takes a wxPoint. They are written by hand in Points.cs.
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
		// A link's address is a Uri, as WebView.Source is, and null for none. HyperlinkCtrl.cs has
		// the constructors, which take the address as a Uri or as text, and the label as the
		// address when there is none on every port, through the shim's wxk_HyperlinkCtrl_Create.
		tweaks.Class("wxHyperlinkCtrl").Ignore("wxHyperlinkCtrl").ParameterUri("GetURL", "return").ParameterUri("SetURL", "url");
		tweaks.Class("wxHyperlinkEvent").ParameterUri("GetURL", "return");
		// An item's data is an object, which the control deletes with the item. Detaching it would
		// leave no one to free it.
		foreach (string container in (string[])["wxControlWithItems", "wxChoice", "wxComboBox", "wxListBox"]) tweaks.Class(container).Ignore("DetachClientObject");
		// The object kept with an item is its item data everywhere, as a tree's is, where wxWidgets
		// calls it client data here and a client object there. Which kind a control keeps is its own affair.
		foreach (string container in (string[])["wxControlWithItems", "wxChoice", "wxComboBox", "wxListBox"]) {
			tweaks.Class(container)
				.Rename("GetClientObject", "GetItemData")
				.Rename("SetClientObject", "SetItemData")
				.ParameterName("Append", "clientData", "data")
				.ParameterName("Insert", "clientData", "data")
				.Ignore("HasClientData", "HasClientObjectData", "HasClientUntypedData");
		}
		tweaks.Class("wxBitmapComboBox").ParameterName("Append", "clientData", "data").ParameterName("Insert", "clientData", "data");
		// Each has one constructor, whose list of items can be left out, and filled later.
		foreach (string items in (string[])["wxChoice", "wxComboBox", "wxListBox", "wxCheckListBox"]) tweaks.Class(items).OptionalItems();
		// A radio box's items are given when it is made, since none can be added after, and one
		// without items fails wxWidgets' check of its rows or columns, so it has only the constructor
		// that takes them.
		tweaks.Class("wxRadioBox").IgnoreOverload("wxRadioBox", "n", "int");
		// Null removes the search control's menu. Its documentation lists only its search events, but
		// every port sends a text event as it's typed in, as a text control does, which filtering as the
		// user types needs.
		tweaks.Class("wxSearchCtrl", search => search
			.NullableParameter("SetMenu", "menu")
			.AddEvent("EVT_TEXT", "wxEVT_TEXT", "wxCommandEvent", "TextChanged"));
		// A check box, a radio button, and a toggle button say whether they are checked, as WPF's do.
		tweaks.Class("wxCheckBox").Ignore("IsChecked").Property("IsChecked", "GetValue", "SetValue");
		tweaks.Class("wxRadioButton").Property("IsChecked", "GetValue", "SetValue");
		tweaks.Class("wxToggleButton").Property("IsChecked", "GetValue", "SetValue");
		// IsEmpty is ambiguous on purpose, between the list and the text. IsListEmpty and IsTextEmpty say which.
		tweaks.Class("wxComboBox").Event("EVT_TEXT", "TextChanged").Ignore("IsEmpty");
		// A combo box with bitmaps has its text event from the combo box it is.
		tweaks.Class("wxBitmapComboBox").IgnoreEvent("EVT_TEXT");
		tweaks.Class("wxSlider").Rename("GetSelStart", "SelectionStart").Rename("GetSelEnd", "SelectionEnd").Rename("ClearSel", "ClearSelection");
		// A range's ends are min and max, as NumberEntryDialog's and SpinButton's are.
		tweaks.Class("wxSlider").ParameterName("wxSlider", "minValue", "min").ParameterName("wxSlider", "maxValue", "max").ParameterName("SetRange", "minValue", "min").ParameterName("SetRange", "maxValue", "max");
		foreach (string spin in (string[])["wxSpinCtrl", "wxSpinCtrlDouble"]) {
			// A spin control's text is TextValue, which can be set, beside its number, Value. Its
			// constructor, written by hand in SpinControls.cs, takes the number only, since
			// wxWidgets' text, when given, takes the place of the number, and the range's ends are
			// min and max. Min and Max can be set, as a slider's can.
			tweaks.Class(spin)
				.Internal(spin, "GetMin", "GetMax")
				.Property("TextValue", "GetTextValue", "SetValue")
				.ParameterName("SetRange", "minVal", "min")
				.ParameterName("SetRange", "maxVal", "max");
		}
		tweaks.Class("wxSpinButton").Internal("GetMin", "GetMax");
		tweaks.Class("wxSplitterWindow").ParameterEnum("SetSplitMode", "mode", "SplitMode");
		tweaks.ConstantEnumOf("StatusBarFieldStyle", isFlags: false, "wxSB_NORMAL", "wxSB_FLAT", "wxSB_RAISED", "wxSB_SUNKEN");
		// A getter that can fail returns whether it could, and its result through out, as .NET's Try
		// methods do, and is named as they are.
		tweaks.Class("wxStatusBar", bar => bar
			.ParameterName("SetStatusWidths", "widths_field", "widths")
			.ParameterEnum("GetStatusStyle", "return", "StatusBarFieldStyle")
			// It takes a list of the styles, where an enum only goes on one number, so it's written by hand.
			.Internal("SetStatusStyles")
			.Rename("GetFieldRect", "TryGetFieldRect"));
		// Pickers: a button, and optionally a text box, that choose a color, a file, a folder, or a
		// font. Events are only received, so the events' values are only read.
		// CreateBase is for a picker's own Create.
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
		// A bitmap button raises its base's Click. CreateCloseButton is the second step of a two-step creation.
		tweaks.Class("wxBitmapButton", button => button.Event("EVT_BUTTON", "Click").Ignore("CreateCloseButton"));
		tweaks.Class("wxStaticBitmap", bitmap => bitmap.ParameterName("wxStaticBitmap", "label", "bitmap"));
		tweaks.Class("wxTreebook", book => book.ParameterName("AddSubPage", "bSelect", "select").ParameterName("InsertSubPage", "bSelect", "select"));
		tweaks.Class("wxInfoBar", bar => bar
			.ParameterName("AddButton", "btnid", "buttonId")
			.ParameterName("HasButtonId", "btnid", "buttonId")
			.ParameterName("RemoveButton", "btnid", "buttonId")
			.ParameterName("ShowMessage", "msg", "message")
			.ParameterName("ShowMessage", "flags", "icon")
			.ParameterEnum("ShowMessage", "flags", "MessageIcon")
			// Its timeout is whole seconds, or a value that means the system's, which a TimeSpan? in
			// InfoBar.cs gives.
			.ParameterName("ShowMessageFor", "msg", "message")
			.ParameterName("ShowMessageFor", "flags", "icon")
			.ParameterEnum("ShowMessageFor", "flags", "MessageIcon")
			.Internal("ShowMessageFor"));
		tweaks.Enum("wxInfoBar::ShowButton", "InfoBarCloseButton");
		// wxOSX has no static box with a window as its label.
		tweaks.Class("wxStaticBox").GuardOverload("defined(wxHAS_WINDOW_LABEL_IN_STATIC_BOX)", "wxStaticBox", "label", "wxWindow *");
		// Validators, which WxKit creates and windows copy. Custom ones are hand-written, in CustomValidator.
		tweaks.Class("wxValidator", validator => validator.Owned().NoConstructors().Ignore("SetWindow", "Clone"));
		tweaks.Class("wxTextValidator", validator => validator
			.Owned()
			.Ignore("Clone", "OnChar")
			// It returns what is wrong with the text, or nothing, rather than whether it is valid.
			.Rename("IsValid", "GetError")
			.ParameterEnum("wxTextValidator", "style", "wxTextValidatorStyle")
			.ParameterEnum("SetStyle", "style", "wxTextValidatorStyle")
			.ParameterEnum("GetStyle", "return", "wxTextValidatorStyle"));
		// Toolbars and their tools. A tool is only made by adding it, so the members that make or remove
		// a tool nobody owns are left out. Deleting tools is written by hand, since the toolbar marks
		// their objects destroyed. A tool's setters only change what the tool records, not what the
		// toolbar shows, so its state is written by hand, through the toolbar's members that take its
		// id, which are left to it.
		// EVT_MENU is EVT_TOOL, which ToolClicked is, and a Menu event would hide the Menu class.
		tweaks.Class("wxToolBar", toolBar => toolBar
			.IgnoreEvent("EVT_MENU")
			// The toolbar calls these itself when a tool is clicked or the mouse reaches one.
			.Ignore("OnLeftClick", "OnMouseEnter")
			.Internal("DeleteTool", "DeleteToolByPos", "ClearTools")
			.Internal("GetToolEnabled", "EnableTool", "GetToolState", "ToggleTool", "GetToolShortHelp", "SetToolShortHelp", "GetToolLongHelp", "SetToolLongHelp")
			.Ignore("CreateTool", "CreateSeparator", "RemoveTool", "GetToolClientData", "SetToolClientData")
			.Rename("GetToolByPos", "GetToolByPosition")
			.Rename("DeleteToolByPos", "DeleteToolByPosition")
			.Rename("GetToolPos", "GetToolPosition"));
		tweaks.Class("wxToolBarToolBase", tool => tool
			.Named("ToolBarTool")
			.NoConstructors()
			.Only("GetId", "GetControl", "GetKind", "GetLabel", "GetNormalBitmap", "GetDisabledBitmap", "IsButton", "IsControl", "IsSeparator", "IsStretchableSpace", "CanBeToggled"));
		// Dates and times, which are DateTimes in local time. Events are only received, so their
		// dates are only read.
		tweaks.Class("wxDatePickerCtrl", picker => picker
			.ParameterName("wxDatePickerCtrl", "dt", "date")
			.ParameterName("SetRange", "dt1", "earliest")
			.ParameterName("SetRange", "dt2", "latest"));
		// The time is the Value property, a TimeOnly, since the control has no date and is never
		// empty, written by hand in TimePickerCtrl.cs with the constructor that takes it.
		tweaks.Class("wxTimePickerCtrl", picker => picker
			.ParameterName("SetTime", "min", "minute")
			.ParameterName("SetTime", "sec", "second")
			.Ignore("GetTime")
			.Internal("wxTimePickerCtrl", "GetValue", "SetValue", "SetTime"));
		// The headers list the double click as EVT_CALENDAR, which sends wxEVT_CALENDAR_DOUBLECLICKED.
		tweaks.Class("wxCalendarCtrl", calendar => calendar
			// Its colors are properties written by hand, since wxWidgets sets them a pair at a time.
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
		// wxWidgets numbers the days of the week as .NET does, from Sunday, so the day is .NET's.
		tweaks.Class("wxCalendarEvent", e => e.Ignore("SetWeekDay").Property("DayOfWeek", "GetWeekDay").ParameterEnum("GetWeekDay", "return", "DayOfWeek"));
	}
}
