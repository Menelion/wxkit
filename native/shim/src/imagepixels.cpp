#include "shim.h"

#include <cstdlib>
#include <cstring>
#include <new>

#include <wx/image.h>

// An image's pixels in bulk, where wxWidgets' members take and give a pointer to them. wxImage
// frees what it is given with free(), so each copy is made with malloc().

namespace {

// A copy of bytes for an image, freed unless the image takes it, so a call that throws or returns
// early before it does leaks nothing.
class Bytes {
public:
	// Copies the bytes, or holds none when there are none to copy.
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

	// The image frees the bytes from now on.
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

// wxImage::SetData makes the image's data anew, keeping only its size and its mask, so the alpha
// is copied first and set again after it.
WXK_FUNCTION(void) wxk_Image_SetData(wxk_Object* image, const uint8_t* rgb) noexcept {
	wxk::Guard([&] {
		wxImage* self = Unwrap(image);
		// SetData checks this too, but then returns without freeing the copy it was given.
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
		// SetAlpha checks this too, but then returns without freeing the copy it was given.
		wxCHECK_RET(self->IsOk(), "invalid image");
		Bytes opacity(alpha, Pixels(*self));
		self->SetAlpha(opacity.Get());
		opacity.HandOver();
	});
}
