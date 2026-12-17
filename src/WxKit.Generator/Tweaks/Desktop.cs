namespace WxKit.Generator.Tweaks;

internal static class Desktop {
	public static void Apply(Binding.Tweaks tweaks) {
		tweaks.ConstantEnum("MessageIcon", "wxICON_", excludePrefixes: ["wxICON_EXCLAMATION", "wxICON_HAND", "wxICON_STOP", "wxICON_ASTERISK", "wxICON_MASK", "wxICON_AUTH_NEEDED", "wxICON_DEFAULT", "wxICON_SCREEN_"]);
		tweaks.Class("wxNotificationMessage", notification => notification
			.Guard("defined(__WXMSW__)", "MSWUseToasts")
			.ParameterEnum("wxNotificationMessage", "flags", "MessageIcon")
			.ParameterEnum("SetFlags", "flags", "MessageIcon")
			.Rename("SetFlags", "SetIcon")
			.ParameterName("SetFlags", "flags", "icon")
			.ParameterName("wxNotificationMessage", "flags", "icon")
			.ParameterName("AddAction", "actionid", "actionId")
			.Internal("Show")
			.Event("EVT_NOTIFICATION_MESSAGE_CLICK", "Click")
			.Event("EVT_NOTIFICATION_MESSAGE_DISMISSED", "Dismissed")
			.Event("EVT_NOTIFICATION_MESSAGE_ACTION", "ActionSelected"));
		tweaks.Enum("wxTaskBarIconType", "TaskBarIconType");
		// Made by hand, as the shim's own class, and Dispose calls Destroy, which must run only once.
		tweaks.Class("wxTaskBarIcon", icon => icon
			.NoConstructors()
			.Ignore("Destroy")
			.Event("EVT_TASKBAR_MOVE", "MouseMoved")
			.Event("EVT_TASKBAR_LEFT_DOWN", "LeftDown")
			.Event("EVT_TASKBAR_LEFT_UP", "LeftUp")
			.Event("EVT_TASKBAR_RIGHT_DOWN", "RightDown")
			.Event("EVT_TASKBAR_RIGHT_UP", "RightUp")
			.Event("EVT_TASKBAR_LEFT_DCLICK", "LeftDoubleClick")
			.Event("EVT_TASKBAR_RIGHT_DCLICK", "RightDoubleClick")
			.Event("EVT_TASKBAR_CLICK", "Click"));
		tweaks.Class("wxTaskBarIconEvent");
		tweaks.ConstantEnum("SoundFlags", "wxSOUND_", isFlags: true);
		tweaks.Class("wxSound", sound => sound
			.Owned()
			// FromFile and FromStream are hand-written, to give null without wxWidgets' error dialog.
			.Ignore("wxSound", "Create", "IsOk")
			.IgnoreOverload("Play", "filename", "const wxString &")
			.ParameterEnum("Play", "flags", "SoundFlags"));
		tweaks.Class("wxPowerResource").StaticOnly();
		tweaks.Class("wxToolTip", tip => tip
			.StaticOnly()
			.Describe("Settings for every tooltip of the application, which Window.ToolTipText gives a window. Windows applies them all, macOS only the delay, and GTK none.")
			.ParameterName("Enable", "flag", "enabled")
			.Summary("Enable", "Turns every tooltip on or off. Only Windows applies it.")
			.ParameterMilliseconds("SetDelay", "msecs")
			.ParameterName("SetDelay", "msecs", "delay")
			.Summary("SetDelay", "Sets how long the pointer must rest on a window before its tooltip shows. Windows and macOS apply it.")
			.ParameterMilliseconds("SetAutoPop", "msecs")
			.ParameterName("SetAutoPop", "msecs", "duration")
			.Summary("SetAutoPop", "Sets how long a tooltip stays shown. Only Windows applies it.")
			.ParameterMilliseconds("SetReshow", "msecs")
			.ParameterName("SetReshow", "msecs", "delay")
			.Summary("SetReshow", "Sets how long the pointer must rest on another window, while a tooltip shows, before that window's shows. Only Windows applies it.")
			.Guard("defined(__WXMSW__)", "SetMaxWidth")
			.Summary("SetMaxWidth", "Sets the width, in pixels, at which the text of tooltips made after it wraps, -1 for none, or 0 for the system's. Only Windows applies it."));
		tweaks.Functions("Desktop", "wx/utils.h", "wxBell", "wxLaunchDefaultBrowser", "wxLaunchDefaultApplication", "wxGetKeyState", "wxGetMousePosition");
		tweaks.Functions("BusyCursor", "wx/utils.h", "wxBeginBusyCursor", "wxEndBusyCursor", "wxIsBusy");
		tweaks.Class("wxDisplay", display => display.Plain().Only("wxDisplay", "GetCount", "GetFromPoint", "GetFromWindow", "GetGeometry", "GetClientArea", "GetName", "IsPrimary", "GetScaleFactor"));
		tweaks.Class("wxUIActionSimulator", simulator => simulator.Plain().Only("wxUIActionSimulator", "MouseMove", "MouseDown", "MouseUp", "MouseClick", "MouseDblClick", "KeyDown", "KeyUp", "Char", "Text", "Select"));
		tweaks.Class("wxSingleInstanceChecker", checker => checker.Plain().Only("wxSingleInstanceChecker", "Create", "IsAnotherRunning"));
		tweaks.Class("wxWindowDisabler").Plain();
		tweaks.Class("wxFileHistory", history => history.Owned().ParameterName("RemoveFileFromHistory", "i", "index").Internal("UseMenu", "RemoveMenu"));
		tweaks.ConstantEnum("SplashScreenFlags", "wxSPLASH_", isFlags: true, excludePrefixes: ["wxSPLASH_NO_"]);
		tweaks.Class("wxSplashScreen", splash => splash
			.ParameterEnum("wxSplashScreen", "splashStyle", "SplashScreenFlags")
			.ParameterEnum("GetSplashStyle", "return", "SplashScreenFlags")
			.ParameterName("wxSplashScreen", "splashStyle", "flags")
			.Rename("GetSplashStyle", "Flags")
			.ParameterMilliseconds("wxSplashScreen", "milliseconds")
			.ParameterName("wxSplashScreen", "milliseconds", "timeout")
			.ParameterMilliseconds("GetTimeout", "return"));
		tweaks.Class("wxPopupWindow", popup => popup
			.StylesPrefixed("PU")
			.ParameterEnum("wxPopupWindow", "flags", "PopupWindowStyle")
			.ParameterName("wxPopupWindow", "flags", "style")
			.Rename("Position", "PlaceNear")
			.ParameterName("Position", "ptOrigin", "origin")
			.ParameterName("Position", "sizePopup", "size"));
		tweaks.Class("wxPopupTransientWindow", popup => popup
			.ParameterEnum("wxPopupTransientWindow", "flags", "PopupWindowStyle")
			.ParameterName("wxPopupTransientWindow", "flags", "style")
			.Director("OnDismiss"));
		tweaks.Class("wxRichToolTip").Plain();
		tweaks.Class("wxBusyInfo").Plain();
		// wxWidgets' Pulse returns nothing, despite its documentation, so the shim has its own.
		tweaks.Class("wxAppProgressIndicator", indicator => indicator.Plain().Ignore("Pulse"));
		tweaks.Class("wxTimer", timer => timer.InteropOnly().Only("wxTimer", "SetOwner", "Start", "StartOnce", "Stop", "IsRunning"));
	}
}
