namespace WxKit.Generator.Tweaks;

// The styled text control and the web view, each in a wxWidgets library of its own, linked only by
// an application that uses it.
internal static class Libraries {
	public static void Apply(Binding.Tweaks tweaks) {
		// The styled text control, Scintilla, which is wxWidgets's stc library. The interface headers
		// give it wxTextEntry's members, which it has through wxTextEntryBase, and document its events
		// on wxStyledTextEvent. Its constants are enums, in StyledText.cs, but for each lexer's
		// styles and a few numbers, which are StyledText's ints, as Scintilla takes them.
		StyledText.Apply(tweaks);
		// Each lexer's styles are named for the lexer, such as PythonWord, rather than Scintilla's
		// code for it, P. Left out are the numbers WxKit takes as other types, such as times and
		// weights, and the bounds of the messages for SendMsg, which WxKit doesn't bind.
		tweaks.ConstantClassOf("StyledText", "wxSTC_", exclude: ["wxSTC_TIME_FOREVER", "wxSTC_WEIGHT_", "wxSTC_FONT_SIZE_MULTIPLIER", "wxSTC_START", "wxSTC_OPTIONAL_START", "wxSTC_LEXER_START", "wxSTC_EFF_QUALITY_MASK"], leadingWords: Binding.StyledTextWords.LexerPrefixes);
		tweaks.Class("wxStyledTextCtrl", stc => stc
			.MixinBase("wxTextEntry", "wxTextEntryBase")
			.AddEvent("EVT_STC_AUTOCOMP_CANCELLED", "wxEVT_STC_AUTOCOMP_CANCELLED", "wxStyledTextEvent", "AutoCompleteCanceled")
			.AddEvent("EVT_STC_AUTOCOMP_CHAR_DELETED", "wxEVT_STC_AUTOCOMP_CHAR_DELETED", "wxStyledTextEvent", "AutoCompleteCharDeleted")
			.AddEvent("EVT_STC_AUTOCOMP_COMPLETED", "wxEVT_STC_AUTOCOMP_COMPLETED", "wxStyledTextEvent", "AutoCompleteCompleted")
			.AddEvent("EVT_STC_AUTOCOMP_SELECTION", "wxEVT_STC_AUTOCOMP_SELECTION", "wxStyledTextEvent", "AutoCompleteSelected")
			.AddEvent("EVT_STC_AUTOCOMP_SELECTION_CHANGE", "wxEVT_STC_AUTOCOMP_SELECTION_CHANGE", "wxStyledTextEvent", "AutoCompleteSelectionChanged")
			.AddEvent("EVT_STC_CALLTIP_CLICK", "wxEVT_STC_CALLTIP_CLICK", "wxStyledTextEvent", "CallTipClick")
			.AddEvent("EVT_STC_CHANGE", "wxEVT_STC_CHANGE", "wxStyledTextEvent", "Changed")
			.AddEvent("EVT_STC_CHARADDED", "wxEVT_STC_CHARADDED", "wxStyledTextEvent", "CharAdded")
			.AddEvent("EVT_STC_CLIPBOARD_COPY", "wxEVT_STC_CLIPBOARD_COPY", "wxStyledTextEvent", "ClipboardCopying")
			.AddEvent("EVT_STC_CLIPBOARD_PASTE", "wxEVT_STC_CLIPBOARD_PASTE", "wxStyledTextEvent", "ClipboardPasting")
			.AddEvent("EVT_STC_DOUBLECLICK", "wxEVT_STC_DOUBLECLICK", "wxStyledTextEvent", "DoubleClick")
			.AddEvent("EVT_STC_DO_DROP", "wxEVT_STC_DO_DROP", "wxStyledTextEvent", "TextDropping")
			.AddEvent("EVT_STC_DRAG_OVER", "wxEVT_STC_DRAG_OVER", "wxStyledTextEvent", "DragOver")
			.AddEvent("EVT_STC_DWELLEND", "wxEVT_STC_DWELLEND", "wxStyledTextEvent", "DwellEnded")
			.AddEvent("EVT_STC_DWELLSTART", "wxEVT_STC_DWELLSTART", "wxStyledTextEvent", "DwellStarted")
			.AddEvent("EVT_STC_HOTSPOT_CLICK", "wxEVT_STC_HOTSPOT_CLICK", "wxStyledTextEvent", "HotSpotClick")
			.AddEvent("EVT_STC_HOTSPOT_DCLICK", "wxEVT_STC_HOTSPOT_DCLICK", "wxStyledTextEvent", "HotSpotDoubleClick")
			.AddEvent("EVT_STC_HOTSPOT_RELEASE_CLICK", "wxEVT_STC_HOTSPOT_RELEASE_CLICK", "wxStyledTextEvent", "HotSpotReleaseClick")
			.AddEvent("EVT_STC_INDICATOR_CLICK", "wxEVT_STC_INDICATOR_CLICK", "wxStyledTextEvent", "IndicatorClick")
			.AddEvent("EVT_STC_INDICATOR_RELEASE", "wxEVT_STC_INDICATOR_RELEASE", "wxStyledTextEvent", "IndicatorReleased")
			.AddEvent("EVT_STC_MACRORECORD", "wxEVT_STC_MACRORECORD", "wxStyledTextEvent", "MacroRecorded")
			.AddEvent("EVT_STC_MARGINCLICK", "wxEVT_STC_MARGINCLICK", "wxStyledTextEvent", "MarginClick")
			.AddEvent("EVT_STC_MARGIN_RIGHT_CLICK", "wxEVT_STC_MARGIN_RIGHT_CLICK", "wxStyledTextEvent", "MarginRightClick")
			.AddEvent("EVT_STC_MODIFIED", "wxEVT_STC_MODIFIED", "wxStyledTextEvent", "Modified")
			.AddEvent("EVT_STC_NEEDSHOWN", "wxEVT_STC_NEEDSHOWN", "wxStyledTextEvent", "ShowNeeded")
			.AddEvent("EVT_STC_PAINTED", "wxEVT_STC_PAINTED", "wxStyledTextEvent", "Painted")
			.AddEvent("EVT_STC_ROMODIFYATTEMPT", "wxEVT_STC_ROMODIFYATTEMPT", "wxStyledTextEvent", "ReadOnlyModifyAttempt")
			.AddEvent("EVT_STC_SAVEPOINTLEFT", "wxEVT_STC_SAVEPOINTLEFT", "wxStyledTextEvent", "SavePointLeft")
			.AddEvent("EVT_STC_SAVEPOINTREACHED", "wxEVT_STC_SAVEPOINTREACHED", "wxStyledTextEvent", "SavePointReached")
			.AddEvent("EVT_STC_START_DRAG", "wxEVT_STC_START_DRAG", "wxStyledTextEvent", "DragStarting")
			.AddEvent("EVT_STC_STYLENEEDED", "wxEVT_STC_STYLENEEDED", "wxStyledTextEvent", "StyleNeeded")
			.AddEvent("EVT_STC_UPDATEUI", "wxEVT_STC_UPDATEUI", "wxStyledTextEvent", "UIUpdated")
			.AddEvent("EVT_STC_USERLISTSELECTION", "wxEVT_STC_USERLISTSELECTION", "wxStyledTextEvent", "UserListSelected")
			.AddEvent("EVT_STC_ZOOM", "wxEVT_STC_ZOOM", "wxStyledTextEvent", "Zoomed")
			// wxTextEntry's members it has without their implementation, which do nothing, or with a
			// hint, stop its value from being set. Its own SetMargins, which takes a left and a right, stays.
			.Ignore("SetHint", "GetHint", "SetMaxLength", "AutoComplete", "AutoCompleteFileNames", "AutoCompleteDirectories", "ForceUpper", "GetMargins")
			.IgnoreOverload("SetMargins", "pt", "const wxPoint &")
			.IgnoreOverload("SetMargins", "top", "wxCoord")
			// UTF-8 versions of the string members, which .NET has no use for.
			.Ignore("AddTextRaw", "AppendTextRaw", "InsertTextRaw", "ReplaceSelectionRaw", "ReplaceTargetRaw", "ReplaceTargetRERaw", "SetTextRaw"));
		// The modifier keys are Modifiers, a KeyModifiers, as for a key or mouse event, and the drag
		// flags are DragFlags.
		tweaks.Class("wxStyledTextEvent", e => e
			.Ignore("GetAlt", "GetControl", "GetShift")
			// Scintilla numbers the modifier keys its own way, so Modifiers is written by hand, to convert them.
			.Internal("GetModifiers")
			.ParameterEnum("GetDragFlags", "return", "DragFlags")
			.ParameterEnum("SetDragFlags", "flags", "DragFlags"));
		// The web view, the system's browser engine. It is created in two steps, with a configuration
		// that says where its data goes, and pages and scripts are given to it through members of
		// WebView's own, which WebView.cs has.
		tweaks.Enum("wxWebViewBrowsingDataTypes", "WebViewBrowsingDataTypes", isFlags: true);
		tweaks.Enum("wxWebViewPrintFlags", "WebViewPrintFlags", isFlags: true);
		tweaks.Enum("wxWebViewFindFlags", "WebViewFindFlags", isFlags: true);
		tweaks.Class("wxWebView", web => web
			.NoConstructors()
			.Ignore("New", "Create", "NewConfiguration", "RegisterFactory", "GetBackendVersionInfo", "IsBackendAvailable", "LoadURL", "GetCurrentURL", "SetPage", "RunScript", "RunScriptAsync", "GetNativeBackend", "RegisterHandler")
			.Property("Title", "GetCurrentTitle")
			.Property("IsContextMenuEnabled", "IsContextMenuEnabled", "EnableContextMenu")
			.Property("IsAccessToDevToolsEnabled", "IsAccessToDevToolsEnabled", "EnableAccessToDevTools")
			.Property("AreBrowserAcceleratorKeysEnabled", "AreBrowserAcceleratorKeysEnabled", "EnableBrowserAcceleratorKeys")
			.Rename("PrintToPDF", "PrintToPdf")
			.ParameterName("PrintToPDF", "filePath", "fileName")
			// The zoom is a double, as WPF's is, in WebView.cs.
			.Internal("GetZoomFactor", "SetZoomFactor")
			.ParameterEnum("ClearBrowsingData", "types", "WebViewBrowsingDataTypes")
			.ParameterEnum("Print", "flags", "WebViewPrintFlags")
			.Event("EVT_WEBVIEW_CREATED", "Created")
			.Event("EVT_WEBVIEW_NAVIGATING", "Navigating")
			.Event("EVT_WEBVIEW_NAVIGATED", "Navigated")
			.Event("EVT_WEBVIEW_LOADED", "Loaded")
			.Event("EVT_WEBVIEW_ERROR", "NavigationFailed")
			.Event("EVT_WEBVIEW_NEWWINDOW", "NewWindowRequested")
			.Event("EVT_WEBVIEW_NEWWINDOW_FEATURES", "NewWindowFeatures")
			.Event("EVT_WEBVIEW_WINDOW_CLOSE_REQUESTED", "WindowCloseRequested")
			.Event("EVT_WEBVIEW_TITLE_CHANGED", "TitleChanged")
			.Event("EVT_WEBVIEW_FULLSCREEN_CHANGED", "FullScreenChanged")
			.Event("EVT_WEBVIEW_SCRIPT_MESSAGE_RECEIVED", "ScriptMessageReceived")
			// A script's result completes the task ExecuteScriptAsync returned, so it is no event of the view's.
			.IgnoreEvent("EVT_WEBVIEW_SCRIPT_RESULT")
			.AddEvent("EVT_WEBVIEW_BROWSING_DATA_CLEARED", "wxEVT_WEBVIEW_BROWSING_DATA_CLEARED", "wxWebViewEvent", "BrowsingDataCleared", "Process a wxEVT_WEBVIEW_BROWSING_DATA_CLEARED event, generated when a ClearBrowsingData() operation completes. Use wxWebViewEvent::IsError() to check whether it succeeded.")
			.Event("EVT_WEBVIEW_PDF_SAVED", "PdfSaved")
			.Event("EVT_WEBVIEW_DOWNLOAD_REQUESTED", "DownloadRequested"));
		// The address is a Uri, as WebView.Source is. A PdfSaved event's is the file's, a file: Uri.
		tweaks.Class("wxWebViewEvent", e => e.Ignore("GetTargetWindowFeatures").Rename("GetURL", "Url").ParameterUri("GetURL", "return"));
	}
}
