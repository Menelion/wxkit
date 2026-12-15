#include "shim.h"

#include <wx/clipbrd.h>
#include <wx/imagpng.h>

#include <cstring>

#ifdef __WXMSW__
	#include <wx/msw/wrapwin.h>

	#include <ole2.h>
#elif defined(__WXGTK__)
	#include "gtk.h"
#endif

namespace {

class ClipboardSession {
public:
	ClipboardSession() : _opened(wxTheClipboard->Open()) {}

	~ClipboardSession() {
		if (_opened) wxTheClipboard->Close();
	}

	explicit operator bool() const { return _opened; }

private:
	bool _opened;
};

uint8_t SetData(wxDataObject* data) {
	const bool set = wxTheClipboard->SetData(data);
#ifdef __WXMSW__
	// wxMSW keeps the data only when it succeeds.
	if (!set) delete data;
#endif
	return set ? 1 : 0;
}

} // namespace

WXK_FUNCTION(uint8_t) wxk_Clipboard_SetText(const char16_t* text, size_t textLength) noexcept {
	return wxk::Guard<uint8_t>(0, [&]() -> uint8_t {
		ClipboardSession clipboard;
		if (!clipboard) return 0;
		return SetData(new wxTextDataObject(wxk::FromUtf16(text, textLength)));
	});
}

WXK_FUNCTION(void) wxk_Clipboard_Clear(void) noexcept {
	wxk::Guard([] {
		ClipboardSession clipboard;
		if (!clipboard) return;
		wxTheClipboard->Clear();
		// wxWidgets leaves other applications' content, and on Windows what this one flushed.
#ifdef __WXMSW__
		const HRESULT result = ::OleSetClipboard(nullptr);
		if (FAILED(result)) wxLogApiError("OleSetClipboard", result);
#elif defined(__WXGTK__)
		// GTK only clears a clipboard it owns, so it takes the clipboard first.
		void* const native = gtk_clipboard_get_default(gdk_display_get_default());
		gtk_clipboard_set_text(native, "", 0);
		gtk_clipboard_clear(native);
#endif
	});
}

WXK_FUNCTION(wxk_ClipboardContent*) wxk_ClipboardContent_new(void) noexcept {
	return wxk::Guard<wxk_ClipboardContent*>(nullptr, [] { return reinterpret_cast<wxk_ClipboardContent*>(new wxDataObjectComposite()); });
}

WXK_FUNCTION(void) wxk_ClipboardContent_Free(wxk_ClipboardContent* content) noexcept {
	wxk::Guard([&] { delete reinterpret_cast<wxDataObjectComposite*>(content); });
}

namespace {

// wxGTK passes clipboard bitmaps as PNG.
void UsePngForBitmaps() {
#ifdef __WXGTK__
	wxk::AddImageHandler<wxPNGHandler>(wxBITMAP_TYPE_PNG);
#endif
}

void Add(wxk_ClipboardContent* content, wxDataObjectSimple* data) {
	// The composite takes ownership of each part.
	reinterpret_cast<wxDataObjectComposite*>(content)->Add(data);
}

} // namespace

WXK_FUNCTION(void) wxk_ClipboardContent_AddText(wxk_ClipboardContent* content, const char16_t* text, size_t textLength) noexcept {
	wxk::Guard([&] { Add(content, new wxTextDataObject(wxk::FromUtf16(text, textLength))); });
}

WXK_FUNCTION(void) wxk_ClipboardContent_AddHtml(wxk_ClipboardContent* content, const char16_t* html, size_t htmlLength) noexcept {
	wxk::Guard([&] { Add(content, new wxHTMLDataObject(wxk::FromUtf16(html, htmlLength))); });
}

WXK_FUNCTION(void) wxk_ClipboardContent_AddBitmap(wxk_ClipboardContent* content, wxk_Object* bitmap) noexcept {
	wxk::Guard([&] {
		UsePngForBitmaps();
		Add(content, new wxBitmapDataObject(*static_cast<wxBitmap*>(wxk::Unwrap(bitmap))));
	});
}

WXK_FUNCTION(void) wxk_ClipboardContent_AddFiles(wxk_ClipboardContent* content, const wxk_StringArray* files) noexcept {
	wxk::Guard([&] {
		auto* data = new wxFileDataObject();
		for (const wxString& file : *wxk::Unwrap(const_cast<wxk_StringArray*>(files))) data->AddFile(file);
		Add(content, data);
	});
}

WXK_FUNCTION(void) wxk_ClipboardContent_AddData(wxk_ClipboardContent* content, const char16_t* format, size_t formatLength, const uint8_t* data, size_t size) noexcept {
	wxk::Guard([&] {
		auto* custom = new wxCustomDataObject(wxDataFormat(wxk::FromUtf16(format, formatLength)));
		custom->SetData(size, data);
		Add(content, custom);
	});
}

