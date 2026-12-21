#include "shim.h"

#include <wx/msgdlg.h>

namespace {

// wxWidgets only sets these labels in pairs, and a label read back and set again has its mnemonic converted twice.
struct Labels : wxMessageDialogBase {
	static void Set(wxMessageDialogBase* dialog, int32_t button, const wxString& label) {
		const wxString& current = button == 0 ? (dialog->*&Labels::GetCustomYesLabel)() : button == 1 ? (dialog->*&Labels::GetCustomNoLabel)() : (dialog->*&Labels::GetCustomCancelLabel)();
		(dialog->*&Labels::DoSetCustomLabel)(const_cast<wxString&>(current), label);
	}
};

} // namespace

WXK_FUNCTION(void) wxk_MessageDialog_SetLabel(wxk_Window* dialog, int32_t button, const char16_t* label, size_t labelLength) noexcept {
	wxk::Guard([&] { Labels::Set(static_cast<wxMessageDialogBase*>(wxk::Unwrap(dialog)), button, wxk::FromUtf16(label, labelLength)); });
}
