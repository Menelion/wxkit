#include "shim.h"

#include "logcapture.h"

#include <memory>

#include <wx/mstream.h>
#include <wx/xml/xml.h>
#include <wx/xrc/xmlres.h>

namespace {

bool initialized = false;

wxXmlResource* Resources() {
	wxXmlResource* resources = wxXmlResource::Get();
	if (!initialized) {
		resources->InitAllHandlers();
		initialized = true;
	}
	return resources;
}

} // namespace

WXK_FUNCTION(uint8_t) wxk_XmlResource_Load(const char16_t* name, size_t nameLength, const uint8_t* xml, size_t xmlLength, wxk_String** error) noexcept {
	*error = nullptr;
	return wxk::Guard<uint8_t>(0, [&]() -> uint8_t {
		wxXmlResource* resources = Resources();
		wxk::LogCapture log;
		wxMemoryInputStream stream(xml, xmlLength);
		auto document = std::make_unique<wxXmlDocument>();
		const wxString key = wxk::FromUtf16(name, nameLength);
		if (document->Load(stream)) {
			resources->Unload(key);
			if (resources->LoadDocument(document.release(), key)) return 1;
		}
		*error = wxk::ToUtf16(log.Text());
		return 0;
	});
}

WXK_FUNCTION(uint8_t) wxk_XmlResource_Unload(const char16_t* name, size_t nameLength) noexcept {
	return wxk::Guard<uint8_t>(0, [&]() -> uint8_t { return Resources()->Unload(wxk::FromUtf16(name, nameLength)) ? 1 : 0; });
}

WXK_FUNCTION(wxk_Object*) wxk_XmlResource_LoadObject(wxk_Window* parent, const char16_t* name, size_t nameLength, wxk_String** error) noexcept {
	*error = nullptr;
	return wxk::Guard<wxk_Object*>(nullptr, [&]() -> wxk_Object* {
		wxWindow* const parentWindow = parent == nullptr ? nullptr : wxk::Unwrap(parent);
		wxk::LogCapture log;
		wxObject* const object = Resources()->LoadObject(parentWindow, wxk::FromUtf16(name, nameLength), wxEmptyString);
		// wxWidgets can log mistakes yet still make the object, so its log is passed on.
		if (object != nullptr) log.Replay();
		else *error = wxk::ToUtf16(log.Text());
		return reinterpret_cast<wxk_Object*>(object);
	});
}

WXK_FUNCTION(int32_t) wxk_XmlResource_GetId(const char16_t* name, size_t nameLength) noexcept {
	return wxk::Guard<int32_t>(wxID_NONE, [&]() -> int32_t { return wxXmlResource::GetXRCID(wxk::FromUtf16(name, nameLength)); });
}

// Can't throw: storing a bool.
WXK_FUNCTION(void) wxk_XmlResource_Forget(void) noexcept {
	initialized = false;
}
