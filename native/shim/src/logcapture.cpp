#include "shim.h"
#include "logcapture.h"

WXK_FUNCTION(wxk_LogCapture*) wxk_LogCapture_New(void) noexcept {
	return wxk::Guard<wxk_LogCapture*>(nullptr, [] { return reinterpret_cast<wxk_LogCapture*>(new wxk::LogCapture()); });
}

WXK_FUNCTION(wxk_String*) wxk_LogCapture_GetText(const wxk_LogCapture* capture) noexcept {
	if (capture == nullptr) return nullptr;
	return wxk::Guard<wxk_String*>(nullptr, [&] { return wxk::ToUtf16(reinterpret_cast<const wxk::LogCapture*>(capture)->Text()); });
}

WXK_FUNCTION(void) wxk_LogCapture_Delete(wxk_LogCapture* capture) noexcept {
	wxk::Guard([&] { delete reinterpret_cast<wxk::LogCapture*>(capture); });
}
