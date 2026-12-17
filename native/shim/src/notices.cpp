#include "shim.h"

#include <wx/appprogress.h>
#include <wx/busyinfo.h>
#include <wx/richtooltip.h>

WXK_FUNCTION(void) wxk_AppProgressIndicator_Pulse(wxk_AppProgressIndicator* indicator) noexcept {
	wxk::Guard([&] { wxk::Unwrap(indicator)->Pulse(); });
}

WXK_FUNCTION(void) wxk_RichToolTip_ShowForRect(wxk_RichToolTip* tip, wxk_Window* window, wxk_Rect rect) noexcept {
	wxk::Guard([&] {
		const wxRect area = wxk::FromRect(rect);
		wxk::Unwrap(tip)->ShowFor(static_cast<wxWindow*>(wxk::Unwrap(window)), &area);
	});
}

WXK_FUNCTION(wxk_BusyInfo*) wxk_BusyInfo_NewWithFlags(wxk_Window* parent, const char16_t* title, size_t titleLength, const char16_t* label, size_t labelLength, const wxk_Object* icon, wxk_Colour foreground, wxk_Colour background, int32_t alpha) noexcept {
	return wxk::Guard<wxk_BusyInfo*>(nullptr, [&] {
		wxBusyInfoFlags flags;
		flags.Parent(static_cast<wxWindow*>(wxk::Unwrap(parent))).Label(wxk::FromUtf16(label, labelLength));
		if (titleLength > 0) flags.Title(wxk::FromUtf16(title, titleLength));
		if (icon != nullptr) flags.Icon(wxk::ValueOf<wxIcon>(icon));
		if (foreground.valid != 0) flags.Foreground(wxk::FromColour(foreground));
		if (background.valid != 0) flags.Background(wxk::FromColour(background));
		if (alpha >= 0) flags.Transparency(static_cast<wxByte>(alpha));
		return reinterpret_cast<wxk_BusyInfo*>(new wxBusyInfo(flags));
	});
}

WXK_FUNCTION(wxk_Window*) wxk_BusyInfo_GetNewWindow() noexcept {
	return wxk::Guard<wxk_Window*>(nullptr, [] { return wxk::Wrap(wxTopLevelWindows.GetLast()->GetData()); });
}
