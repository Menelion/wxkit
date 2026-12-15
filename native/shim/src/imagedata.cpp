#include "shim.h"

#include <cstring>
#include <wx/bitmap.h>
#include <wx/image.h>
#include <wx/log.h>
#include <wx/mstream.h>

#ifdef __WXGTK__
#include "gtk.h"

namespace {

// wxGTK's wxBitmap::SaveFile tries gdk-pixbuf before any wxWidgets handler.
bool CanSaveThroughPixbuf(wxBitmapType type) {
	const char* name = nullptr;
	switch (type) {
		case wxBITMAP_TYPE_ANI: name = "ani"; break;
		case wxBITMAP_TYPE_BMP: name = "bmp"; break;
		case wxBITMAP_TYPE_GIF: name = "gif"; break;
		case wxBITMAP_TYPE_ICO: name = "ico"; break;
		case wxBITMAP_TYPE_JPEG: name = "jpeg"; break;
		case wxBITMAP_TYPE_PCX: name = "pcx"; break;
		case wxBITMAP_TYPE_PNG: name = "png"; break;
		case wxBITMAP_TYPE_PNM: name = "pnm"; break;
		case wxBITMAP_TYPE_TGA: name = "tga"; break;
		case wxBITMAP_TYPE_TIFF: name = "tiff"; break;
		case wxBITMAP_TYPE_XBM: name = "xbm"; break;
		case wxBITMAP_TYPE_XPM: name = "xpm"; break;
		default: return false;
	}
	GSList* formats = gdk_pixbuf_get_formats();
	bool writable = false;
	for (unsigned int i = 0, count = g_slist_length(formats); i < count && !writable; i++) {
		auto* format = static_cast<GdkPixbufFormat*>(g_slist_nth_data(formats, i));
		char* formatName = gdk_pixbuf_format_get_name(format);
		writable = formatName != nullptr && std::strcmp(formatName, name) == 0 && gdk_pixbuf_format_is_writable(format) != 0 && gdk_pixbuf_format_is_disabled(format) == 0;
		g_free(formatName);
	}
	g_slist_free(formats);
	return writable;
}

} // namespace
#endif

WXK_FUNCTION(uint8_t) wxk_Image_LoadData(wxk_Object* image, const uint8_t* data, size_t length, int32_t type, int32_t index) noexcept {
	return wxk::Guard<uint8_t>(0, [&]() -> uint8_t {
		wxLogNull quiet;
		wxMemoryInputStream stream(data, length);
		return static_cast<wxImage*>(wxk::Unwrap(image))->LoadFile(stream, static_cast<wxBitmapType>(type), index) ? 1 : 0;
	});
}

WXK_FUNCTION(uint8_t*) wxk_Image_SaveData(wxk_Object* image, int32_t type, size_t* size) noexcept {
	*size = 0;
	return wxk::Guard<uint8_t*>(nullptr, [&]() -> uint8_t* {
		wxLogNull quiet;
		wxMemoryOutputStream stream;
		if (!static_cast<wxImage*>(wxk::Unwrap(image))->SaveFile(stream, static_cast<wxBitmapType>(type))) return nullptr;
		size_t length = stream.GetSize();
		auto* copy = new uint8_t[length > 0 ? length : 1];
		stream.CopyTo(copy, length);
		*size = length;
		return copy;
	});
}

WXK_FUNCTION(uint8_t) wxk_Log_Enable(uint8_t enable) noexcept {
	return wxk::Guard<uint8_t>(1, [&]() -> uint8_t { return wxLog::EnableLogging(enable != 0) ? 1 : 0; });
}

namespace {

// wxOSX's GetHBITMAP gives a CGContextRef. wxOSX and wxGTK assert on an empty bitmap.
void* BitmapHandle(const wxBitmap& bitmap) {
	if (!bitmap.IsOk()) return nullptr;
#if defined(__WXMSW__) || defined(__WXOSX__)
	return bitmap.GetHBITMAP();
#elif defined(__WXGTK__)
	return bitmap.GetPixbuf();
#else
	return nullptr;
#endif
}

}

WXK_FUNCTION(void*) wxk_Bitmap_GetHandle(wxk_Object* bitmap) noexcept {
	return wxk::Guard<void*>(nullptr, [&] { return BitmapHandle(*static_cast<wxBitmap*>(wxk::Unwrap(bitmap))); });
}

WXK_FUNCTION(void*) wxk_Icon_GetHandle(wxk_Object* icon) noexcept {
	return wxk::Guard<void*>(nullptr, [&]() -> void* {
		const wxIcon& value = *static_cast<wxIcon*>(wxk::Unwrap(icon));
#ifdef __WXMSW__
		return value.IsOk() ? value.GetHICON() : nullptr;
#else
		return BitmapHandle(value);
#endif
	});
}

// wxWidgets empties the file before it finds a handler, so callers ask first.
WXK_FUNCTION(uint8_t) wxk_Image_CanSave(int32_t type, const char16_t* mimeType, size_t mimeTypeLength) noexcept {
	return wxk::Guard<uint8_t>(0, [&]() -> uint8_t {
		if (mimeType != nullptr) return wxImage::FindHandlerMime(wxk::FromUtf16(mimeType, mimeTypeLength)) != nullptr ? 1 : 0;
		return wxImage::FindHandler(static_cast<wxBitmapType>(type)) != nullptr ? 1 : 0;
	});
}

WXK_FUNCTION(uint8_t) wxk_Bitmap_CanSave(int32_t type) noexcept {
	return wxk::Guard<uint8_t>(0, [&]() -> uint8_t {
		auto bitmapType = static_cast<wxBitmapType>(type);
#ifdef __WXGTK__
		if (CanSaveThroughPixbuf(bitmapType)) return 1;
#endif
		return wxBitmap::FindHandler(bitmapType) != nullptr || wxImage::FindHandler(bitmapType) != nullptr ? 1 : 0;
	});
}
