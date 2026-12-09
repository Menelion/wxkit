#include "shim.h"

#include <wx/accel.h>
#include <wx/log.h>
#include <vector>

namespace {

// KeyModifiers' Alt, Control, Shift, and macOS's raw Control, which the managed side checks are all a
// shortcut has. Only macOS tells the raw Control key from Control, which is its Command key.
constexpr int32_t Alt = 0x1;
constexpr int32_t Control = 0x2;
constexpr int32_t Shift = 0x4;
constexpr int32_t RawControl = 0x10;

int ToFlags(int32_t modifiers) {
	int flags = wxACCEL_NORMAL;
	if ((modifiers & Alt) != 0) flags |= wxACCEL_ALT;
	if ((modifiers & Control) != 0) flags |= wxACCEL_CTRL;
	if ((modifiers & Shift) != 0) flags |= wxACCEL_SHIFT;
	if ((modifiers & RawControl) != 0) flags |= wxACCEL_RAW_CTRL;
	return flags;
}

int32_t FromFlags(int flags) {
	int32_t modifiers = 0;
	if ((flags & wxACCEL_ALT) != 0) modifiers |= Alt;
	if ((flags & wxACCEL_CTRL) != 0) modifiers |= Control;
	if ((flags & wxACCEL_SHIFT) != 0) modifiers |= Shift;
#ifdef __WXOSX__
	if ((flags & wxACCEL_RAW_CTRL) != 0) modifiers |= RawControl;
#endif
	return modifiers;
}

// Notes whether wxWidgets logged anything, which it does, and only does, when it reads past a word
// it doesn't know, such as the "Crtl" of "Crtl+O", which it takes as "O". Nothing it logs is shown.
// It logs with wxLogDebug, which a native library built with debug level 0 leaves out, so such a
// library reads "Crtl+O" as "O".
class Listener final : public wxLog {
public:
	Listener() : _previous(wxLog::SetActiveTarget(this)), _level(wxLog::GetLogLevel()), _enabled(wxLog::EnableLogging(true)) {
		wxLog::SetLogLevel(wxLOG_Max);
	}
	~Listener() override {
		wxLog::SetLogLevel(_level);
		wxLog::EnableLogging(_enabled);
		wxLog::SetActiveTarget(_previous);
	}
	Listener(const Listener&) = delete;
	Listener& operator=(const Listener&) = delete;

	bool Heard() const {
		return _heard;
	}

protected:
	void DoLogRecord(wxLogLevel, const wxString&, const wxLogRecordInfo&) override {
		_heard = true;
	}

private:
	wxLog* _previous;
	wxLogLevel _level;
	bool _enabled;
	bool _heard = false;
};

}

WXK_FUNCTION(void) wxk_Window_SetAccelerators(wxk_Window* window, const int32_t* entries, size_t count) noexcept {
	wxk::Guard([&] {
		wxWindow* target = static_cast<wxWindow*>(wxk::Unwrap(window));
		if (count == 0) {
			target->SetAcceleratorTable(wxNullAcceleratorTable);
			return;
		}
		std::vector<wxAcceleratorEntry> table(count);
		for (size_t index = 0; index < count; index++) {
			const int32_t* entry = entries + index * 3;
			table[index].Set(ToFlags(entry[0]), static_cast<int>(entry[1]), static_cast<int>(entry[2]));
		}
		target->SetAcceleratorTable(wxAcceleratorTable(static_cast<int>(count), table.data()));
	});
}

WXK_FUNCTION(uint8_t) wxk_Accelerator_Parse(const char16_t* text, size_t textLength, int32_t* modifiers, int32_t* key) noexcept {
	return wxk::Guard<uint8_t>(0, [&] {
		wxAcceleratorEntry entry;
		// wxWidgets ignores what comes before a tab, as in a menu item's text, which isn't a shortcut.
		const wxString shortcut = wxk::FromUtf16(text, textLength);
		if (shortcut.Find('\t') != wxNOT_FOUND) return static_cast<uint8_t>(0);
		bool read = false;
		{
			Listener listener;
			read = entry.FromString(shortcut) && !listener.Heard();
		}
		if (!read) return static_cast<uint8_t>(0);
		*modifiers = FromFlags(entry.GetFlags());
		*key = static_cast<int32_t>(entry.GetKeyCode());
		return static_cast<uint8_t>(1);
	});
}

WXK_FUNCTION(wxk_String*) wxk_Accelerator_ToString(int32_t modifiers, int32_t key) noexcept {
	return wxk::Guard<wxk_String*>(nullptr, [&] {
		return wxk::ToUtf16(wxAcceleratorEntry(ToFlags(modifiers), static_cast<int>(key)).ToString());
	});
}
