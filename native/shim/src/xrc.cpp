#include "shim.h"

#include <memory>
#include <vector>

#include <wx/mstream.h>
#include <wx/xml/xml.h>
#include <wx/xrc/xmlres.h>

namespace {

wxXmlResource* Resources() {
	// The handlers make every kind of object a resource can describe, so the first load adds them.
	static bool initialized = false;
	wxXmlResource* resources = wxXmlResource::Get();
	if (!initialized) {
		resources->InitAllHandlers();
		initialized = true;
	}
	return resources;
}

// Takes what wxWidgets logs while it is alive, which would otherwise show the user an error
// dialog, so a failure can be reported in an exception's message instead, and gives it to the log
// it took it from when what logged it succeeded after all.
class LogCapture final : public wxLog {
public:
	LogCapture() : previous(wxLog::SetActiveTarget(this)) {}
	LogCapture(const LogCapture&) = delete;
	LogCapture& operator=(const LogCapture&) = delete;
	~LogCapture() override { wxLog::SetActiveTarget(previous); }

	wxString Text() const {
		wxString text;
		for (const Record& record : records) {
			if (!text.empty()) text << '\n';
			text << record.message;
		}
		return text;
	}

	void Replay() {
		wxLog::SetActiveTarget(previous);
		for (const Record& record : records) wxLog::OnLog(record.level, record.message, record.info);
		records.clear();
		wxLog::SetActiveTarget(this);
	}

protected:
	void DoLogRecord(wxLogLevel level, const wxString& message, const wxLogRecordInfo& info) override { records.push_back({level, message, info}); }

private:
	struct Record {
		wxLogLevel level;
		wxString message;
		wxLogRecordInfo info;
	};

	wxLog* previous;
	std::vector<Record> records;
};

} // namespace

WXK_FUNCTION(uint8_t) wxk_XmlResource_Load(const char16_t* name, size_t nameLength, const uint8_t* xml, size_t xmlLength, wxk_String** error) noexcept {
	*error = nullptr;
	return wxk::Guard<uint8_t>(0, [&]() -> uint8_t {
		wxXmlResource* resources = Resources();
		LogCapture log;
		wxMemoryInputStream stream(xml, xmlLength);
		auto document = std::make_unique<wxXmlDocument>();
		const wxString key = wxk::FromUtf16(name, nameLength);
		// Loading under a name already loaded replaces what was loaded under it.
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

WXK_FUNCTION(wxk_Object*) wxk_XmlResource_LoadObject(wxk_Window* parent, const char16_t* name, size_t nameLength, const char16_t* className, size_t classNameLength, wxk_String** error) noexcept {
	*error = nullptr;
	return wxk::Guard<wxk_Object*>(nullptr, [&]() -> wxk_Object* {
		wxWindow* const parentWindow = parent == nullptr ? nullptr : wxk::Unwrap(parent);
		LogCapture log;
		wxObject* const object = Resources()->LoadObject(parentWindow, wxk::FromUtf16(name, nameLength), wxk::FromUtf16(className, classNameLength));
		// A resource with a mistake wxWidgets got past, such as a value it couldn't read, is still
		// made, and wxWidgets logs the mistake as it would have.
		if (object != nullptr) log.Replay();
		else *error = wxk::ToUtf16(log.Text());
		return reinterpret_cast<wxk_Object*>(object);
	});
}

WXK_FUNCTION(int32_t) wxk_XmlResource_GetId(const char16_t* name, size_t nameLength) noexcept {
	return wxk::Guard<int32_t>(wxID_NONE, [&]() -> int32_t { return wxXmlResource::GetXRCID(wxk::FromUtf16(name, nameLength)); });
}
