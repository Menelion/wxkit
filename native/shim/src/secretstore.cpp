#include "shim.h"

#include <wx/log.h>
#if wxUSE_SECRETSTORE
#include <wx/secretstore.h>
#endif

namespace {

#if wxUSE_SECRETSTORE
// wxSecretStore reports its errors with wxLogError, which would show a message box.
class LogCapture final : public wxLog {
public:
	LogCapture() : _previous(wxLog::SetActiveTarget(this)) {}
	LogCapture(const LogCapture&) = delete;
	LogCapture& operator=(const LogCapture&) = delete;
	~LogCapture() override { wxLog::SetActiveTarget(_previous); }

	wxk_String* Text() const { return _text.empty() ? nullptr : wxk::ToUtf16(_text); }

protected:
	void DoLogRecord(wxLogLevel, const wxString& message, const wxLogRecordInfo&) override {
		if (!_text.empty()) _text << '\n';
		_text << message;
	}

private:
	wxLog* _previous;
	wxString _text;
};
#endif

} // namespace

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
		LogCapture log;
		wxString text = wxk::FromUtf16(secret, secretLength);
		const wxSecretValue value(text);
		wxSecretValue::WipeString(text);
		if (wxSecretStore::GetDefault().Save(wxk::FromUtf16(service, serviceLength), wxk::FromUtf16(user, userLength), value)) return 1;
		*error = log.Text();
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
		LogCapture log;
		wxString name;
		wxSecretValue value;
		if (!wxSecretStore::GetDefault().Load(wxk::FromUtf16(service, serviceLength), name, value)) {
			*error = log.Text();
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
		LogCapture log;
		if (wxSecretStore::GetDefault().Delete(wxk::FromUtf16(service, serviceLength))) return 1;
		*error = log.Text();
#endif
		return 0;
	});
}
