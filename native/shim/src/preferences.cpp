#include "shim.h"

#include <wx/preferences.h>

#ifdef __WXOSX__
#import <AppKit/AppKit.h>
#include <wx/private/bmpbndl.h>
#endif

namespace {

wxk_PreferencesPageCallbacks callbacks{};

wxPreferencesEditor* Unwrap(wxk_PreferencesEditor* editor) {
	return reinterpret_cast<wxPreferencesEditor*>(editor);
}

// The window of a page, which .NET makes, or an empty panel when it makes none, since wxWidgets
// takes the window for granted.
wxWindow* CreatePageWindow(void* userdata, wxWindow* parent) {
	wxk_Window* created = callbacks.createWindow != nullptr ? callbacks.createWindow(userdata, wxk::Wrap(parent)) : nullptr;
	return created != nullptr ? static_cast<wxWindow*>(wxk::Unwrap(created)) : new wxPanel(parent);
}

// A page whose window .NET makes, with the name and icon it was given.
class ManagedPage final : public wxPreferencesPage {
public:
	ManagedPage(void* userdata, const wxString& name, const wxBitmapBundle& icon) : _userdata(userdata), _name(name), _icon(icon) {}

	~ManagedPage() override {
		if (callbacks.onFree != nullptr && _userdata != nullptr) callbacks.onFree(_userdata);
	}

	ManagedPage(const ManagedPage&) = delete;
	ManagedPage& operator=(const ManagedPage&) = delete;

	wxString GetName() const override {
		return _name;
	}

	wxBitmapBundle GetIcon() const override {
		return _icon;
	}

	wxWindow* CreateWindow(wxWindow* parent) override {
		return CreatePageWindow(_userdata, parent);
	}

private:
	void* _userdata;
	wxString _name;
	wxBitmapBundle _icon;
};

// The platform's General or Advanced page, with its name and icon, whose window .NET makes.
class ManagedStockPage final : public wxStockPreferencesPage {
public:
	ManagedStockPage(void* userdata, Kind kind) : wxStockPreferencesPage(kind), _userdata(userdata) {}

	~ManagedStockPage() override {
		if (callbacks.onFree != nullptr && _userdata != nullptr) callbacks.onFree(_userdata);
	}

	ManagedStockPage(const ManagedStockPage&) = delete;
	ManagedStockPage& operator=(const ManagedStockPage&) = delete;

	wxWindow* CreateWindow(wxWindow* parent) override {
		return CreatePageWindow(_userdata, parent);
	}

private:
	void* _userdata;
};

}

WXK_FUNCTION(void) wxk_PreferencesPage_SetCallbacks(const wxk_PreferencesPageCallbacks* set) noexcept {
	callbacks = *set;
}

WXK_FUNCTION(wxk_PreferencesEditor*) wxk_PreferencesEditor_New(const char16_t* title, size_t titleLength) noexcept {
	return wxk::Guard<wxk_PreferencesEditor*>(nullptr, [&] { return reinterpret_cast<wxk_PreferencesEditor*>(new wxPreferencesEditor(wxk::FromUtf16(title, titleLength))); });
}

WXK_FUNCTION(void) wxk_PreferencesEditor_AddPage(wxk_PreferencesEditor* editor, void* userdata, const char16_t* name, size_t nameLength, const wxk_Object* icon, const char16_t* symbol, size_t symbolLength) noexcept {
	wxk::Guard([&] {
		const wxString title = wxk::FromUtf16(name, nameLength);
		wxBitmapBundle bundle = icon != nullptr ? wxBitmapBundle(wxk::ValueOf<wxBitmap>(icon)) : wxBitmapBundle();
#ifdef __WXOSX__
		// An SF Symbol, which VoiceOver names by the page, takes the icon's place.
		if (symbolLength > 0) {
			NSImage* image = [NSImage imageWithSystemSymbolName:wxCFStringRef(wxk::FromUtf16(symbol, symbolLength)).AsNSString() accessibilityDescription:wxCFStringRef(title).AsNSString()];
			if (image != nil) bundle = wxOSXMakeBundleFromImage(image);
		}
		// macOS's toolbar needs an icon for every page, so one without has the General page's.
		if (!bundle.IsOk()) bundle = ManagedStockPage(nullptr, wxStockPreferencesPage::Kind_General).GetIcon();
#else
		(void)symbol;
		(void)symbolLength;
#endif
		Unwrap(editor)->AddPage(new ManagedPage(userdata, title, bundle));
	});
}

WXK_FUNCTION(void) wxk_PreferencesEditor_AddStockPage(wxk_PreferencesEditor* editor, void* userdata, int32_t kind) noexcept {
	wxk::Guard([&] { Unwrap(editor)->AddPage(new ManagedStockPage(userdata, static_cast<wxStockPreferencesPage::Kind>(kind))); });
}

WXK_FUNCTION(void) wxk_PreferencesEditor_Show(wxk_PreferencesEditor* editor, wxk_Window* parent) noexcept {
	wxk::Guard([&] { Unwrap(editor)->Show(static_cast<wxWindow*>(wxk::Unwrap(parent))); });
}

WXK_FUNCTION(void) wxk_PreferencesEditor_Dismiss(wxk_PreferencesEditor* editor) noexcept {
	wxk::Guard([&] { Unwrap(editor)->Dismiss(); });
}

WXK_FUNCTION(void) wxk_PreferencesEditor_Delete(wxk_PreferencesEditor* editor) noexcept {
	wxk::Guard([&] { delete Unwrap(editor); });
}

WXK_FUNCTION(uint8_t) wxk_PreferencesEditor_ShouldApplyChangesImmediately(void) noexcept {
	return wxk::Guard<uint8_t>(0, [] { return static_cast<uint8_t>(wxPreferencesEditor::ShouldApplyChangesImmediately() ? 1 : 0); });
}

WXK_FUNCTION(uint8_t) wxk_PreferencesEditor_ShownModally(void) noexcept {
	return wxk::Guard<uint8_t>(0, [] { return static_cast<uint8_t>(wxPreferencesEditor::ShownModally() ? 1 : 0); });
}
