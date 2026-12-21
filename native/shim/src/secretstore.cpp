#include "shim.h"
#include "logcapture.h"

#if wxUSE_SECRETSTORE
#include <wx/secretstore.h>
#endif

WXK_FUNCTION(wxk_String*) wxk_SecretStore_GetUnavailableReason(void) noexcept {
	return wxk::Guard<wxk_String*>(nullptr, [&]() -> wxk_String* {
#if wxUSE_SECRETSTORE
		wxString reason;
		if (wxSecretStore::GetDefault().IsOk(&reason)) return nullptr;
		return wxk::ToUtf16(reason.empty() ? wxString("The system's secret store can't be used.") : reason);
#else
		return wxk::ToUtf16("WxKit has no secret store on this system.");
#endif
	});
}

WXK_FUNCTION(uint8_t) wxk_SecretStore_Save(const char16_t* service, size_t serviceLength, const char16_t* user, size_t userLength, const char16_t* secret, size_t secretLength, wxk_String** error) noexcept {
	*error = nullptr;
	return wxk::Guard<uint8_t>(0, [&]() -> uint8_t {
#if wxUSE_SECRETSTORE
		wxk::LogCapture log;
		wxString text = wxk::FromUtf16(secret, secretLength);
		const wxSecretValue value(text);
		wxSecretValue::WipeString(text);
		if (wxSecretStore::GetDefault().Save(wxk::FromUtf16(service, serviceLength), wxk::FromUtf16(user, userLength), value)) return 1;
		*error = wxk::ToUtf16(log.Text());
#endif
		return 0;
	});
}

WXK_FUNCTION(uint8_t) wxk_SecretStore_Load(const char16_t* service, size_t serviceLength, wxk_String** user, wxk_String** secret, wxk_String** error) noexcept {
	*user = nullptr;
	*secret = nullptr;
	*error = nullptr;
	return wxk::Guard<uint8_t>(0, [&]() -> uint8_t {
#if wxUSE_SECRETSTORE
		wxk::LogCapture log;
		wxString name;
		wxSecretValue value;
		if (!wxSecretStore::GetDefault().Load(wxk::FromUtf16(service, serviceLength), name, value)) {
			*error = wxk::ToUtf16(log.Text());
			return 0;
		}
		wxString text = value.GetAsString(wxConvUTF8);
		*user = wxk::ToUtf16(name);
		*secret = wxk::ToUtf16(text);
		wxSecretValue::WipeString(text);
		return 1;
#else
		return 0;
#endif
	});
}

WXK_FUNCTION(uint8_t) wxk_SecretStore_Delete(const char16_t* service, size_t serviceLength, wxk_String** error) noexcept {
	*error = nullptr;
	return wxk::Guard<uint8_t>(0, [&]() -> uint8_t {
#if wxUSE_SECRETSTORE
		wxk::LogCapture log;
		if (wxSecretStore::GetDefault().Delete(wxk::FromUtf16(service, serviceLength))) return 1;
		*error = wxk::ToUtf16(log.Text());
#endif
		return 0;
	});
}