WXK_FUNCTION(uint8_t) wxk_Clipboard_SetContent(wxk_ClipboardContent* content) noexcept {
	auto* data = reinterpret_cast<wxDataObjectComposite*>(content);
	return wxk::Guard<uint8_t>(0, [&]() -> uint8_t {
		ClipboardSession clipboard;
		if (!clipboard) {
			delete data;
			return 0;
		}
		return SetData(data);
	});
}

namespace {

wxDataFormat FormatOf(wxk_ClipboardFormat format) {
	switch (format) {
	case WXK_CLIPBOARD_BITMAP:
		return wxDF_BITMAP;
	case WXK_CLIPBOARD_FILES:
		return wxDF_FILENAME;
	case WXK_CLIPBOARD_HTML:
		return wxDF_HTML;
	default:
		return wxDF_UNICODETEXT;
	}
}

template <typename Data, typename Result, typename Read>
Result GetFormat(const wxDataFormat& format, Data& data, Result none, Read read) {
	ClipboardSession clipboard;
	if (!clipboard || !wxTheClipboard->IsSupported(format) || !wxTheClipboard->GetData(data)) return none;
	return read(data);
}

} // namespace

WXK_FUNCTION(uint8_t) wxk_Clipboard_Has(wxk_ClipboardFormat format) noexcept {
	return wxk::Guard<uint8_t>(0, [&]() -> uint8_t {
		ClipboardSession clipboard;
		return clipboard && wxTheClipboard->IsSupported(FormatOf(format)) ? 1 : 0;
	});
}

WXK_FUNCTION(uint8_t) wxk_Clipboard_HasData(const char16_t* format, size_t formatLength) noexcept {
	return wxk::Guard<uint8_t>(0, [&]() -> uint8_t {
		ClipboardSession clipboard;
		return clipboard && wxTheClipboard->IsSupported(wxDataFormat(wxk::FromUtf16(format, formatLength))) ? 1 : 0;
	});
}

WXK_FUNCTION(wxk_String*) wxk_Clipboard_GetText(void) noexcept {
	return wxk::Guard<wxk_String*>(nullptr, [] {
		wxTextDataObject data;
		return GetFormat(wxDF_UNICODETEXT, data, static_cast<wxk_String*>(nullptr), [](wxTextDataObject& text) { return wxk::ToUtf16(text.GetText()); });
	});
}

WXK_FUNCTION(wxk_String*) wxk_Clipboard_GetHtml(void) noexcept {
	return wxk::Guard<wxk_String*>(nullptr, [] {
		wxHTMLDataObject data;
		return GetFormat(wxDF_HTML, data, static_cast<wxk_String*>(nullptr), [](wxHTMLDataObject& html) { return wxk::ToUtf16(html.GetHTML()); });
	});
}

WXK_FUNCTION(wxk_Object*) wxk_Clipboard_GetBitmap(void) noexcept {
	return wxk::Guard<wxk_Object*>(nullptr, [] {
		UsePngForBitmaps();
		wxBitmapDataObject data;
		return GetFormat(wxDF_BITMAP, data, static_cast<wxk_Object*>(nullptr), [](wxBitmapDataObject& bitmap) { return wxk::CopyValue(bitmap.GetBitmap()); });
	});
}

WXK_FUNCTION(wxk_StringArray*) wxk_Clipboard_GetFiles(void) noexcept {
	return wxk::Guard<wxk_StringArray*>(nullptr, [] {
		wxFileDataObject data;
		return GetFormat(wxDF_FILENAME, data, static_cast<wxk_StringArray*>(nullptr), [](wxFileDataObject& files) { return wxk::Wrap(new wxArrayString(files.GetFilenames())); });
	});
}

WXK_FUNCTION(uint8_t*) wxk_Clipboard_GetData(const char16_t* format, size_t formatLength, size_t* size) noexcept {
	*size = 0;
	return wxk::Guard<uint8_t*>(nullptr, [&]() -> uint8_t* {
		wxDataFormat id(wxk::FromUtf16(format, formatLength));
		wxCustomDataObject data(id);
		return GetFormat(id, data, static_cast<uint8_t*>(nullptr), [&](wxCustomDataObject& custom) { return wxk::CopyBytes(custom.GetData(), custom.GetSize(), size); });
	});
}

WXK_FUNCTION(void) wxk_Bytes_Free(uint8_t* bytes) noexcept {
	delete[] bytes;
}

WXK_FUNCTION(uint8_t) wxk_Clipboard_Flush(void) noexcept {
	return wxk::Guard<uint8_t>(0, []() -> uint8_t {
		ClipboardSession clipboard;
		return clipboard && wxTheClipboard->Flush() ? 1 : 0;
	});
}
