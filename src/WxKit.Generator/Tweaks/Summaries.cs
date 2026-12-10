namespace WxKit.Generator.Tweaks;

// What the interface headers don't say of members WxKit binds, which every public member needs,
// as the build fails on one without a summary. A member the headers describe keeps their words,
// so these only fill gaps, such as an overload they leave undocumented. A property is named by its
// getter, and a constructor by its class.
internal static class Summaries {
	public static void Apply(Binding.Tweaks tweaks) {
		tweaks.Class("wxGraphicsObject").Summary("IsNull", "Whether the object is empty, with nothing to draw with, as a pen or brush of a null one is.");
		tweaks.Class("wxGraphicsPath").Summary("Contains", "Whether the point is inside the path, as the fill mode says, when the path is filled.");
		tweaks.Class("wxChoice").Summary("IsSorted", "Whether the control sorts its items alphabetically, as ChoiceStyle.Sort makes it.");
		tweaks.Class("wxListBox").Summary("SetStringSelection", "Selects the item with the text, or with select false deselects it, and returns false when no item has the text.");
		tweaks.Class("wxGenericDirCtrl").Summary("ShowHidden", "Shows the hidden files and folders, or hides them.");
		tweaks.Class("wxPickerBase", picker => picker
			.Summary("UpdatePickerFromTextCtrl", "Sets the picker's value from its text control's text, as it does when the text changes.")
			.Summary("UpdateTextCtrlFromPicker", "Sets the text of the picker's text control from the picker's value, as it does when the value changes."));
		tweaks.Class("wxDataViewEvent").Summary("GetDragFlags", "Whether a drag the event starts can move the item as well as copy it, and which it does by default.");
		tweaks.Class("wxFrame", frame => frame
			.Summary("PushStatusText", "Shows text in a field of the status bar, and keeps what the field showed, which PopStatusText shows again.")
			.Summary("PopStatusText", "Shows the text a field of the status bar showed before the last PushStatusText."));
		tweaks.Class("wxMenuBar", menuBar => menuBar
			.Summary("GetFrame", "The frame the menu bar is on, or null when it is on none.")
			.Summary("IsAttached", "Whether the menu bar is on a frame."));
		// The window's bounds come with an event only as the user moves or sizes it, on Windows.
		tweaks.Class("wxMoveEvent").Summary("GetRect", "In a Moving event, which only Windows sends, the bounds the window is moving to, in screen coordinates. It is empty in the other move events, whose Position is where the window is.");
		tweaks.Class("wxSizeEvent").Summary("GetRect", "In a SizeChanging event, which only Windows sends, the bounds the window is being sized to, in screen coordinates, which a handler can set to other bounds. It is empty in a SizeChanged event, whose Size is the window's.");
		// RichMessageDialog has MessageDialog's members, through the base the two share.
		foreach (string dialog in (string[])["wxMessageDialog", "wxRichMessageDialog"]) {
			tweaks.Class(dialog, messageDialog => messageDialog
				.Summary("GetCaption", "The dialog's title.")
				.Summary("GetMessage", "The message the dialog shows.")
				.Summary("GetExtendedMessage", "More text, shown below the message and less prominently, or empty for none.")
				.Summary("GetMessageDialogStyle", "The buttons, the icon, and the other choices the dialog was made with.")
				.Summary("GetEffectiveIcon", "The icon the dialog shows: the one its style names, or, when it names none, a question mark for a dialog with Yes and No buttons and an information icon otherwise.")
				.Summary("HasCustomLabels", "Whether any button has a label of the application's own, from SetYesNoLabels or the other members that set them.")
				.Summary("GetOKLabel", "The OK button's label: the application's own, or the standard one.")
				.Summary("GetCancelLabel", "The Cancel button's label: the application's own, or the standard one.")
				.Summary("GetYesLabel", "The Yes button's label: the application's own, or the standard one.")
				.Summary("GetNoLabel", "The No button's label: the application's own, or the standard one.")
				.Summary("GetHelpLabel", "The Help button's label: the application's own, or the standard one."));
		}
		tweaks.Class("wxProgressDialog").Summary("wxProgressDialog", "Creates a progress dialog with a title, a message, and the value at which the work is done, and shows it.");
		tweaks.Class("wxPrintDialog").Summary("wxPrintDialog", "Creates a print dialog that starts with the settings of data, such as the printer and the paper.");
		tweaks.Class("wxPrintData", data => data
			.Summary("GetFilename", "The file to print to, when PrintMode is File.")
			.Summary("GetPrintMode", "Where printing goes: to a printer, a file, a preview, or a stream."));
		tweaks.Class("wxScrolledWindow", scrolled => scrolled
			.Summary("GetScaleX", "How much the horizontal coordinates of drawing are scaled by, as SetScale sets them.")
			.Summary("GetScaleY", "How much the vertical coordinates of drawing are scaled by, as SetScale sets them.")
			.Summary("GetTargetWindow", "The window that scrolls, which is this one unless it is set to another, such as a child the content is drawn in.")
			.Summary("GetTargetRect", "The part of the target window that scrolls, or an empty rectangle for all of it.")
			.Summary("AdjustScrollbars", "Fits the scroll bars to the window's size and its virtual size again, as it does when either changes.")
			.Summary("CalcScrolledPosition", "Turns a position in the content, as if nothing were scrolled, into one in the window, where scrolling has moved it.")
			.Summary("CalcUnscrolledPosition", "Turns a position in the window into one in the content, as if nothing were scrolled, such as where the mouse is.")
			.Summary("GetScrollLines", "How many scroll units the content is, in that direction.")
			.Summary("GetScrollPageSize", "How many scroll units a page scrolls, in that direction.")
			.Summary("SetScrollPageSize", "Sets how many scroll units a page scrolls, in that direction."));
		tweaks.Class("wxToolBarToolBase", tool => tool
			.Summary("GetId", "The tool's id, which its events and the toolbar's members that find a tool take.")
			.Summary("GetKind", "Whether the tool is a normal button, a check button, which stays pressed until pressed again, or a radio button, one of a group of which one is pressed.")
			.Summary("GetLabel", "The tool's label, shown below or beside its bitmap when the toolbar shows text.")
			.Summary("GetNormalBitmap", "The tool's bitmap.")
			.Summary("GetDisabledBitmap", "The bitmap shown while the tool is disabled, or null for one made from its bitmap.")
			.Summary("GetControl", "The control the tool is, or null when it is a button or a separator.")
			.Summary("CanBeToggled", "Whether the tool is a check or radio button, which stays pressed.")
			.Summary("IsButton", "Whether the tool is a button, rather than a control or a separator.")
			.Summary("IsControl", "Whether the tool is a control.")
			.Summary("IsSeparator", "Whether the tool is a separator, or a stretchable space.")
			.Summary("IsStretchableSpace", "Whether the tool is a stretchable space, which takes the room the other tools leave."));
	}
}
