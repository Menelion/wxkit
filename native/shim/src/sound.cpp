#include "shim.h"

#include <wx/filefn.h>
#include <wx/log.h>
#include <wx/sound.h>

#include <memory>

#ifdef __WXMSW__
#include <wx/msw/wrapwin.h>

#include <mmsystem.h>

#include <utility>
#include <vector>
#endif

namespace {

#ifdef __WXMSW__
// wxMSW frees its bytes when the sound is deleted, though Windows may still be playing them,
// so this keeps its own copy alive until another sound plays.
class DataSound final : public wxSound {
public:
	DataSound(const uint8_t* data, size_t length) : _data(std::make_shared<const std::vector<uint8_t>>(data, data + length)) {}

protected:
	bool DoPlay(unsigned flags) const override {
		// Windows only loops a sound it plays asynchronously.
		DWORD options = SND_MEMORY | SND_NODEFAULT | ((flags & (wxSOUND_ASYNC | wxSOUND_LOOP)) != 0 ? SND_ASYNC : SND_SYNC);
		if ((flags & wxSOUND_LOOP) != 0) options |= SND_LOOP;
		// Never freed: Windows may still read the bytes at exit. previous lives until PlaySound stops it.
		static auto* playing = new std::shared_ptr<const std::vector<uint8_t>>();
		std::shared_ptr<const std::vector<uint8_t>> previous = std::exchange(*playing, _data);
		return ::PlaySound(reinterpret_cast<LPCTSTR>(_data->data()), nullptr, options) != FALSE;
	}

private:
	std::shared_ptr<const std::vector<uint8_t>> _data;
};
#endif

wxk_Object* Loaded(std::unique_ptr<wxSound> sound) {
	if (!sound->IsOk()) return nullptr;
	return wxk::Wrap(static_cast<wxObject*>(sound.release()));
}

} // namespace

WXK_FUNCTION(wxk_Object*) wxk_Sound_FromFile(const char16_t* path, size_t pathLength) noexcept {
	return wxk::Guard<wxk_Object*>(nullptr, [&]() -> wxk_Object* {
		wxLogNull quiet;
		wxString name = wxk::FromUtf16(path, pathLength);
		// wxMSW only checks that there is a name.
		if (!wxFileExists(name)) return nullptr;
		return Loaded(std::make_unique<wxSound>(name));
	});
}

WXK_FUNCTION(wxk_Object*) wxk_Sound_FromData(const uint8_t* data, size_t length) noexcept {
	return wxk::Guard<wxk_Object*>(nullptr, [&]() -> wxk_Object* {
		wxLogNull quiet;
#ifdef __WXMSW__
		if (length == 0) return nullptr;
		return wxk::Wrap(static_cast<wxObject*>(new DataSound(data, length)));
#elif defined(__WXOSX__)
		// wxOSX can't load a sound from memory, and fails an assertion that says so.
		(void)data;
		(void)length;
		return nullptr;
#else
		return Loaded(std::make_unique<wxSound>(length, data));
#endif
	});
}
