#include "shim.h"

#include <cstring>
#include <wx/bitmap.h>
#include <wx/image.h>
#include <wx/log.h>
#include <wx/mstream.h>

#ifdef __WXGTK__
// The shim is built without GTK's headers, so the calls it makes are declared here. A
// GdkPixbufFormat is one of the formats gdk-pixbuf has a module for, which reads the format, and
// may write it.
extern "C" {
struct GdkPixbufFormat;
GSList* gdk_pixbuf_get_formats(void);
char* gdk_pixbuf_format_get_name(GdkPixbufFormat* format);
int gdk_pixbuf_format_is_writable(GdkPixbufFormat* format);
int gdk_pixbuf_format_is_disabled(GdkPixbufFormat* format);
unsigned int g_slist_length(GSList* list);
void* g_slist_nth_data(GSList* list, unsigned int n);
void g_slist_free(GSList* list);
void g_free(void* memory);
}

namespace {

// wxGTK's wxBitmap::SaveFile saves through gdk-pixbuf first, which needs no wxWidgets handler, in
// the format it names each of these types by, and through an image's handler when gdk-pixbuf can't.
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
	// gdk-pixbuf reads more formats than it writes, and skips a module the system disabled.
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

// Images read from and written to memory, which .NET's streams go through. Both keep wxWidgets
// from logging a failure, which would show the user an error dialog, since the caller is told.

WXK_FUNCTION(uint8_t) wxk_Image_LoadData(wxk_Object* image, const uint8_t* data, size_t length, int32_t type, int32_t index) noexcept {
	return wxk::Guard<uint8_t>(0, [&]() -> uint8_t {
		wxLogNull quiet;
		wxMemoryInputStream stream(data, length);
		return static_cast<wxImage*>(wxk::Unwrap(image))->LoadFile(stream, static_cast<wxBitmapType>(type), index) ? 1 : 0;
	});
}

// Hands out the image in a format, which the caller frees with wxk_Bytes_Free, or null when it
// cannot be saved in it.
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

// Turns wxWidgets' logging on or off, for loading a file the caller is told the failure of, and
// returns whether it was on. A failure wxWidgets logs shows the user an error dialog, on Linux and
// macOS when the event loop is next idle, or as the application exits.
WXK_FUNCTION(uint8_t) wxk_Log_Enable(uint8_t enable) noexcept {
	return wxk::Guard<uint8_t>(1, [&]() -> uint8_t { return wxLog::EnableLogging(enable != 0) ? 1 : 0; });
}

namespace {

// wxWidgets has no one call for a bitmap's handle: wxMSW's is GetHBITMAP, wxOSX's is too, which
// gives the CGContextRef the pixels are in, and wxGTK's is GetPixbuf. An empty bitmap has none,
// and wxOSX and wxGTK assert on one.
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

// wxMSW's wxIcon is a GDI object of its own, and every other port's is a wxBitmap.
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

// Whether an image can be saved as a type, or as a MIME type when one is given. wxWidgets opens
// the file before it looks for the format's handler, so saving one without it leaves an empty
// file, or empties the one that was there, so the caller asks first.
WXK_FUNCTION(uint8_t) wxk_Image_CanSave(int32_t type, const char16_t* mimeType, size_t mimeTypeLength) noexcept {
	return wxk::Guard<uint8_t>(0, [&]() -> uint8_t {
		if (mimeType != nullptr) return wxImage::FindHandlerMime(wxk::FromUtf16(mimeType, mimeTypeLength)) != nullptr ? 1 : 0;
		return wxImage::FindHandler(static_cast<wxBitmapType>(type)) != nullptr ? 1 : 0;
	});
}

// A bitmap saves through a handler of its own, which wxMSW and wxOSX have for a few types, or on
// GTK through gdk-pixbuf, or else through an image's.
WXK_FUNCTION(uint8_t) wxk_Bitmap_CanSave(int32_t type) noexcept {
	return wxk::Guard<uint8_t>(0, [&]() -> uint8_t {
		auto bitmapType = static_cast<wxBitmapType>(type);
#ifdef __WXGTK__
		if (CanSaveThroughPixbuf(bitmapType)) return 1;
#endif
		return wxBitmap::FindHandler(bitmapType) != nullptr || wxImage::FindHandler(bitmapType) != nullptr ? 1 : 0;
	});
}
