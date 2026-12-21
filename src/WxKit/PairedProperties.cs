using WxKit.Interop;

namespace WxKit;

public unsafe partial class SplitterWindow {
	/// <summary>Where the sash is, in pixels from the left or the top. Setting it moves the sash and lays out the panes.</summary>
	public int SashPosition {
		get => WxKitNative.SplitterWindowGetSashPosition(Native);
		set => WxKitNative.SplitterWindowSetSashPosition(Native, value, 1);
	}
}

public unsafe partial class BookCtrlBase {
	/// <summary>
	/// The page that shows, or -1 when there is none. Setting it shows the page without raising
	/// the page changing and page changed events, as setting any control's selection does.
	/// </summary>
	public int SelectedIndex {
		get => WxKitNative.BookCtrlBaseGetSelection(Native);
		set => WxKitNative.BookCtrlBaseChangeSelection(Native, checked((nuint)value));
	}
}

public unsafe partial class InfoBar {
	/// <summary>When the bar has a Close button of its own, which <see cref="InfoBarCloseButton.Auto"/>, the default, gives it while it has no other buttons. Wraps ShowCloseButton.</summary>
	public InfoBarCloseButton CloseButton {
		get;
		set {
			WxKitNative.InfoBarShowCloseButton(Native, (int)value);
			field = value;
		}
	} = InfoBarCloseButton.Auto;

	/// <summary>The effect the info bar shows with. Wraps GetShowEffect and SetShowHideEffects.</summary>
	public ShowEffect ShowEffect {
		get => (ShowEffect)WxKitNative.InfoBarGetShowEffect(Native);
		set => WxKitNative.InfoBarSetShowHideEffects(Native, (int)value, WxKitNative.InfoBarGetHideEffect(Native));
	}

	/// <summary>The effect the info bar hides with. Wraps GetHideEffect and SetShowHideEffects.</summary>
	public ShowEffect HideEffect {
		get => (ShowEffect)WxKitNative.InfoBarGetHideEffect(Native);
		set => WxKitNative.InfoBarSetShowHideEffects(Native, WxKitNative.InfoBarGetShowEffect(Native), (int)value);
	}
}

public unsafe partial class PrintData {
	/// <summary>
	/// The size of the paper, in millimeters, which setting gives a custom paper size. Wraps
	/// GetPaperSize, which the interface headers leave out, and SetPaperSize.
	/// </summary>
	public Size PaperSize {
		get => WxKitNative.PrintDataGetPaperSize(Native);
		set => WxKitNative.PrintDataSetPaperSize(Native, value);
	}
}

public unsafe partial class Image {
	/// <summary>
	/// The color that is see-through where the image has no alpha, or null when it has no such
	/// color. Setting it gives the image a mask of that color, and setting null takes the mask away.
	/// </summary>
	public Color? MaskColor {
		get => WxKitNative.ImageHasMask(Native) == 0 ? null : new Color(WxKitNative.ImageGetMaskRed(Native), WxKitNative.ImageGetMaskGreen(Native), WxKitNative.ImageGetMaskBlue(Native));
		set {
			if (value is Color color) {
				WxKitNative.ImageSetMaskColour(Native, color.R, color.G, color.B);
			} else {
				WxKitNative.ImageSetMask(Native, 0);
			}
		}
	}

	/// <summary>Whether the image has a color that is see-through, which <see cref="MaskColor"/> is.</summary>
	public bool HasMask => WxKitNative.ImageHasMask(Native) != 0;
}

public unsafe partial class CalendarCtrl {
	/// <summary>The color of the text of the header, which names the days of the week.</summary>
	public Color? HeaderForegroundColor {
		get => Color.FromNative(WxKitNative.CalendarCtrlGetHeaderColourFg(Native));
		set => WxKitNative.CalendarCtrlSetHeaderColours(Native, Color.ToNative(value), WxKitNative.CalendarCtrlGetHeaderColourBg(Native));
	}

	/// <summary>The color behind the header, which names the days of the week.</summary>
	public Color? HeaderBackgroundColor {
		get => Color.FromNative(WxKitNative.CalendarCtrlGetHeaderColourBg(Native));
		set => WxKitNative.CalendarCtrlSetHeaderColours(Native, WxKitNative.CalendarCtrlGetHeaderColourFg(Native), Color.ToNative(value));
	}

	/// <summary>The color of the text of the selected date.</summary>
	public Color? HighlightForegroundColor {
		get => Color.FromNative(WxKitNative.CalendarCtrlGetHighlightColourFg(Native));
		set => WxKitNative.CalendarCtrlSetHighlightColours(Native, Color.ToNative(value), WxKitNative.CalendarCtrlGetHighlightColourBg(Native));
	}

