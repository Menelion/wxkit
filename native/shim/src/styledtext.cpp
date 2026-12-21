#include "shim.h"

#include <wx/stc/stc.h>

namespace {

// From Scintilla.h, which wxWidgets doesn't put on its include path.
constexpr int CopyTextMessage = 2420;
constexpr int ChangeInsertionMessage = 2672;
constexpr int MarginGetTextMessage = 2531;
constexpr int MarginSetStylesMessage = 2534;
constexpr int MarginGetStylesMessage = 2535;
constexpr int AnnotationGetTextMessage = 2541;
constexpr int AnnotationSetStylesMessage = 2544;
constexpr int AnnotationGetStylesMessage = 2545;

wxStyledTextCtrl* Editor(wxk_Window* window) {
	return static_cast<wxStyledTextCtrl*>(wxk::Unwrap(window));
}

void SendText(wxk_Window* window, int message, const char16_t* text, size_t length) {
	// The string owns the buffer utf8_str gives.
	const wxString string = wxk::FromUtf16(text, length);
	const wxScopedCharBuffer bytes = string.utf8_str();
	Editor(window)->SendMsg(message, bytes.length(), reinterpret_cast<wxIntPtr>(bytes.data()));
}

} // namespace

WXK_FUNCTION(int32_t) wxk_StyledTextCtrl_FindRange(wxk_Window* control, int32_t minPosition, int32_t maxPosition, const char16_t* text, size_t textLength, int32_t flags, int32_t* end) noexcept {
	return wxk::Guard<int32_t>(-1, [&] { return Editor(control)->FindText(minPosition, maxPosition, wxk::FromUtf16(text, textLength), flags, end); });
}

WXK_FUNCTION(void) wxk_StyledTextCtrl_CopyText(wxk_Window* control, const char16_t* text, size_t textLength) noexcept {
	wxk::Guard([&] { SendText(control, CopyTextMessage, text, textLength); });
}

WXK_FUNCTION(void) wxk_StyledTextCtrl_ChangeInsertion(wxk_Window* control, const char16_t* text, size_t textLength) noexcept {
	wxk::Guard([&] { SendText(control, ChangeInsertionMessage, text, textLength); });
}

WXK_FUNCTION(int32_t) wxk_StyledTextCtrl_GetLineTextLength(wxk_Window* control, uint8_t margin, int32_t line) noexcept {
	return wxk::Guard<int32_t>(0, [&] {
		return static_cast<int32_t>(Editor(control)->SendMsg(margin != 0 ? MarginGetTextMessage : AnnotationGetTextMessage, line));
	});
}

WXK_FUNCTION(void) wxk_StyledTextCtrl_GetLineStyles(wxk_Window* control, uint8_t margin, int32_t line, uint8_t* styles) noexcept {
	wxk::Guard([&] {
		Editor(control)->SendMsg(margin != 0 ? MarginGetStylesMessage : AnnotationGetStylesMessage, line, reinterpret_cast<wxIntPtr>(styles));
	});
}

WXK_FUNCTION(void) wxk_StyledTextCtrl_SetLineStyles(wxk_Window* control, uint8_t margin, int32_t line, const uint8_t* styles) noexcept {
	wxk::Guard([&] {
		Editor(control)->SendMsg(margin != 0 ? MarginSetStylesMessage : AnnotationSetStylesMessage, line, reinterpret_cast<wxIntPtr>(styles));
	});
}
