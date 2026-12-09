namespace WxKit.Generator.Tweaks;

// The events windows send, and the keys and modifiers they name. A control's own events are with
// the control.
internal static class Events {
	public static void Apply(Binding.Tweaks tweaks) {
		// Every event class is named XxxEventArgs, but wxEvent's EventArgs would be System.EventArgs's
		// name, which it derives from. It is the arguments of an event wxWidgets sends, which only last
		// while the handlers run, apart from the EventArgs WxKit makes itself, such as DropEventArgs.
		tweaks.Class("wxEvent", e => e.Named("NativeEventArgs").NoConstructors().Rename("GetSkipped", "IsSkipped"));
		// An event does not delete the item data it is given, so only the item's data comes out.
		tweaks.Class("wxCommandEvent").Ignore("SetClientObject").Property("ItemData", "GetClientObject");
		// A command's number and text are named for what they are, not their types: the number is a
		// slider's value, an item's index, or whether something is checked. The extra long only
		// repeats what IsSelection, IsChecked, or a scroll event's Orientation give.
		tweaks.Class("wxCommandEvent").Rename("GetInt", "Value").Rename("GetString", "Text").Ignore("GetExtraLong");
		// Events whose own Value or Text is another's than the command's.
		tweaks.Class("wxSpinDoubleEvent").HidesInherited("Value");
		tweaks.Class("wxDataViewEvent").HidesInherited("Value");
		tweaks.Class("wxListEvent").HidesInherited("Text");
		// Veto is written by hand, since it refuses when the close cannot be vetoed.
		tweaks.Class("wxCloseEvent", e => e.Ignore("Veto").Rename("GetVeto", "IsVetoed").Property("IsLoggingOff", "GetLoggingOff"));
		// Booleans are named as IsChecked is, and whether a handler set a state as IsCheckedSet is,
		// rather than as SetChecked, which reads as a command.
		tweaks.Class("wxActivateEvent").Property("IsActive", "GetActive");
		// An update event's Checked keeps its name, since IsChecked is its base's, which says
		// whether the control that sent a command is checked.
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
		// The keys a key event names, which a letter's or digit's code is the character of, as 'A' is.
		tweaks.Enum("wxKeyCode", "KeyCode");
		// Enums an event class nests, whose names say nothing outside it.
		tweaks.Enum("wxActivateEvent::Reason", "ActivationReason");
		tweaks.Enum("wxHelpEvent::Origin", "HelpOrigin");
		// Which way, and how, the focus moves, as Tab and Shift+Tab move it.
		tweaks.Enum("wxNavigationKeyEvent::wxNavigationKeyEventFlags", "NavigationFlags", isFlags: true, memberPrefix: "Is");
		tweaks.NameEnumMember("WinChange", "WindowChange");
		// Whether the focus moves forward, a bool, which a Direction property would read as the enum.
		tweaks.Class("wxNavigationKeyEvent").Property("IsForward", "GetDirection");
		tweaks.Enum("wxKeyModifier", "KeyModifiers", isFlags: true);
		// wxMOD_RAW_CONTROL is 16 on macOS, where it is the Control key and wxMOD_CONTROL is Command,
		// and wxMOD_CONTROL itself elsewhere, so no other platform reports 16. With it in Modifiers,
		// RawControlDown says nothing more.
		tweaks.EnumMember("wxKeyModifier", "RawControl", 16, "The Control key of a Mac, where Control is the Command key. Only macOS reports it", "macOS's wxMOD_RAW_CONTROL");
		tweaks.Class("wxKeyEvent").Ignore("RawControlDown");
		// Lets the next event through, which wxWidgets names as if it did it.
		tweaks.Class("wxKeyEvent").Rename("DoAllowNextEvent", "AllowNextEvent");
		tweaks.Class("wxMouseEvent").Ignore("RawControlDown");
		tweaks.Class("wxKeyEvent", e => e.ParameterEnum("GetKeyCode", "return", "wxKeyCode").ParameterEnum("GetModifiers", "return", "wxKeyModifier"));
		// Button(button) asks whether the event came from that button. GetButton is the Button
		// property, and IsButton is taken too.
		tweaks.Class("wxMouseEvent", e => e.ParameterEnum("GetModifiers", "return", "wxKeyModifier").ParameterEnum("GetButton", "return", "wxMouseButton").Rename("Button", "IsFromButton"));
		// Numbers wxWidgets documents as one of an enum's values are that enum.
		foreach (string scroll in (string[])["wxScrollEvent", "wxScrollWinEvent"]) tweaks.Class(scroll, e => e.ParameterEnum("GetOrientation", "return", "Orientation").ParameterEnum("SetOrientation", "orient", "Orientation"));
		tweaks.Class("wxListEvent", e => e.ParameterEnum("GetKeyCode", "return", "wxKeyCode").ParameterEnum("SetKeyCode", "code", "wxKeyCode"));
		tweaks.Class("wxTreeEvent", e => e.ParameterEnum("GetKeyCode", "return", "wxKeyCode"));
		tweaks.Enum("wxKeyCategoryFlags", "KeyCategory", isFlags: true);
		tweaks.Class("wxKeyEvent", e => e.ParameterEnum("IsKeyInCategory", "category", "wxKeyCategoryFlags"));
		foreach (string dialog in (string[])["wxMessageDialog", "wxRichMessageDialog"]) tweaks.Class(dialog, value => value.ParameterEnum("GetEffectiveIcon", "return", "MessageIcon"));
		tweaks.ConstantEnum("FontRestriction", "wxFONTRESTRICT_", isFlags: true);
		tweaks.Class("wxFontData", data => data.ParameterEnum("GetRestrictSelection", "return", "FontRestriction").ParameterEnum("RestrictSelection", "flags", "FontRestriction"));
		tweaks.ConstantEnum("FileDialogShortcut", "wxFD_SHORTCUT_");
		tweaks.Class("wxFileDialog", dialog => dialog.ParameterEnum("AddShortcut", "flags", "FileDialogShortcut"));
		// wxWidgets defines an image's one load flag in an enum without a name, so ImageLoadFlags is hand-written.
		tweaks.Class("wxImage", image => {
			foreach (string getter in (string[])["GetLoadFlags", "GetDefaultLoadFlags"]) image.ParameterEnum(getter, "return", "ImageLoadFlags");
			foreach (string setter in (string[])["SetLoadFlags", "SetDefaultLoadFlags"]) image.ParameterEnum(setter, "flags", "ImageLoadFlags");
		});
		tweaks.Class("wxWindow", window => {
			foreach (string member in (string[])["CanScroll", "HasScrollbar", "IsScrollbarAlwaysShown"]) window.ParameterEnum(member, "orient", "Orientation");
			foreach (string member in (string[])["GetScrollPos", "GetScrollRange", "GetScrollThumb", "SetScrollPos", "SetScrollbar"]) window.ParameterEnum(member, "orientation", "Orientation");
			window.ParameterEnum("RegisterHotKey", "modifiers", "wxKeyModifier");
			// wxWidgets takes its own key codes, or a letter's or digit's character, as a key event
			// gives them, and converts them to the Windows virtual key codes the parameter is named for.
			window.ParameterEnum("RegisterHotKey", "virtualKeyCode", "wxKeyCode").ParameterName("RegisterHotKey", "virtualKeyCode", "key");
		});
		foreach (string eventClass in (string[])[
			"wxNotifyEvent", "wxKeyEvent", "wxSizeEvent", "wxMoveEvent", "wxFocusEvent",
			"wxChildFocusEvent", "wxPaintEvent", "wxShowEvent", "wxIconizeEvent", "wxMaximizeEvent",
			"wxActivateEvent", "wxIdleEvent", "wxUpdateUIEvent", "wxContextMenuEvent", "wxHelpEvent",
			"wxSysColourChangedEvent", "wxDPIChangedEvent", "wxInitDialogEvent", "wxMenuEvent",
			"wxFullScreenEvent", "wxNavigationKeyEvent", "wxTimerEvent", "wxScrollWinEvent", "wxEraseEvent",
			"wxSpinEvent", "wxSpinDoubleEvent", "wxScrollEvent", "wxHyperlinkEvent", "wxBookCtrlEvent",
			"wxSplitterEvent", "wxCollapsiblePaneEvent", "wxDisplayChangedEvent", "wxSysMetricChangedEvent",
			// Touch gestures, which a window sends once EnableTouchEvents asks for them.
			"wxGestureEvent", "wxPanGestureEvent", "wxZoomGestureEvent", "wxRotateGestureEvent",
			"wxTwoFingerTapEvent", "wxLongPressEvent", "wxPressAndTapEvent",
		]) {
			tweaks.Class(eventClass);
		}
		// A window is minimized, as TopLevelWindow.IsMinimized says, rather than iconized.
		tweaks.Class("wxIconizeEvent").Named("MinimizeEventArgs").Rename("IsIconized", "IsMinimized");
		tweaks.NameEnumMember("wxID_ICONIZE_FRAME", "MinimizeFrame");
		tweaks.NameEnumMember("wxSYS_CAN_ICONIZE_FRAME", "CanMinimizeFrame");
		// The system's events are named in full, as Window's SystemColorsChanged and
		// SystemMetricChanged are. The metric that changed is an enum of its own, since it names
		// changes, not the metrics SystemSettings.GetMetric gives, which are SystemMetric.
		tweaks.Class("wxSysColourChangedEvent").Named("SystemColorsChangedEventArgs");
		tweaks.Class("wxSysMetricChangedEvent").Named("SystemMetricChangedEventArgs");
		tweaks.Enum("wxSysMetric", "ChangedSystemMetric");
		// A suspend is vetoed only from wxEVT_POWER_SUSPENDING, which no system WxKit runs on sends,
		// as none sends wxEVT_POWER_SUSPEND_CANCEL.
		tweaks.Class("wxPowerEvent", e => e.Ignore("Veto", "IsVetoed").IgnoreEvent("EVT_POWER_SUSPENDING", "EVT_POWER_SUSPEND_CANCEL"));
		// A handler of wxEVT_SIZING sets the bounds the window is resized to.
		tweaks.Class("wxSizeEvent").HandlerSets("SetRect");
		// Files dropped on a window that accepts them. Files is written by hand, since GetFiles gives a C array.
		tweaks.Class("wxDropFilesEvent", e => e.Ignore("GetFiles"));
		// Bound by hand-written classes: menu items' clicks and timers' ticks.
		tweaks.EventType("wxEVT_MENU", "wxCommandEvent");
		tweaks.EventType("wxEVT_TIMER", "wxTimerEvent");
		tweaks.HandwrittenEvent("wxEVT_MENU", "wxMenuItem", "Click");
		tweaks.HandwrittenEvent("wxEVT_TIMER", "wxTimer", "Tick");
		// Times wxWidgets gives in milliseconds are TimeSpans. An update interval of -1 milliseconds,
		// which stops the updates, is Timeout.InfiniteTimeSpan.
		tweaks.Class("wxTimerEvent", e => e.ParameterMilliseconds("GetInterval", "return"));
		tweaks.Class("wxUpdateUIEvent", e => e.ParameterMilliseconds("GetUpdateInterval", "return").ParameterMilliseconds("SetUpdateInterval", "updateInterval"));
		tweaks.Class("wxWindow", window => window.ParameterMilliseconds("ShowWithEffect", "timeout").ParameterMilliseconds("HideWithEffect", "timeout"));
		tweaks.Class("wxSimplebook", book => book.ParameterMilliseconds("SetEffectTimeout", "timeout").ParameterMilliseconds("SetEffectsTimeouts", "showTimeout").ParameterMilliseconds("SetEffectsTimeouts", "hideTimeout"));
		// The headers list the context menu among the command events, though it's sent as a
		// wxContextMenuEvent, which says where the menu goes, as when the keyboard opens it.
		tweaks.EventType("wxEVT_CONTEXT_MENU", "wxContextMenuEvent");
		// A window asks for its cursor with a wxSetCursorEvent, whose handler gives one.
		tweaks.Class("wxSetCursorEvent");
		tweaks.EventType("wxEVT_SET_CURSOR", "wxSetCursorEvent");
		tweaks.Class("wxWindow").Event("EVT_SET_CURSOR", "CursorRequested");
		// What a handler sets on an event to answer it. An event's other setters aren't bound.
		tweaks.Class("wxSetCursorEvent").HandlerSets("SetCursor");
		tweaks.Class("wxSplitterEvent").HandlerSets("SetSashPosition");
		tweaks.Class("wxTreeEvent").HandlerSets("SetToolTip");
		tweaks.Class("wxUpdateUIEvent").HandlerSets("SetText", "Set3StateValue");
		tweaks.Class("wxDataViewEvent").HandlerSets("SetDataObject", "SetDataFormat", "SetDragFlags", "SetDropEffect");
		tweaks.Class("wxStyledTextEvent").HandlerSets("SetDragText", "SetDragFlags", "SetDragResult");
		// The directory control sends its events as the tree's, whose item is the one chosen.
		tweaks.EventType("wxEVT_DIRCTRL_SELECTIONCHANGED", "wxTreeEvent");
		tweaks.EventType("wxEVT_DIRCTRL_FILEACTIVATED", "wxTreeEvent");
		// The headers give the color dialog's event the color picker's class, which it is not.
		tweaks.EventType("wxEVT_COLOUR_CHANGED", "wxColourDialogEvent");
	}
}
