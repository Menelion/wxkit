namespace WxKit.Generator.Tweaks;

internal static class Printing {
	public static void Apply(Binding.Tweaks tweaks) {
		foreach (string data in (string[])["wxPrintData", "wxPrintDialogData", "wxPageSetupDialogData"]) tweaks.Class(data, value => value.ValueObject());
		tweaks.ConstantEnum("PrintQuality", "wxPRINT_QUALITY_");
		tweaks.Enum("wxPaperSize", "PaperKind");
		foreach (string data in (string[])["wxPrintData", "wxPrintDialogData"]) tweaks.Class(data, value => value.Property("Copies", "GetNoCopies", "SetNoCopies"));
		tweaks.Class("wxPrintData", data => data
			.ParameterEnum("GetQuality", "return", "PrintQuality")
			.ParameterEnum("SetQuality", "quality", "PrintQuality")
			.Property("PaperKind", "GetPaperId", "SetPaperId")
			.Property("IsColor", "GetColour", "SetColour")
			// The interface headers leave out its paper size getter.
			.Internal("SetPaperSize"));
		tweaks.Class("wxPageSetupDialogData").Property("PaperKind", "GetPaperId", "SetPaperId");
		foreach (string part in (string[])["Help", "Margins", "Orientation", "Paper", "Printer"]) tweaks.Class("wxPageSetupDialogData").Property((part == "Help" ? "Show" : "Allow") + part, "GetEnable" + part, "Enable" + part);
		// The interface headers leave out these getters.
		tweaks.Class("wxPrintDialogData").Internal("EnablePrintToFile", "EnableSelection", "EnableCurrentPage", "EnablePageNumbers", "EnableHelp");
		tweaks.Class("wxPrintDialogData").Internal("GetAllPages", "SetAllPages", "GetSelection", "SetSelection", "GetCurrentPage", "SetCurrentPage").Ignore("GetSpecifiedPages");
		tweaks.Class("wxPrinter", value => value.Owned());
		foreach (string owned in (string[])["wxPrintDialog", "wxPageSetupDialog"]) tweaks.Class(owned, value => value.Owned().Internal("ShowModal"));
		// wxWidgets leaves the last printing's error there when it gives up early, so WxKit's Print is a shim function.
		tweaks.Class("wxPrinter").Ignore("Print", "GetLastError");
		// The base starts each copy's document before OnBeginDocument and ends it after OnEndDocument.
		tweaks.Class("wxPrintout", printout => printout
			.Property("PageSizeInMillimeters", "GetPageSizeMM")
			.Property("PageSizeInPixels", "GetPageSizePixels")
			.Property("PaperRectInPixels", "GetPaperRectPixels")
			.Property("PrinterPpi", "GetPPIPrinter")
			.Property("ScreenPpi", "GetPPIScreen")
			.Owned()
			.Internal("wxPrintout", "GetDC")
			.InternalDirector("OnPrintPage", "HasPage", "GetPageInfo", "OnPreparePrinting", "OnBeginPrinting", "OnEndPrinting", "OnBeginDocument", "OnEndDocument")
			.DirectorAfterBase("OnBeginDocument")
			.DirectorBeforeBase("OnEndDocument")
			.Ignore("GetPageInfo", "GetPagesInfo", "HasPage", "OnBeginDocument", "OnEndDocument", "OnBeginPrinting", "OnEndPrinting", "OnPreparePrinting", "OnPrintPage", "GetPreview"));
	}
}
