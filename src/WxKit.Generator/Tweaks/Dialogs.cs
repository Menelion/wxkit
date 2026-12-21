namespace WxKit.Generator.Tweaks;

internal static class Dialogs {
	public static void Apply(Binding.Tweaks tweaks) {
		// wxMSW's wxDialog has no GetToolBar, though the documentation gives it one.
		// ShowWindowModal returns at once on macOS, so this event says when the dialog closes.
		tweaks.Class("wxDialog", dialog => dialog
			.Ignore("GetToolBar")
			.AddEvent("EVT_WINDOW_MODAL_DIALOG_CLOSED", "wxEVT_WINDOW_MODAL_DIALOG_CLOSED", "wxWindowModalDialogEvent", "WindowModalClosed", "Process a wxEVT_WINDOW_MODAL_DIALOG_CLOSED event (a dialog ShowWindowModal() showed has been closed). See wxWindowModalDialogEvent."));
		tweaks.Class("wxWindowModalDialogEvent");
		tweaks.Class("wxMessageDialog");
		foreach (string dialog in (string[])["wxTextEntryDialog", "wxPasswordEntryDialog", "wxFileDialog", "wxDirDialog", "wxProgressDialog", "wxSingleChoiceDialog", "wxMultiChoiceDialog", "wxNumberEntryDialog", "wxRichMessageDialog", "wxCredentialEntryDialog", "wxPropertySheetDialog", "wxWizard", "wxWizardPage", "wxWizardPageSimple"]) {
			tweaks.Class(dialog);
		}
		// Defined by the patch for wxWidgets/wxWidgets#27589.
		tweaks.Class("wxFileDialog").Style("wxFD_NO_ADD_TO_RECENT", "NoAddToRecent", "Don't add the chosen files to the documents Windows lists as recently used, as its dialog does otherwise, so that a portable application, for one, leaves no trace of them. It only has an effect on Windows.", 0x4000);
		tweaks.Class("wxDirDialog").Style("wxDD_NO_ADD_TO_RECENT", "NoAddToRecent", "Don't add the chosen folders to the documents Windows lists as recently used, as its dialog does otherwise. It only has an effect on Windows.", 0x4000);
		tweaks.Enum("wxFindReplaceFlags", "FindReplaceFlags", isFlags: true);
		tweaks.Enum("wxFindReplaceDialogStyles", "FindReplaceDialogStyle", isFlags: true);
		// The dialog uses its data while it exists, so WxKit owns it and the dialog keeps it alive.
		// GetData would wrap the same data a second time.
		tweaks.Class("wxFindReplaceData", data => data
			.Owned()
			.ParameterEnum("wxFindReplaceData", "flags", "wxFindReplaceFlags")
			.ParameterEnum("SetFlags", "flags", "wxFindReplaceFlags")
			.ParameterEnum("GetFlags", "return", "wxFindReplaceFlags"));
		tweaks.Class("wxFindReplaceDialog", dialog => dialog
			.KeepAlive("data")
			.Ignore("GetData")
			.ParameterEnum("wxFindReplaceDialog", "style", "wxFindReplaceDialogStyles")
			.AddEvent("EVT_FIND", "wxEVT_FIND", "wxFindDialogEvent", "FindRequested")
			.AddEvent("EVT_FIND_NEXT", "wxEVT_FIND_NEXT", "wxFindDialogEvent", "FindNextRequested")
			.AddEvent("EVT_FIND_REPLACE", "wxEVT_FIND_REPLACE", "wxFindDialogEvent", "ReplaceRequested")
			.AddEvent("EVT_FIND_REPLACE_ALL", "wxEVT_FIND_REPLACE_ALL", "wxFindDialogEvent", "ReplaceAllRequested")
			.AddEvent("EVT_FIND_CLOSE", "wxEVT_FIND_CLOSE", "wxFindDialogEvent", "FindClosed"));
		tweaks.Class("wxFindDialogEvent", findEvent => findEvent.ParameterEnum("GetFlags", "return", "wxFindReplaceFlags"));
		tweaks.Class("wxFontData", data => data.ValueObject().Property("ShowEffects", "GetEnableEffects", "EnableEffects").Property("RestrictSelection", "GetRestrictSelection", "RestrictSelection"));
		tweaks.Class("wxFontDialog");
		// ToString and FromString would hide object.ToString.
		tweaks.Class("wxColourData", data => data.ValueObject().Ignore("ToString", "FromString"));
		tweaks.Class("wxColourDialog", dialog => dialog.AddEvent("EVT_COLOUR_CHANGED", "wxEVT_COLOUR_CHANGED", "wxColourDialogEvent", "ColorChanged"));
		tweaks.Class("wxColourDialogEvent", e => e.Ignore("SetColour"));
		tweaks.ConstantEnum("ProgressDialogStyle", "wxPD_", isFlags: true);
		tweaks.Class("wxProgressDialog", dialog => dialog
			.InheritUnboundBases()
			.ParameterEnum("wxProgressDialog", "style", "ProgressDialogStyle")
			.ParameterName("Update", "newmsg", "message")
			.ParameterName("Pulse", "newmsg", "message")
			.Property("IsCanceled", "WasCancelled")
			.Property("IsSkipped", "WasSkipped")
			.Property("Maximum", "GetRange", "SetRange"));
		// wxWidgets makes it from its generic message dialog, so it is no MessageDialog.
		tweaks.Class("wxRichMessageDialog", dialog => dialog
			.Bases("wxDialog")
			.Borrow("wxMessageDialog", "wxMessageDialogBase")
			.ParameterEnum("wxRichMessageDialog", "style", "MessageDialogStyle")
			.ParameterEnum("GetMessageDialogStyle", "return", "MessageDialogStyle")
			.ParameterEnum("SetFooterIcon", "icon", "MessageDialogStyle")
			.ParameterEnum("GetFooterIcon", "return", "MessageDialogStyle"));
		tweaks.Class("wxCredentialEntryDialog").Ignore("SetUser", "SetPassword");
		tweaks.Class("wxWizardPage").NoConstructors();
		tweaks.Class("wxWizardPageSimple", page => page
			.Internal("SetNext", "SetPrev")
			.NullableParameter("SetNext", "next")
			.NullableParameter("SetPrev", "prev"));
		foreach (string dialog in (string[])["wxMessageDialog", "wxRichMessageDialog"]) tweaks.Class(dialog).Internal("GetYesLabel", "GetNoLabel", "GetCancelLabel").Ignore("SetYesNoLabels", "SetYesNoCancelLabels", "SetOKCancelLabels");
		tweaks.ConstantEnumOf("WizardBitmapPlacement", isFlags: true, "wxWIZARD_VALIGN_TOP", "wxWIZARD_VALIGN_CENTRE", "wxWIZARD_VALIGN_BOTTOM", "wxWIZARD_HALIGN_LEFT", "wxWIZARD_HALIGN_CENTRE", "wxWIZARD_HALIGN_RIGHT", "wxWIZARD_TILE");
		tweaks.Class("wxWizard", wizard => wizard
			.ParameterEnum("SetBitmapPlacement", "placement", "WizardBitmapPlacement")
			.ParameterEnum("GetBitmapPlacement", "return", "WizardBitmapPlacement"));
		tweaks.Class("wxWizardEvent").Rename("GetDirection", "IsForward");
		tweaks.ConstantEnumOf("DialogButtons", isFlags: true, "wxOK", "wxCANCEL", "wxYES", "wxNO", "wxAPPLY", "wxCLOSE", "wxHELP", "wxNO_DEFAULT");
		tweaks.ConstantEnumOf("PropertySheetStyle", isFlags: true, "wxPROPSHEET_DEFAULT", "wxPROPSHEET_NOTEBOOK", "wxPROPSHEET_TOOLBOOK", "wxPROPSHEET_CHOICEBOOK", "wxPROPSHEET_LISTBOOK", "wxPROPSHEET_BUTTONTOOLBOOK", "wxPROPSHEET_TREEBOOK", "wxPROPSHEET_SHRINKTOFIT");
		// Nothing would own the sizer SetInnerSizer is given.
		tweaks.Class("wxPropertySheetDialog", sheet => sheet
			.Ignore("SetInnerSizer", "AddBookCtrl", "CreateBookCtrl")
			.ParameterEnum("CreateButtons", "flags", "DialogButtons")
			.ParameterEnum("SetSheetStyle", "style", "PropertySheetStyle")
			.ParameterEnum("GetSheetStyle", "return", "PropertySheetStyle"));
	}
}
