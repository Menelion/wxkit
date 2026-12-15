#include "shim.h"

#include <wx/hyperlink.h>

WXK_FUNCTION(wxk_Window*) wxk_HyperlinkCtrl_Create(wxk_Window* parent, int32_t id, const char16_t* label, size_t labelLength, const char16_t* url, size_t urlLength, wxk_Point position, wxk_Size size, int64_t style) noexcept {
	return wxk::Guard<wxk_Window*>(nullptr, [&] {
		const wxString text = wxk::FromUtf16(label, labelLength);
		const wxString address = wxk::FromUtf16(url, urlLength);
		// wxMSW's link keeps no address when given none, unlike the generic and GTK ones.
		wxWindow* created = new wxHyperlinkCtrl(static_cast<wxWindow*>(wxk::Unwrap(parent)), static_cast<int>(id), text, address.empty() ? text : address, wxk::FromPoint(position), wxk::FromSize(size), static_cast<long>(style));
		return wxk::Wrap(created);
	});
}
