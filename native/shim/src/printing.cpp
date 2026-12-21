#include "shim.h"

#include <wx/print.h>
#include <wx/prntbase.h>

namespace {

// Print leaves the last error as it was when a dialog is canceled or there's no printer.
constexpr auto unset = static_cast<wxPrinterError>(-1);

struct LastError : wxPrinterBase {
	static void Unset() { sm_lastError = unset; }
};

} // namespace

WXK_FUNCTION(int32_t) wxk_Printer_TryPrint(wxk_Object* printer, wxk_Window* parent, wxk_Object* printout, uint8_t prompt) noexcept {
	return wxk::Guard<int32_t>(-1, [&]() -> int32_t {
		LastError::Unset();
		if (static_cast<wxPrinter*>(wxk::Unwrap(printer))->Print(wxk::Unwrap(parent), static_cast<wxPrintout*>(wxk::Unwrap(printout)), prompt != 0)) return 1;
		const wxPrinterError error = wxPrinter::GetLastError();
		return error == wxPRINTER_CANCELLED || (error == unset && prompt != 0) ? 0 : -1;
	});
}

WXK_FUNCTION(wxk_Window*) wxk_PrintPreview_Show(wxk_Object* printout, wxk_Object* printoutForPrinting, wxk_Object* data, wxk_Window* parent, const char16_t* title, size_t titleLength, wxk_Size size) noexcept {
	return wxk::Guard<wxk_Window*>(nullptr, [&]() -> wxk_Window* {
		auto* preview = new wxPrintPreview(static_cast<wxPrintout*>(wxk::Unwrap(printout)), printoutForPrinting != nullptr ? static_cast<wxPrintout*>(wxk::Unwrap(printoutForPrinting)) : nullptr, data != nullptr ? static_cast<wxPrintDialogData*>(wxk::Unwrap(data)) : nullptr);
		// Deleting the preview deletes its printouts too.
		if (!preview->IsOk()) {
			delete preview;
			return nullptr;
		}
		auto* frame = new wxPreviewFrame(preview, wxk::Unwrap(parent), wxk::FromUtf16(title, titleLength), wxDefaultPosition, wxk::FromSize(size));
		frame->Initialize();
		frame->Show();
		return wxk::Wrap(static_cast<wxWindow*>(frame));
	});
}

WXK_FUNCTION(uint8_t) wxk_PrintDialogData_GetEnable(wxk_Object* data, int32_t part) noexcept {
	return wxk::Guard<uint8_t>(0, [&]() -> uint8_t {
		auto* dialogData = static_cast<wxPrintDialogData*>(wxk::Unwrap(data));
		switch (part) {
			case 0: return dialogData->GetEnablePrintToFile() ? 1 : 0;
			case 1: return dialogData->GetEnableSelection() ? 1 : 0;
			case 2: return dialogData->GetEnableCurrentPage() ? 1 : 0;
			case 3: return dialogData->GetEnablePageNumbers() ? 1 : 0;
			default: return dialogData->GetEnableHelp() ? 1 : 0;
		}
	});
}

WXK_FUNCTION(wxk_Size) wxk_PrintData_GetPaperSize(wxk_Object* data) noexcept {
	return wxk::Guard<wxk_Size>(wxk_Size{-1, -1}, [&]() -> wxk_Size { return wxk::ToSize(static_cast<wxPrintData*>(wxk::Unwrap(data))->GetPaperSize()); });
}
