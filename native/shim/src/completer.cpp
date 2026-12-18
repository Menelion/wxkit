#include "shim.h"

#include <wx/textcompleter.h>
#include <wx/textentry.h>

namespace {

// wxTextEntry deletes it when it no longer needs it, or at once if AutoComplete fails.
class ManagedCompleter final : public wxTextCompleterSimple {
public:
	ManagedCompleter(wxk_CompletionsCallback complete, wxk_Callback onFree, void* userdata) : _complete(complete), _onFree(onFree), _userdata(userdata) {}

	ManagedCompleter(const ManagedCompleter&) = delete;
	ManagedCompleter& operator=(const ManagedCompleter&) = delete;

	~ManagedCompleter() override {
		_onFree(_userdata);
	}

	void GetCompletions(const wxString& prefix, wxArrayString& completions) override {
		_complete(_userdata, wxk::ToUtf16(prefix), wxk::Wrap(&completions));
	}

private:
	wxk_CompletionsCallback _complete;
	wxk_Callback _onFree;
	void* _userdata;
};

} // namespace

WXK_FUNCTION(uint8_t) wxk_TextEntry_AutoCompleteWith(wxk_Window* entry, wxk_CompletionsCallback complete, wxk_Callback onFree, void* userdata) noexcept {
	auto* completer = new (std::nothrow) ManagedCompleter(complete, onFree, userdata);
	if (completer == nullptr) {
		onFree(userdata);
		return 0;
	}
	return wxk::Guard<uint8_t>(0, [&]() -> uint8_t {
		auto* text = dynamic_cast<wxTextEntry*>(wxk::Unwrap(entry));
		if (text == nullptr) {
			delete completer;
			return 0;
		}
#ifdef __WXOSX__
		// wxOSX replaces its completer without deleting it, which would keep the old one's callback.
		delete text->OSXGetCompleter();
#endif
		return text->AutoComplete(completer) ? 1 : 0;
	});
}
