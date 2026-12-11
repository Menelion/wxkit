namespace WxKit.Generator.Tweaks;

// Windows, frames, panels, and menus.
internal static class Windows {
	public static void Apply(Binding.Tweaks tweaks) {
		// Written by hand, because they track ownership or need the shim's own helpers.
		tweaks.Class("wxEvtHandler").Handwritten();
		tweaks.Class("wxMenu").Handwritten().Wrappable().Internal("wxMenu", "Append", "AppendSeparator", "AppendSubMenu", "GetParent", "IsAttached", "GetMenuItemCount", "FindItemByPosition", "FindItem")
			// FindItem by label gives an id, which items can share, so the shim has its own, which gives the item.
			.IgnoreOverload("FindItem", "itemString", "const wxString &");
		tweaks.Class("wxMenuItem").Handwritten().Internal("GetId", "Enable", "IsEnabled", "Check", "IsChecked", "GetItemLabel", "SetItemLabel", "GetHelp", "SetHelp", "IsSeparator", "GetSubMenu", "GetMenu");
		// Which scrolling sends a scroll event differs between platforms and windows. The tests show
		// Windows' and Linux's, and macOS's was tried by hand. On Windows, wxWidgets raises them for
		// WM_VSCROLL and WM_HSCROLL, which a native control that scrolls itself only gets from its
		// scroll bars. wxGTK raises them as a window's own scroll bar moves, which a text control's
		// isn't connected for, and tells a line or a page from any other move by its size. wxScrolled
		// raises them itself for the keyboard, on every platform.
		const string scrolling = " The event's Orientation says which scroll bar. Which scrolling sends it depends on the platform. On Windows, a native control that scrolls itself, such as a multi-line TextCtrl, sends it only when its scroll bar is used, by the user or by ScrollLines and ScrollPages, not when the keyboard, the mouse wheel, ShowPosition, or the control's own messages scroll it, and a handler must call Skip for the control to scroll. On Linux, a multi-line TextCtrl never sends it, however it scrolls, and a ScrolledWindow's scroll bar sends the line, page, and thumb events as it moves, as the user uses it, the mouse wheel turns, or ScrollLines or ScrollPages scroll it, but not for Scroll. A handler that doesn't call Skip keeps a ScrolledWindow from scrolling, though on Linux its scroll bar moves anyway. On macOS, a multi-line TextCtrl doesn't send it for ScrollLines, ScrollPages, or AppendText, and a ScrolledWindow doesn't for ScrollLines.";
		// The keys a ScrolledWindow scrolls for, which it sends the events for itself.
		static string Keyboard(string keys) => $" A ScrolledWindow sends it itself, on every platform, as {keys} scrolls it, with a Position of 0.";
		tweaks.Class("wxWindow", window => window
			.NoConstructors()
			// wxWidgets calls these itself as it makes a window, and a class overrides the first.
			.Ignore("ShouldInheritColours", "InheritAttributes")
			// WxKit tracks the sizer a window owns, gives the native handle as NativeHandle, keeps
			// the validator it was given, since the window holds a copy, and gives a window its
			// accessible object through the hand-written Accessible. A name for screen readers, and a
			// tooltip, which names a button that shows only an icon, are set by hand on Linux and macOS.
			.Internal("SetSizer")
			.Ignore("SetSizerAndFit", "GetSizer", "GetHandle", "SetValidator", "GetValidator", "GetAccessible", "SetAccessible", "CreateAccessible", "GetOrCreateAccessible", "SetAccessibleName", "SetToolTip")
			.Property("IsEnabled", "IsEnabled", "Enable")
			.ParameterEnum("Centre", "direction", "Orientation")
			.ParameterEnum("Move", "flags", "SizeFlags")
			.ParameterEnum("SetSize", "sizeFlags", "SizeFlags")
			.ParameterEnum("SendSizeEvent", "flags", "SendSizeEventFlags")
			.ParameterEnum("SendSizeEventToParent", "flags", "SendSizeEventFlags")
			.ParameterEnum("UpdateWindowUI", "flags", "wxUpdateUI")
			// wxWidgets documents the mouse events on wxMouseEvent, not on the windows that receive
			// them. They do not travel to the parent, so each window has its own.
			.AddEvent("EVT_LEFT_DOWN", "wxEVT_LEFT_DOWN", "wxMouseEvent", "LeftDown")
			.AddEvent("EVT_LEFT_UP", "wxEVT_LEFT_UP", "wxMouseEvent", "LeftUp")
			.AddEvent("EVT_LEFT_DCLICK", "wxEVT_LEFT_DCLICK", "wxMouseEvent", "LeftDoubleClick")
			.AddEvent("EVT_RIGHT_DOWN", "wxEVT_RIGHT_DOWN", "wxMouseEvent", "RightDown")
			.AddEvent("EVT_RIGHT_UP", "wxEVT_RIGHT_UP", "wxMouseEvent", "RightUp")
			.AddEvent("EVT_RIGHT_DCLICK", "wxEVT_RIGHT_DCLICK", "wxMouseEvent", "RightDoubleClick")
			.AddEvent("EVT_MIDDLE_DOWN", "wxEVT_MIDDLE_DOWN", "wxMouseEvent", "MiddleDown")
			.AddEvent("EVT_MIDDLE_UP", "wxEVT_MIDDLE_UP", "wxMouseEvent", "MiddleUp")
			.AddEvent("EVT_MOTION", "wxEVT_MOTION", "wxMouseEvent", "MouseMoved")
			.AddEvent("EVT_MOUSEWHEEL", "wxEVT_MOUSEWHEEL", "wxMouseEvent", "MouseWheel")
			.AddEvent("EVT_ENTER_WINDOW", "wxEVT_ENTER_WINDOW", "wxMouseEvent", "MouseEntered")
			.AddEvent("EVT_LEAVE_WINDOW", "wxEVT_LEAVE_WINDOW", "wxMouseEvent", "MouseLeft")
			// The events a window's own scroll bars send, which wxWidgets documents only on wxScrolled
			// and on their event class.
			.AddEvent("EVT_SCROLLWIN_TOP", "wxEVT_SCROLLWIN_TOP", "wxScrollWinEvent", "ScrollWinTop", "Process a wxEVT_SCROLLWIN_TOP event (the window is scrolled to its start)." + scrolling + Keyboard("Home") + " See wxScrollWinEvent.")
			.AddEvent("EVT_SCROLLWIN_BOTTOM", "wxEVT_SCROLLWIN_BOTTOM", "wxScrollWinEvent", "ScrollWinBottom", "Process a wxEVT_SCROLLWIN_BOTTOM event (the window is scrolled to its end)." + scrolling + Keyboard("End") + " On Windows, AppendText sends it too, as it scrolls a multi-line TextCtrl made with TextCtrlStyle.Rich2 to its end. See wxScrollWinEvent.")
			.AddEvent("EVT_SCROLLWIN_LINEUP", "wxEVT_SCROLLWIN_LINEUP", "wxScrollWinEvent", "ScrollWinLineUp", "Process a wxEVT_SCROLLWIN_LINEUP event (the window is scrolled a line up, or left on the horizontal scroll bar, as the scroll bar's arrow scrolls it)." + scrolling + Keyboard("the Up or Left arrow key") + " On Linux, its scroll bar sends it only when it moves by exactly one line, as ScrollLines(-1) moves it. See wxScrollWinEvent.")
			.AddEvent("EVT_SCROLLWIN_LINEDOWN", "wxEVT_SCROLLWIN_LINEDOWN", "wxScrollWinEvent", "ScrollWinLineDown", "Process a wxEVT_SCROLLWIN_LINEDOWN event (the window is scrolled a line down, or right on the horizontal scroll bar, as the scroll bar's arrow scrolls it)." + scrolling + Keyboard("the Down or Right arrow key") + " On Linux, its scroll bar sends it only when it moves by exactly one line, as ScrollLines(1) moves it. See wxScrollWinEvent.")
			.AddEvent("EVT_SCROLLWIN_PAGEUP", "wxEVT_SCROLLWIN_PAGEUP", "wxScrollWinEvent", "ScrollWinPageUp", "Process a wxEVT_SCROLLWIN_PAGEUP event (the window is scrolled a page up, or left, as clicking the scroll bar beside its thumb scrolls it)." + scrolling + Keyboard("Page Up") + " On Linux, its scroll bar sends it only when it moves by exactly one page, as ScrollPages(-1) moves it. See wxScrollWinEvent.")
			.AddEvent("EVT_SCROLLWIN_PAGEDOWN", "wxEVT_SCROLLWIN_PAGEDOWN", "wxScrollWinEvent", "ScrollWinPageDown", "Process a wxEVT_SCROLLWIN_PAGEDOWN event (the window is scrolled a page down, or right, as clicking the scroll bar beside its thumb scrolls it)." + scrolling + Keyboard("Page Down") + " On Linux, its scroll bar sends it only when it moves by exactly one page, as ScrollPages(1) moves it. See wxScrollWinEvent.")
			.AddEvent("EVT_SCROLLWIN_THUMBTRACK", "wxEVT_SCROLLWIN_THUMBTRACK", "wxScrollWinEvent", "ScrollWinThumbTrack", "Process a wxEVT_SCROLLWIN_THUMBTRACK event (frequent events sent as the user drags the scroll bar's thumb). The event's Position is the thumb's." + scrolling + " On Linux, a ScrolledWindow's scroll bar sends it for every move that isn't exactly a line or a page, such as when the mouse wheel turns, the user clicks beside the thumb, or ScrollLines scrolls more than one line. See wxScrollWinEvent.")
			.AddEvent("EVT_SCROLLWIN_THUMBRELEASE", "wxEVT_SCROLLWIN_THUMBRELEASE", "wxScrollWinEvent", "ScrollWinThumbRelease", "Process a wxEVT_SCROLLWIN_THUMBRELEASE event (the user let go of the scroll bar's thumb). The event's Position is the thumb's." + scrolling + " See wxScrollWinEvent.")
			.ParameterEnum("Navigate", "flags", "NavigationFlags")
			.ParameterEnum("NavigateIn", "flags", "NavigationFlags")
			.ParameterEnum("GetExtraStyle", "return", "WindowExtraStyle")
			.ParameterEnum("SetExtraStyle", "exStyle", "WindowExtraStyle")
			.ParameterEnum("HasExtraStyle", "exFlag", "WindowExtraStyle")
			// Char would hide System.Char inside a control.
			.Event("EVT_CHAR", "CharTyped")
			// wxGTK has no system-wide hot keys. Their event, whose id is the one RegisterHotKey was
			// given, is documented only as an event type.
			.Guard("wxUSE_HOTKEY", "RegisterHotKey", "UnregisterHotKey")
			.AddEvent("EVT_HOTKEY", "wxEVT_HOTKEY", "wxKeyEvent", "HotKeyPressed", "Process a wxEVT_HOTKEY event (a hot key RegisterHotKey registered has been pressed, anywhere on the system). The event's Id is the hot key's id. See wxKeyEvent.")
			// Windows sends a top-level window this, which passes it on to its children, as it does
			// wxEVT_SYS_COLOUR_CHANGED. It is documented only on its event class.
			.AddEvent("EVT_SYS_METRIC_CHANGED", "wxEVT_SYS_METRIC_CHANGED", "wxSysMetricChangedEvent", "SystemMetricChanged", "Process a wxEVT_SYS_METRIC_CHANGED event (a system metric, which SystemSettings.GetMetric() gives, has changed). Only Windows sends it, when the cursor size changes. See wxSysMetricChangedEvent.")
			// Touch gestures, which wxWidgets documents on their event classes, and sends only once
			// EnableTouchEvents asks for them.
			.AddEvent("EVT_GESTURE_PAN", "wxEVT_GESTURE_PAN", "wxPanGestureEvent", "Panned", "Process a wxEVT_GESTURE_PAN event (the user moves a finger on the surface; wxGTK also sends it as the mouse is dragged with its left button, and macOS needs the primary mouse button pressed). Sent once EnableTouchEvents asks for it. See wxPanGestureEvent.")
			.AddEvent("EVT_GESTURE_ZOOM", "wxEVT_GESTURE_ZOOM", "wxZoomGestureEvent", "Pinched", "Process a wxEVT_GESTURE_ZOOM event (two fingers pinch the surface to zoom in or out). Sent once EnableTouchEvents asks for it. See wxZoomGestureEvent.")
			.AddEvent("EVT_GESTURE_ROTATE", "wxEVT_GESTURE_ROTATE", "wxRotateGestureEvent", "Rotated", "Process a wxEVT_GESTURE_ROTATE event (two fingers move in opposite directions on the surface). Sent once EnableTouchEvents asks for it. See wxRotateGestureEvent.")
			.AddEvent("EVT_TWO_FINGER_TAP", "wxEVT_TWO_FINGER_TAP", "wxTwoFingerTapEvent", "TwoFingerTapped", "Process a wxEVT_TWO_FINGER_TAP event (two fingers touch the surface at the same time). Sent once EnableTouchEvents asks for it. See wxTwoFingerTapEvent.")
			.AddEvent("EVT_LONG_PRESS", "wxEVT_LONG_PRESS", "wxLongPressEvent", "LongPressed", "Process a wxEVT_LONG_PRESS event (one finger touches the surface and stays still; wxGTK also sends it when the left mouse button is held down). Only Linux and macOS send it, once EnableTouchEvents asks for it. See wxLongPressEvent.")
			.AddEvent("EVT_PRESS_AND_TAP", "wxEVT_PRESS_AND_TAP", "wxPressAndTapEvent", "PressedAndTapped", "Process a wxEVT_PRESS_AND_TAP event (the user presses the surface with one finger and taps with another, and then as the pressed finger moves). Sent once EnableTouchEvents asks for it. See wxPressAndTapEvent.")
			// Abbreviations .NET spells out, as its naming guidelines ask.
			.Rename("GetScrollPos", "GetScrollPosition")
			.Rename("SetScrollPos", "SetScrollPosition")
			.Property("UsesBackgroundColor", "UseBgCol"));
		tweaks.GuardEventType("wxUSE_HOTKEY", "wxEVT_HOTKEY");
		// Null clears the default item.
		tweaks.Class("wxTopLevelWindow", window => window
			.NoConstructors()
			.NullableParameter("SetDefaultItem", "win")
			.NullableParameter("SetTmpDefaultItem", "win")
			// Only wxUniversal has these, though the documentation does not mark them for one port.
			.Ignore("UseNativeDecorations", "UseNativeDecorationsByDefault", "IsUsingNativeDecorations")
			// SystemMenu is written by hand, to say which ids Windows reports.
			.Guard("defined(__WXMSW__)", "MSWGetSystemMenu")
			.Internal("MSWGetSystemMenu")
			.ParameterEnum("ShowFullScreen", "style", "FullScreenStyle")
			.ParameterEnum("EnableFullScreenView", "style", "FullScreenStyle")
			.ParameterEnum("RequestUserAttention", "flags", "UserAttention")
			// Minimized, as .NET and the other systems say, rather than iconized, beside maximized, and
			// properties, as CollapsiblePane.IsCollapsed is.
			.Property("IsMinimized", "IsIconized", "Iconize")
			.Property("IsMaximized", "IsMaximized", "Maximize")
			.AddEvent("EVT_CLOSE", "wxEVT_CLOSE_WINDOW", "wxCloseEvent", "Closing")
			// The system tells top-level windows when it suspends and resumes, when a display changes,
			// and, on Windows, as the user resizes one. wxWidgets documents these events on their event
			// classes, or only as event types. It never sends a suspend that can be vetoed or canceled,
			// wxEVT_POWER_SUSPENDING and wxEVT_POWER_SUSPEND_CANCEL, on Windows since Vista, or anywhere else.
			.AddEvent("EVT_POWER_SUSPENDED", "wxEVT_POWER_SUSPENDED", "wxPowerEvent", "PowerSuspended", "System is about to suspend: normally the application should quickly (i.e. without user intervention) close all the open files and network connections here, possibly remembering them to reopen them later when the system is resumed. Linux and macOS only send it while PowerResource.Acquire(PowerResourceKind.System, reason, PowerBlockKind.Delay) holds the system. See wxPowerEvent.")
			.AddEvent("EVT_POWER_RESUME", "wxEVT_POWER_RESUME", "wxPowerEvent", "PowerResumed", "System resumed from suspend: normally the application should restore the state in which it had been before the suspension. Linux and macOS only send it while PowerResource.Acquire(PowerResourceKind.System, reason, PowerBlockKind.Delay) holds the system. See wxPowerEvent.")
			.AddEvent("EVT_DISPLAY_CHANGED", "wxEVT_DISPLAY_CHANGED", "wxDisplayChangedEvent", "DisplayChanged", "Process a wxEVT_DISPLAY_CHANGED event (the display resolution has changed). Only Windows sends it. See wxDisplayChangedEvent.")
			.AddEvent("EVT_SIZING", "wxEVT_SIZING", "wxSizeEvent", "SizeChanging", "Process a wxEVT_SIZING event (the user is resizing the window). The event's Rect is the window's new bounds, in screen coordinates, and a handler can set it to other bounds. Only Windows sends it. See wxSizeEvent."));
		// What's at a point in a window, named so the enum isn't hidden by Window.HitTest inside a control.
		tweaks.Enum("wxHitTest", "HitTestResult");
		// The flags these take, which wxWidgets declares as constants rather than a named enum.
		// An alignment is one way across and one way down, together. Not is Left and Top, which are
		// both no flag, and Mask and Invalid are for wxWidgets's own use.
		tweaks.Enum("wxAlignment", "Alignment", isFlags: true, exclude: ["wxALIGN_NOT", "wxALIGN_MASK", "wxALIGN_INVALID"]);
		tweaks.Class("wxDC", dc => dc.ParameterEnum("DrawLabel", "alignment", "wxAlignment"));
		tweaks.ConstantEnum("WindowExtraStyle", "wxWS_EX_", isFlags: true);
		tweaks.ConstantEnum("SizeFlags", "wxSIZE_", isFlags: true, excludePrefixes: ["wxSIZE_CONV_", "wxSIZE_SET_"]);
		tweaks.ConstantEnum("SendSizeEventFlags", "wxSEND_EVENT_", isFlags: true);
		tweaks.ConstantEnum("FullScreenStyle", "wxFULLSCREEN_", isFlags: true);
		tweaks.ConstantEnum("UserAttention", "wxUSER_ATTENTION_");
		tweaks.Enum("wxUpdateUI", "UpdateUIFlags", isFlags: true);
		// WxKit keeps the menu bar a frame owns. OnCreateStatusBar and OnCreateToolBar are what
		// CreateStatusBar and CreateToolBar call, for a derived frame to override, not to call.
		// Null removes the status bar or the toolbar.
		tweaks.Class("wxFrame", frame => frame
			// The frame calls it itself to show a menu item's help in the status bar.
			.Ignore("DoGiveHelp")
			.NullableParameter("SetStatusBar", "statusBar")
			.NullableParameter("SetToolBar", "toolBar")
			.ParameterName("SetStatusWidths", "widths_field", "widths")
			// MenuBar is written by hand, which gets the menu bar from wxWidgets when WxKit didn't set
			// it, as for a frame made from XRC.
			.Internal("SetMenuBar", "GetMenuBar")
			.Ignore("OnCreateStatusBar", "OnCreateToolBar")
			.ParameterEnum("CreateToolBar", "style", "ToolBarStyle")
			.ParameterEnum("CreateStatusBar", "style", "StatusBarStyle"));
		tweaks.Class("wxPanel");
		// A menu bar's item is found by its id, as a menu's is, and changed through its MenuItem, so the
		// members that change it by its id are left out. FindItem is written by hand, in Menus.cs, to
		// give the item's object, which its menu keeps.
		tweaks.Class("wxMenuBar", menuBar => menuBar
			.Internal("FindItem")
			.Ignore("IsChecked", "Check", "IsEnabled", "Enable", "GetLabel", "SetLabel", "GetHelpString", "SetHelpString"));
		// A panel that scrolls its contents, such as a long page of settings.
		tweaks.TemplateInstance("wxScrolled", "wxScrolledWindow", "wxPanel");
		// OnDraw is for a derived class to override, and DoPrepareReadOnlyDC takes the wxReadOnlyDC
		// wxWidgets 3.3 added, which is not bound.
		tweaks.Class("wxScrolledWindow", scrolled => scrolled
			.Ignore("OnDraw", "DoPrepareReadOnlyDC")
			.ParameterEnum("GetScrollLines", "orient", "Orientation")
			.ParameterEnum("GetScrollPageSize", "orient", "Orientation")
			.ParameterEnum("SetScrollPageSize", "orient", "Orientation")
			.ParameterName("SetScrollRate", "xstep", "xStep")
			.ParameterName("SetScrollRate", "ystep", "yStep"));
		// The standard ids, which give a button or menu item the platform's label and shortcut. The
		// bounds of the ids wxWidgets assigns itself, and of its MDI window menu's, and those of its own file controls, are its own.
		tweaks.ConstantClass("wxStandardID", "StandardId", "wxID_AUTO_LOWEST", "wxID_AUTO_HIGHEST", "wxID_LOWEST", "wxID_HIGHEST", "wxID_FILEDLGG", "wxID_FILECTRL", "wxID_MDI_WINDOW_FIRST", "wxID_MDI_WINDOW_LAST");
	}
}
