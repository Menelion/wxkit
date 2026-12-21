namespace WxKit.Generator.Tweaks;

internal static class Libraries {
	public static void Apply(Binding.Tweaks tweaks) {
		StyledText.Apply(tweaks);
		tweaks.ConstantClassOf("StyledText", "wxSTC_", exclude: ["wxSTC_TIME_FOREVER", "wxSTC_WEIGHT_", "wxSTC_FONT_SIZE_MULTIPLIER", "wxSTC_START", "wxSTC_OPTIONAL_START", "wxSTC_LEXER_START", "wxSTC_EFF_QUALITY_MASK"], leadingWords: Binding.StyledTextWords.LexerPrefixes);
		tweaks.Class("wxStyledTextCtrl", stc => stc
			.MixinBase("wxTextEntry", "wxTextEntryBase")
			.AddEvent("EVT_STC_AUTOCOMP_CANCELLED", "wxEVT_STC_AUTOCOMP_CANCELLED", "wxStyledTextEvent", "AutoCompleteCanceled")
			.AddEvent("EVT_STC_AUTOCOMP_CHAR_DELETED", "wxEVT_STC_AUTOCOMP_CHAR_DELETED", "wxStyledTextEvent", "AutoCompleteCharDeleted")
			.AddEvent("EVT_STC_AUTOCOMP_COMPLETED", "wxEVT_STC_AUTOCOMP_COMPLETED", "wxStyledTextEvent", "AutoCompleteCompleted")
			.AddEvent("EVT_STC_AUTOCOMP_SELECTION", "wxEVT_STC_AUTOCOMP_SELECTION", "wxStyledTextEvent", "AutoCompleteSelected")
			.AddEvent("EVT_STC_AUTOCOMP_SELECTION_CHANGE", "wxEVT_STC_AUTOCOMP_SELECTION_CHANGE", "wxStyledTextEvent", "AutoCompleteSelectionChanged")
			.AddEvent("EVT_STC_CALLTIP_CLICK", "wxEVT_STC_CALLTIP_CLICK", "wxStyledTextEvent", "CallTipClick")
			.AddEvent("EVT_STC_CHANGE", "wxEVT_STC_CHANGE", "wxStyledTextEvent", "TextChanged")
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
			.AddEvent("EVT_STC_HOTSPOT_RELEASE_CLICK", "wxEVT_STC_HOTSPOT_RELEASE_CLICK", "wxStyledTextEvent", "HotSpotReleased")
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
			// wxTextEntry members it doesn't implement, and a hint, which stops its value being set.
			.Ignore("SetHint", "GetHint", "SetMaxLength", "AutoComplete", "AutoCompleteFileNames", "AutoCompleteDirectories", "ForceUpper", "GetMargins")
			.IgnoreOverload("SetMargins", "pt", "const wxPoint &")
			.IgnoreOverload("SetMargins", "top", "wxCoord")
			.Ignore("AddTextRaw", "AppendTextRaw", "InsertTextRaw", "ReplaceSelectionRaw", "ReplaceTargetRaw", "ReplaceTargetRERaw", "SetTextRaw"));
		tweaks.Class("wxStyledTextEvent", e => e
			.Ignore("GetAlt", "GetControl", "GetShift")
			// Scintilla numbers the modifier keys its own way.
			.Internal("GetModifiers")
			.ParameterEnum("GetDragFlags", "return", "DragFlags")
			.ParameterEnum("SetDragFlags", "flags", "DragFlags"));
		tweaks.Enum("wxWebViewBrowsingDataTypes", "WebViewBrowsingDataTypes", isFlags: true);
		tweaks.Enum("wxWebViewPrintFlags", "WebViewPrintFlags", isFlags: true);
		tweaks.Enum("wxWebViewFindFlags", "WebViewFindFlags", isFlags: true);
		tweaks.Class("wxWebView", web => web
			.NoConstructors()
			.Ignore("New", "Create", "NewConfiguration", "RegisterFactory", "GetBackendVersionInfo", "IsBackendAvailable", "LoadURL", "GetCurrentURL", "SetPage", "RunScript", "RunScriptAsync", "GetNativeBackend", "RegisterHandler", "GetPageSource", "GetPageText", "GetSelectedSource", "GetSelectedText")
			.Property("Title", "GetCurrentTitle")
			.Property("IsContextMenuEnabled", "IsContextMenuEnabled", "EnableContextMenu")
			.Property("IsAccessToDevToolsEnabled", "IsAccessToDevToolsEnabled", "EnableAccessToDevTools")
			.Property("AreBrowserAcceleratorKeysEnabled", "AreBrowserAcceleratorKeysEnabled", "EnableBrowserAcceleratorKeys")
			.ParameterName("PrintToPDF", "filePath", "fileName")
			.Internal("GetZoomFactor", "SetZoomFactor")
			.ParameterEnum("ClearBrowsingData", "types", "WebViewBrowsingDataTypes")
			.ParameterEnum("Print", "flags", "WebViewPrintFlags")
			.Event("EVT_WEBVIEW_CREATED", "Created")
			.Event("EVT_WEBVIEW_NAVIGATING", "Navigating")
			.Event("EVT_WEBVIEW_NAVIGATED", "Navigated")
			.Event("EVT_WEBVIEW_LOADED", "Loaded")
			.Event("EVT_WEBVIEW_ERROR", "NavigationFailed")
			.Event("EVT_WEBVIEW_NEWWINDOW", "NewWindowRequested")
			.IgnoreEvent("EVT_WEBVIEW_NEWWINDOW_FEATURES")
			.Event("EVT_WEBVIEW_WINDOW_CLOSE_REQUESTED", "WindowCloseRequested")
			.Event("EVT_WEBVIEW_TITLE_CHANGED", "TitleChanged")
			.Event("EVT_WEBVIEW_FULLSCREEN_CHANGED", "FullScreenChanged")
			.Event("EVT_WEBVIEW_SCRIPT_MESSAGE_RECEIVED", "ScriptMessageReceived")
			.IgnoreEvent("EVT_WEBVIEW_SCRIPT_RESULT")
			.AddEvent("EVT_WEBVIEW_BROWSING_DATA_CLEARED", "wxEVT_WEBVIEW_BROWSING_DATA_CLEARED", "wxWebViewEvent", "BrowsingDataCleared", "Process a wxEVT_WEBVIEW_BROWSING_DATA_CLEARED event, generated when a ClearBrowsingData() operation completes. Use wxWebViewEvent::IsError() to check whether it succeeded.")
			.Event("EVT_WEBVIEW_PDF_SAVED", "PdfSaved")
			.Event("EVT_WEBVIEW_DOWNLOAD_REQUESTED", "DownloadRequested"));
		tweaks.Class("wxWebViewEvent", e => e.IgnoreEvent("EVT_WEBVIEW_NEWWINDOW_FEATURES").Ignore("GetTargetWindowFeatures").ParameterUri("GetURL", "return"));
	}
}
