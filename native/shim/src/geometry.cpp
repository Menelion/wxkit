#include "shim.h"

#include <map>

#include <wx/toplevel.h>

namespace {

// wxWidgets' geometry, the names and values each platform keeps, as "name=value" lines. A value
// is a number, or text, such as a Wayland session's ID, with no line break.
class LineStore final : public wxTopLevelWindow::GeometryStore {
public:
	std::map<wxString, wxString> values;

	bool SaveValue(const wxString& name, int value) override {
		values[name] = wxString::Format("%d", value);
		return true;
	}

	bool SaveString(const wxString& name, const wxString& value) override {
		if (value.Contains('\n')) return false;
		values[name] = value;
		return true;
	}

	bool RestoreValue(const wxString& name, int* value) const override {
		const auto found = values.find(name);
		long number = 0;
		if (found == values.end() || !found->second.ToLong(&number) || number < INT32_MIN || number > INT32_MAX) return false;
		*value = static_cast<int>(number);
		return true;
	}

	bool RestoreString(const wxString& name, wxString* value) const override {
		const auto found = values.find(name);
		if (found == values.end()) return false;
		*value = found->second;
		return true;
	}

	wxString Text() const {
		wxString text;
		for (const auto& [name, value] : values) text << name << '=' << value << '\n';
		return text;
	}

	void Read(const wxString& text) {
		for (const wxString& line : wxSplit(text, '\n', '\0')) {
			const int equals = line.Find('=');
			if (equals > 0) values[line.Left(static_cast<size_t>(equals))] = line.Mid(static_cast<size_t>(equals) + 1);
		}
	}
};

} // namespace

WXK_FUNCTION(wxk_String*) wxk_TopLevelWindow_SaveGeometry(wxk_Window* window) noexcept {
	return wxk::Guard<wxk_String*>(nullptr, [&]() -> wxk_String* {
		LineStore store;
		if (!static_cast<wxTopLevelWindow*>(wxk::Unwrap(window))->SaveGeometry(store)) return nullptr;
		return wxk::ToUtf16(store.Text());
	});
}

WXK_FUNCTION(uint8_t) wxk_TopLevelWindow_RestoreGeometry(wxk_Window* window, const char16_t* text, size_t textLength) noexcept {
	return wxk::Guard<uint8_t>(0, [&]() -> uint8_t {
		LineStore store;
		store.Read(wxk::FromUtf16(text, textLength));
		return static_cast<wxTopLevelWindow*>(wxk::Unwrap(window))->RestoreToGeometry(store) ? 1 : 0;
	});
}
