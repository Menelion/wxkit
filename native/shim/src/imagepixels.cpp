#include "shim.h"

#include <cstdlib>
#include <cstring>
#include <new>

#include <wx/image.h>

// wxImage frees what it is given with free().

namespace {

class Bytes {
public:
	Bytes(const uint8_t* source, size_t length) {
		if (source == nullptr) return;
		_bytes = static_cast<unsigned char*>(std::malloc(length > 0 ? length : 1));
		if (_bytes == nullptr) throw std::bad_alloc();
		std::memcpy(_bytes, source, length);
	}

	~Bytes() { std::free(_bytes); }

	Bytes(const Bytes&) = delete;
	Bytes& operator=(const Bytes&) = delete;
	Bytes(Bytes&&) = delete;
	Bytes& operator=(Bytes&&) = delete;

	[[nodiscard]] unsigned char* Get() const noexcept { return _bytes; }

	void HandOver() noexcept { _bytes = nullptr; }

private:
	unsigned char* _bytes = nullptr;
};

wxImage* Unwrap(wxk_Object* image) {
	return static_cast<wxImage*>(wxk::Unwrap(image));
}

size_t Pixels(const wxImage& image) {
	return static_cast<size_t>(image.GetWidth()) * static_cast<size_t>(image.GetHeight());
}

} // namespace

WXK_FUNCTION(wxk_Object*) wxk_Image_NewData(int32_t width, int32_t height, const uint8_t* rgb, const uint8_t* alpha) noexcept {
	return wxk::Guard<wxk_Object*>(nullptr, [&]() -> wxk_Object* {
		size_t pixels = static_cast<size_t>(width) * static_cast<size_t>(height);
		Bytes data(rgb, pixels * 3);
		Bytes opacity(alpha, pixels);
		wxObject* created = new wxImage(width, height, data.Get(), opacity.Get(), false);
		data.HandOver();
		opacity.HandOver();
		return wxk::Wrap(created);
	});
}

WXK_FUNCTION(const uint8_t*) wxk_Image_GetData(wxk_Object* image) noexcept {
	return wxk::Guard<const uint8_t*>(nullptr, [&] { return static_cast<const uint8_t*>(Unwrap(image)->GetData()); });
}

// wxImage::SetData drops the alpha.
WXK_FUNCTION(void) wxk_Image_SetData(wxk_Object* image, const uint8_t* rgb) noexcept {
	wxk::Guard([&] {
		wxImage* self = Unwrap(image);
		// SetData checks this too, but would leak the copy.
		wxCHECK_RET(self->IsOk(), "invalid image");
		size_t pixels = Pixels(*self);
		Bytes data(rgb, pixels * 3);
		Bytes alpha(self->GetAlpha(), pixels);
		self->SetData(data.Get());
		data.HandOver();
		if (alpha.Get() != nullptr) {
			self->SetAlpha(alpha.Get());
			alpha.HandOver();
		}
	});
}

WXK_FUNCTION(const uint8_t*) wxk_Image_GetAlphaData(wxk_Object* image) noexcept {
	return wxk::Guard<const uint8_t*>(nullptr, [&] { return static_cast<const uint8_t*>(Unwrap(image)->GetAlpha()); });
}

WXK_FUNCTION(void) wxk_Image_SetAlphaData(wxk_Object* image, const uint8_t* alpha) noexcept {
	wxk::Guard([&] {
		wxImage* self = Unwrap(image);
		// SetAlpha checks this too, but would leak the copy.
		wxCHECK_RET(self->IsOk(), "invalid image");
		Bytes opacity(alpha, Pixels(*self));
		self->SetAlpha(opacity.Get());
		opacity.HandOver();
	});
}
