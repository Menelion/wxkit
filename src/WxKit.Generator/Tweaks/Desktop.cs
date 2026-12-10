namespace WxKit.Generator.Tweaks;

// The desktop: notifications, taskbar icons, displays, input, timers, and the free functions the
// hand-written Desktop, Keyboard, Mouse, and BusyCursor call.
internal static class Desktop {
	public static void Apply(Binding.Tweaks tweaks) {
		// Notifications, which the application frees with Dispose, as it does timers. Only wxMSW has toasts.
		// The icons a notification or an info bar shows, which are wxWidgets's message icons, without
		// the synonyms and the masks.
		tweaks.ConstantEnum("MessageIcon", "wxICON_", excludePrefixes: ["wxICON_EXCLAMATION", "wxICON_HAND", "wxICON_STOP", "wxICON_ASTERISK", "wxICON_MASK", "wxICON_AUTH_NEEDED", "wxICON_DEFAULT", "wxICON_SCREEN_"]);
		tweaks.Class("wxNotificationMessage", notification => notification
			.Guard("defined(__WXMSW__)", "MSWUseToasts")
			.ParameterEnum("wxNotificationMessage", "flags", "MessageIcon")
			// What SetFlags sets is the icon, as the constructor's flags are.
			.ParameterEnum("SetFlags", "flags", "MessageIcon")
			.Rename("SetFlags", "SetIcon")
			.ParameterName("SetFlags", "flags", "icon")
			.ParameterName("wxNotificationMessage", "flags", "icon")
			.ParameterName("AddAction", "actionid", "actionId")
			// Show is written by hand, since its timeout is seconds, or one of two numbers that mean something else.
			.Internal("Show")
			.Event("EVT_NOTIFICATION_MESSAGE_CLICK", "Click")
			.Event("EVT_NOTIFICATION_MESSAGE_DISMISSED", "Dismissed")
			.Event("EVT_NOTIFICATION_MESSAGE_ACTION", "ActionSelected"));
		// Taskbar icons, which are made and freed by hand, since the shim's own class shows the menu
		// .NET gives it, and Destroy must only be called once, which Dispose sees to.
		tweaks.Enum("wxTaskBarIconType", "TaskBarIconType");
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
		// Sounds, which the application frees with Dispose. The hand-written FromFile and FromStream
		// load one, and give null rather than a sound that isn't usable, without the error dialog
		// wxWidgets would show. The static Play loads a file as the constructor does, so it is left out.
		tweaks.ConstantEnum("SoundFlags", "wxSOUND_", isFlags: true);
		tweaks.Class("wxSound", sound => sound
			.Owned()
			// A sound is always usable, since FromFile and FromStream give null for one that isn't.
			.Ignore("wxSound", "Create", "IsOk")
			.IgnoreOverload("Play", "filename", "const wxString &")
			.ParameterEnum("Play", "flags", "SoundFlags"));
		// Keeps the screen on, or the system awake, while the application holds it. Linux and macOS
		// only send a top-level window the power events while it holds the system with PowerBlockKind.Delay.
		tweaks.Class("wxPowerResource").StaticOnly();
		// Free functions that the hand-written Desktop, Keyboard, Mouse, and BusyCursor call.
		tweaks.Functions("Desktop", "wx/utils.h", "wxBell", "wxLaunchDefaultBrowser", "wxLaunchDefaultApplication", "wxGetKeyState", "wxGetMousePosition");
		tweaks.Functions("BusyCursor", "wx/utils.h", "wxBeginBusyCursor", "wxEndBusyCursor", "wxIsBusy");
		// Classes that aren't wxObjects, which the hand-written Display, UIActionSimulator,
		// SingleInstanceChecker, and WindowDisabler call.
		tweaks.Class("wxDisplay", display => display.Plain().Only("wxDisplay", "GetCount", "GetFromPoint", "GetFromWindow", "GetGeometry", "GetClientArea", "GetName", "IsPrimary", "GetScaleFactor"));
		tweaks.Class("wxUIActionSimulator", simulator => simulator.Plain().Only("wxUIActionSimulator", "MouseMove", "MouseDown", "MouseUp", "MouseClick", "MouseDblClick", "KeyDown", "KeyUp", "Char", "Text", "Select"));
		tweaks.Class("wxSingleInstanceChecker", checker => checker.Plain().Only("wxSingleInstanceChecker", "Create", "IsAnotherRunning"));
		tweaks.Class("wxWindowDisabler").Plain();
		// The files the application opened last, on a menu, each item of which sends a menu event with
		// its id, from BaseId on. Loading and saving them takes a wxConfig, which WxKit doesn't bind.
		tweaks.Class("wxFileHistory", history => history.Owned().ParameterName("RemoveFileFromHistory", "i", "index"));
		// A window that shows a picture while the application starts, until it is clicked or, with
		// SplashScreenFlags.Timeout, the time is up.
		tweaks.ConstantEnum("SplashScreenFlags", "wxSPLASH_", isFlags: true, excludePrefixes: ["wxSPLASH_NO_"]);
		tweaks.Class("wxSplashScreen", splash => splash
			.ParameterEnum("wxSplashScreen", "splashStyle", "SplashScreenFlags")
			.ParameterEnum("GetSplashStyle", "return", "SplashScreenFlags")
			.ParameterName("wxSplashScreen", "splashStyle", "flags")
			.Rename("GetSplashStyle", "Flags")
			.ParameterMilliseconds("wxSplashScreen", "milliseconds")
			.ParameterName("wxSplashScreen", "milliseconds", "timeout")
			.ParameterMilliseconds("GetTimeout", "return"));
		// Windows that pop up over others, as a drop-down's list does. A transient one closes when it
		// loses the focus or the user clicks outside it, and then calls OnDismiss.
		tweaks.Class("wxPopupWindow", popup => popup
			.StylesPrefixed("PU")
			.ParameterEnum("wxPopupWindow", "flags", "PopupWindowStyle")
			.ParameterName("wxPopupWindow", "flags", "style")
			// Places the popup beside the rectangle at origin of size, as below a button, so it isn't
			// taken for Window's Position.
			.Rename("Position", "PlaceNear")
			.ParameterName("Position", "ptOrigin", "origin")
			.ParameterName("Position", "sizePopup", "size"));
		tweaks.Class("wxPopupTransientWindow", popup => popup
			.ParameterEnum("wxPopupTransientWindow", "flags", "PopupWindowStyle")
			.ParameterName("wxPopupTransientWindow", "flags", "style")
			.Director("OnDismiss"));
		// More classes that aren't wxObjects, which the hand-written RichToolTip, BusyInfo, and
		// AppProgressIndicator call.
		tweaks.Class("wxRichToolTip").Plain();
		tweaks.Class("wxBusyInfo").Plain();
		// wxWidgets' Pulse returns nothing, though its documentation says it returns a bool, so the
		// shim's own is called instead.
		tweaks.Class("wxAppProgressIndicator", indicator => indicator.Plain().Ignore("Pulse"));
		// The hand-written Timer, which makes a timer its own owner, so it sends its events to itself.
		tweaks.Class("wxTimer", timer => timer.InteropOnly().Only("wxTimer", "SetOwner", "Start", "StartOnce", "Stop", "IsRunning"));
	}
}
