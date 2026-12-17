#include "shim.h"

#include <wx/artprov.h>
#include <wx/wfstream.h>
#include <wx/iconbndl.h>
#include <wx/toplevel.h>

namespace {

wxk_Object* Copy(const wxIconBundle& bundle) {
	wxObject* copy = new wxIconBundle(bundle);
	return reinterpret_cast<wxk_Object*>(copy);
}

const wxIconBundle& Bundle(const wxk_Object* bundle) {
	return wxk::ValueOf<wxIconBundle>(bundle);
}

} // namespace

WXK_FUNCTION(wxk_Object*) wxk_IconBundle_FromFile(const char16_t* path, size_t pathLength, int32_t type) noexcept {
	return wxk::Guard<wxk_Object*>(nullptr, [&]() -> wxk_Object* {
		// wxIconBundle asserts when it can't open the file.
		wxFFileInputStream stream(wxk::FromUtf16(path, pathLength));
		if (!stream.IsOk()) return nullptr;
		return Copy(wxIconBundle(stream, static_cast<wxBitmapType>(type)));
	});
}

WXK_FUNCTION(size_t) wxk_IconBundle_GetCount(wxk_Object* bundle) noexcept {
	return wxk::Guard<size_t>(0, [&]() -> size_t { return Bundle(bundle).GetIconCount(); });
}

WXK_FUNCTION(wxk_Object*) wxk_IconBundle_GetIcon(wxk_Object* bundle, size_t index) noexcept {
	return wxk::Guard<wxk_Object*>(nullptr, [&]() -> wxk_Object* { return wxk::CopyValue(Bundle(bundle).GetIconByIndex(index)); });
}

WXK_FUNCTION(wxk_Object*) wxk_TopLevelWindow_GetIcons(wxk_Window* window) noexcept {
	return wxk::Guard<wxk_Object*>(nullptr, [&]() -> wxk_Object* { return Copy(static_cast<wxTopLevelWindow*>(wxk::Unwrap(window))->GetIcons()); });
}

WXK_FUNCTION(void) wxk_TopLevelWindow_SetIcons(wxk_Window* window, wxk_Object** icons, size_t count) noexcept {
	wxk::Guard([&] {
		wxIconBundle bundle;
		for (size_t index = 0; index < count; index++) {
			const wxIcon& icon = wxk::ValueOf<wxIcon>(icons[index]);
			if (icon.IsOk()) bundle.AddIcon(icon);
		}
		static_cast<wxTopLevelWindow*>(wxk::Unwrap(window))->SetIcons(bundle);
	});
}

WXK_FUNCTION(wxk_Object*) wxk_ArtProvider_GetIconBundle(const char16_t* id, size_t idLength, const char16_t* client, size_t clientLength) noexcept {
	return wxk::Guard<wxk_Object*>(nullptr, [&]() -> wxk_Object* {
		const wxString artId = wxk::FromUtf16(id, idLength);
		const wxString artClient = wxk::FromUtf16(client, clientLength);
		// Where no provider has the art, wxWidgets asserts, making a bundle of the invalid icon it falls back to.
		if (!wxArtProvider::GetIcon(artId, artClient).IsOk()) return nullptr;
		return Copy(wxArtProvider::GetIconBundle(artId, artClient));
	});
}