	/// <summary>The color behind the selected date.</summary>
	public Color? HighlightBackgroundColor {
		get => Color.FromNative(WxKitNative.CalendarCtrlGetHighlightColourBg(Native));
		set => WxKitNative.CalendarCtrlSetHighlightColours(Native, WxKitNative.CalendarCtrlGetHighlightColourFg(Native), Color.ToNative(value));
	}

	/// <summary>The color of the text of holidays.</summary>
	public Color? HolidayForegroundColor {
		get => Color.FromNative(WxKitNative.CalendarCtrlGetHolidayColourFg(Native));
		set => WxKitNative.CalendarCtrlSetHolidayColours(Native, Color.ToNative(value), WxKitNative.CalendarCtrlGetHolidayColourBg(Native));
	}

	/// <summary>The color behind holidays.</summary>
	public Color? HolidayBackgroundColor {
		get => Color.FromNative(WxKitNative.CalendarCtrlGetHolidayColourBg(Native));
		set => WxKitNative.CalendarCtrlSetHolidayColours(Native, WxKitNative.CalendarCtrlGetHolidayColourFg(Native), Color.ToNative(value));
	}
}

/// <summary>Which pages to print, as <see cref="PrintDialogData.PrintRange"/> gives it.</summary>
public enum PrintRange {
	/// <summary>Every page.</summary>
	AllPages,
	/// <summary>The pages from <see cref="PrintDialogData.FromPage"/> to <see cref="PrintDialogData.ToPage"/>.</summary>
	SomePages,
	/// <summary>What is selected, as the application understands it.</summary>
	Selection,
	/// <summary>The current page.</summary>
	CurrentPage,
}

public unsafe partial class PrintDialogData {
	/// <summary>Which pages to print, all of them by default.</summary>
	public PrintRange PrintRange {
		get {
			if (WxKitNative.PrintDialogDataGetAllPages(Native) != 0) return PrintRange.AllPages;
			if (WxKitNative.PrintDialogDataGetSelection(Native) != 0) return PrintRange.Selection;
			if (WxKitNative.PrintDialogDataGetCurrentPage(Native) != 0) return PrintRange.CurrentPage;
			return PrintRange.SomePages;
		}
		set {
			switch (value) {
				case PrintRange.AllPages: WxKitNative.PrintDialogDataSetAllPages(Native, 1); break;
				case PrintRange.Selection: WxKitNative.PrintDialogDataSetSelection(Native, 1); break;
				case PrintRange.CurrentPage: WxKitNative.PrintDialogDataSetCurrentPage(Native, 1); break;
				case PrintRange.SomePages:
					// Clearing the other modes leaves the FromPage to ToPage range.
					WxKitNative.PrintDialogDataSetAllPages(Native, 0);
					WxKitNative.PrintDialogDataSetSelection(Native, 0);
					WxKitNative.PrintDialogDataSetCurrentPage(Native, 0);
					break;
				default: throw new ArgumentOutOfRangeException(nameof(value));
			}
		}
	}

	/// <summary>Whether the dialog lets the user print to a file.</summary>
	public bool AllowPrintToFile {
		get => WxKitNative.PrintDialogDataGetEnable(Native, 0) != 0;
		set => WxKitNative.PrintDialogDataEnablePrintToFile(Native, value ? (byte)1 : (byte)0);
	}

	/// <summary>Whether the dialog lets the user print only what is selected.</summary>
	public bool AllowSelection {
		get => WxKitNative.PrintDialogDataGetEnable(Native, 1) != 0;
		set => WxKitNative.PrintDialogDataEnableSelection(Native, value ? (byte)1 : (byte)0);
	}

	/// <summary>Whether the dialog lets the user print only the current page.</summary>
	public bool AllowCurrentPage {
		get => WxKitNative.PrintDialogDataGetEnable(Native, 2) != 0;
		set => WxKitNative.PrintDialogDataEnableCurrentPage(Native, value ? (byte)1 : (byte)0);
	}

	/// <summary>Whether the dialog lets the user choose which pages to print.</summary>
	public bool AllowPageNumbers {
		get => WxKitNative.PrintDialogDataGetEnable(Native, 3) != 0;
		set => WxKitNative.PrintDialogDataEnablePageNumbers(Native, value ? (byte)1 : (byte)0);
	}

	/// <summary>Whether the dialog has a Help button.</summary>
	public bool ShowHelp {
		get => WxKitNative.PrintDialogDataGetEnable(Native, 4) != 0;
		set => WxKitNative.PrintDialogDataEnableHelp(Native, value ? (byte)1 : (byte)0);
	}
}
