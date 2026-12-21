namespace WxKit.Generator.Tweaks;

internal static class Events {
	public static void Apply(Binding.Tweaks tweaks) {
		// EventArgs would clash with System.EventArgs, its base.
		tweaks.Class("wxEvent", e => e.Named("NativeEventArgs").NoConstructors().Rename("GetSkipped", "IsSkipped").Internal("GetEventObject"));
		// An event doesn't delete the item data it is given.
		tweaks.Class("wxCommandEvent").Ignore("SetClientObject").Property("ItemData", "GetClientObject");
		tweaks.Class("wxCommandEvent").Rename("GetSelection", "SelectedIndex").Rename("GetInt", "Value").Rename("GetString", "Text").Ignore("GetExtraLong");
		tweaks.Class("wxSpinDoubleEvent").HidesInherited("Value");
		tweaks.Class("wxDataViewEvent").HidesInherited("Value");
		tweaks.Class("wxListEvent").HidesInherited("Text");
		tweaks.Class("wxCloseEvent", e => e.Ignore("Veto").Internal("GetVeto").Rename("CanVeto", "CanCancel").Summary("CanVeto", "Whether Cancel can keep the window open, which it can't when the close is forced.").Property("IsLoggingOff", "GetLoggingOff").IgnoreEvent("EVT_QUERY_END_SESSION", "EVT_END_SESSION"));
		tweaks.Class("wxActivateEvent").Property("IsActive", "GetActive");
		tweaks.Class("wxUpdateUIEvent", e => e
			.Property("IsEnabled", "GetEnabled")
			.Property("IsShown", "GetShown")
			.Property("IsCheckedSet", "GetSetChecked")
			.Property("IsEnabledSet", "GetSetEnabled")
			.Property("IsShownSet", "GetSetShown")
			.Property("IsTextSet", "GetSetText"));
		tweaks.Class("wxFont").Property("IsUnderlined", "GetUnderlined", "SetUnderlined");
		tweaks.Class("wxHyperlinkCtrl").Property("IsVisited", "GetVisited", "SetVisited");
		tweaks.Class("wxPrinter").Property("IsAborted", "GetAbort");
		tweaks.Enum("wxKeyCode", "KeyCode");
		tweaks.Enum("wxActivateEvent::Reason", "ActivationReason");
		tweaks.Enum("wxHelpEvent::Origin", "HelpOrigin");
		tweaks.Enum("wxNavigationKeyEvent::wxNavigationKeyEventFlags", "NavigationFlags", isFlags: true, memberPrefix: "Is");
		tweaks.NameEnumMember("WinChange", "WindowChange");
		tweaks.Class("wxNavigationKeyEvent").Property("IsForward", "GetDirection");
		tweaks.Enum("wxKeyModifier", "KeyModifiers", isFlags: true);
		// wxMOD_RAW_CONTROL is 16 only on macOS, and wxMOD_CONTROL elsewhere.
		tweaks.EnumMember("wxKeyModifier", "RawControl", 16, "The Control key of a Mac, where Control is the Command key. Only macOS reports it", "macOS's wxMOD_RAW_CONTROL");
		tweaks.Class("wxKeyEvent").Ignore("RawControlDown");
		tweaks.Class("wxKeyEvent").Rename("DoAllowNextEvent", "AllowNextEvent");
		tweaks.Class("wxMouseEvent").Ignore("RawControlDown");
		tweaks.Class("wxKeyEvent", e => e.ParameterEnum("GetKeyCode", "return", "wxKeyCode").ParameterEnum("GetModifiers", "return", "wxKeyModifier"));
		tweaks.Class("wxMouseEvent", e => e.ParameterEnum("GetModifiers", "return", "wxKeyModifier").ParameterEnum("GetButton", "return", "wxMouseButton").Rename("Button", "IsFromButton"));
		foreach (string scroll in (string[])["wxScrollEvent", "wxScrollWinEvent"]) tweaks.Class(scroll, e => e.ParameterEnum("GetOrientation", "return", "Orientation"));
		tweaks.Class("wxListEvent", e => e.ParameterEnum("GetKeyCode", "return", "wxKeyCode"));
		tweaks.Class("wxTreeEvent", e => e.ParameterEnum("GetKeyCode", "return", "wxKeyCode"));
		tweaks.Enum("wxKeyCategoryFlags", "KeyCategory", isFlags: true);
		tweaks.Class("wxKeyEvent", e => e.ParameterEnum("IsKeyInCategory", "category", "wxKeyCategoryFlags"));
		foreach (string dialog in (string[])["wxMessageDialog", "wxRichMessageDialog"]) tweaks.Class(dialog, value => value.ParameterEnum("GetEffectiveIcon", "return", "MessageIcon"));
		tweaks.ConstantEnum("FontRestriction", "wxFONTRESTRICT_", isFlags: true);
		tweaks.Class("wxFontData", data => data.ParameterEnum("GetRestrictSelection", "return", "FontRestriction").ParameterEnum("RestrictSelection", "flags", "FontRestriction"));
		tweaks.ConstantEnum("FileDialogShortcut", "wxFD_SHORTCUT_");
		tweaks.Class("wxFileDialog", dialog => dialog.ParameterEnum("AddShortcut", "flags", "FileDialogShortcut"));
		// wxWidgets' one image load flag is in an unnamed enum, so ImageLoadFlags is hand-written.
		tweaks.Class("wxImage", image => {
			foreach (string getter in (string[])["GetLoadFlags", "GetDefaultLoadFlags"]) image.ParameterEnum(getter, "return", "ImageLoadFlags");
			foreach (string setter in (string[])["SetLoadFlags", "SetDefaultLoadFlags"]) image.ParameterEnum(setter, "flags", "ImageLoadFlags");
		});
		tweaks.Class("wxWindow", window => {
			foreach (string member in (string[])["CanScroll", "HasScrollbar", "IsScrollbarAlwaysShown"]) window.ParameterEnum(member, "orient", "Orientation");
			foreach (string member in (string[])["GetScrollPos", "GetScrollRange", "GetScrollThumb", "SetScrollPos", "SetScrollbar"]) window.ParameterEnum(member, "orientation", "Orientation");
			window.ParameterEnum("RegisterHotKey", "modifiers", "wxKeyModifier");
			// wxWidgets takes its own key codes here, despite the parameter's name.
			window.ParameterEnum("RegisterHotKey", "virtualKeyCode", "wxKeyCode").ParameterName("RegisterHotKey", "virtualKeyCode", "key");
		});
		foreach (string eventClass in (string[])[
			"wxKeyEvent", "wxSizeEvent", "wxMoveEvent", "wxFocusEvent",
			"wxChildFocusEvent", "wxPaintEvent", "wxShowEvent", "wxIconizeEvent", "wxMaximizeEvent",
			"wxActivateEvent", "wxIdleEvent", "wxUpdateUIEvent", "wxContextMenuEvent", "wxHelpEvent",
			"wxSysColourChangedEvent", "wxDPIChangedEvent", "wxInitDialogEvent", "wxMenuEvent",
			"wxFullScreenEvent", "wxNavigationKeyEvent", "wxTimerEvent", "wxScrollWinEvent", "wxEraseEvent",
			"wxSpinEvent", "wxSpinDoubleEvent", "wxScrollEvent", "wxHyperlinkEvent", "wxBookCtrlEvent",
			"wxSplitterEvent", "wxCollapsiblePaneEvent", "wxDisplayChangedEvent", "wxSysMetricChangedEvent",
			"wxGestureEvent", "wxPanGestureEvent", "wxZoomGestureEvent", "wxRotateGestureEvent",
			"wxTwoFingerTapEvent", "wxLongPressEvent", "wxPressAndTapEvent",
		]) {
			tweaks.Class(eventClass);
		}
		tweaks.Class("wxNotifyEvent").Internal("Veto", "Allow", "IsAllowed").Describe("The base of the events that tell of a change, some of which can be canceled before it happens.");
		// wxBookCtrlEvent keeps the page itself, so its GetSelection, which isn't virtual, isn't wxCommandEvent's.
		tweaks.Class("wxBookCtrlEvent").Rename("GetSelection", "SelectedIndex").HidesInherited("SelectedIndex").Rename("GetOldSelection", "OldSelectedIndex");
		tweaks.Class("wxIconizeEvent").Named("MinimizeEventArgs").Rename("IsIconized", "IsMinimized");
		tweaks.NameEnumMember("wxID_ICONIZE_FRAME", "MinimizeFrame");
		tweaks.NameEnumMember("wxSYS_CAN_ICONIZE_FRAME", "CanMinimizeFrame");
		tweaks.Class("wxSysColourChangedEvent").Named("SystemColorsChangedEventArgs");
		tweaks.Class("wxSysMetricChangedEvent").Named("SystemMetricChangedEventArgs");
		tweaks.Enum("wxSysMetric", "ChangedSystemMetric");
		// Only wxEVT_POWER_SUSPENDING can be vetoed, and no system WxKit runs on sends it.
		tweaks.Class("wxPowerEvent", e => e.Ignore("Veto", "IsVetoed").IgnoreEvent("EVT_POWER_SUSPENDING", "EVT_POWER_SUSPEND_CANCEL"));
		tweaks.Class("wxSizeEvent").HandlerSets("SetRect");
		tweaks.Class("wxDropFilesEvent", e => e.Ignore("GetFiles"));
		tweaks.EventType("wxEVT_MENU", "wxCommandEvent");
		tweaks.EventType("wxEVT_TIMER", "wxTimerEvent");
		tweaks.HandwrittenEvent("wxEVT_MENU", "wxMenuItem", "Click");
		tweaks.HandwrittenEvent("wxEVT_TIMER", "wxTimer", "Tick");
		// No class's event table lists it, and Window raises it only for itself, though it propagates as a command event.
		tweaks.EventType("wxEVT_DESTROY", "wxCommandEvent");
		tweaks.HandwrittenEvent("wxEVT_DESTROY", "wxWindow", "Destroying");
		tweaks.Class("wxTextUrlEvent").Ignore("GetMouseEvent", "GetURLStart", "GetURLEnd").Describe("Gives the link a mouse event was over in a text control.");
		tweaks.EventType("wxEVT_TEXT_URL", "wxTextUrlEvent");
		tweaks.HandwrittenEvent("wxEVT_TEXT_URL", "wxTextCtrl", "Url");
		tweaks.Class("wxTimerEvent", e => e.ParameterMilliseconds("GetInterval", "return"));
		tweaks.Class("wxUpdateUIEvent", e => e.ParameterMilliseconds("GetUpdateInterval", "return").ParameterMilliseconds("SetUpdateInterval", "updateInterval"));
		tweaks.Class("wxWindow", window => window.ParameterMilliseconds("ShowWithEffect", "timeout").ParameterMilliseconds("HideWithEffect", "timeout"));
		tweaks.Class("wxSimplebook", book => book.ParameterMilliseconds("SetEffectTimeout", "timeout").ParameterMilliseconds("SetEffectsTimeouts", "showTimeout").ParameterMilliseconds("SetEffectsTimeouts", "hideTimeout"));
		// The headers list it as a command event, but it's sent as a wxContextMenuEvent.
		tweaks.EventType("wxEVT_CONTEXT_MENU", "wxContextMenuEvent");
		tweaks.Class("wxSetCursorEvent");
		tweaks.EventType("wxEVT_SET_CURSOR", "wxSetCursorEvent");
		tweaks.Class("wxWindow").Event("EVT_SET_CURSOR", "CursorRequested");
		tweaks.Class("wxSetCursorEvent").HandlerSets("SetCursor");
		tweaks.Class("wxSplitterEvent").HandlerSets("SetSashPosition");
		tweaks.Class("wxTreeEvent").HandlerSets("SetToolTip");
		tweaks.Class("wxUpdateUIEvent").HandlerSets("SetText", "Set3StateValue");
		tweaks.Class("wxDataViewEvent").HandlerSets("SetDataObject", "SetDataFormat", "SetDragFlags", "SetDropEffect");
		tweaks.Class("wxStyledTextEvent").HandlerSets("SetDragText", "SetDragFlags", "SetDragResult");
		tweaks.EventType("wxEVT_DIRCTRL_SELECTIONCHANGED", "wxTreeEvent");
		tweaks.EventType("wxEVT_DIRCTRL_FILEACTIVATED", "wxTreeEvent");
		// The headers give the color dialog's event the color picker's class, which it is not.
		tweaks.EventType("wxEVT_COLOUR_CHANGED", "wxColourDialogEvent");
	}
}
