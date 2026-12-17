#include "shim.h"

#include <wx/addremovectrl.h>
#include <wx/stockitem.h>

namespace {

uint8_t (*canCallback)(void* userdata, uint8_t add) = nullptr;
void (*actCallback)(void* userdata, uint8_t add) = nullptr;
void (*freeCallback)(void* userdata) = nullptr;

class ManagedAdaptor final : public wxAddRemoveAdaptor {
public:
	ManagedAdaptor(wxWindow* items, void* userdata) : _items(items), _userdata(userdata) {}
	ManagedAdaptor(const ManagedAdaptor&) = delete;
	ManagedAdaptor& operator=(const ManagedAdaptor&) = delete;
	~ManagedAdaptor() override {
		if (freeCallback != nullptr) freeCallback(_userdata);
	}

	wxWindow* GetItemsCtrl() const override { return _items; }
	bool CanAdd() const override { return canCallback != nullptr && canCallback(_userdata, 1) != 0; }
	bool CanRemove() const override { return canCallback != nullptr && canCallback(_userdata, 0) != 0; }
	void OnAdd() override {
		if (actCallback != nullptr) actCallback(_userdata, 1);
	}
	void OnRemove() override {
		if (actCallback != nullptr) actCallback(_userdata, 0);
	}

private:
	wxWindow* _items;
	void* _userdata;
};

wxAddRemoveCtrl* Unwrap(wxk_Window* control) {
	return static_cast<wxAddRemoveCtrl*>(wxk::Unwrap(control));
}

// wxMSW's buttons are labeled with symbols, which screen readers read as such, and wxGTK's are tools without text.
void Name(wxAddRemoveCtrl* control, const wxString& add, const wxString& remove) {
	control->SetButtonsToolTips(add, remove);
	if (wxWindow* button = control->FindWindow(wxID_ADD)) button->SetAccessibleName(add);
	if (wxWindow* button = control->FindWindow(wxID_REMOVE)) button->SetAccessibleName(remove);
}

} // namespace

WXK_FUNCTION(void) wxk_AddRemoveCtrl_SetCallbacks(uint8_t (*can)(void* userdata, uint8_t add), void (*act)(void* userdata, uint8_t add), void (*onFree)(void* userdata)) noexcept {
	canCallback = can;
	actCallback = act;
	freeCallback = onFree;
}

WXK_FUNCTION(uint8_t) wxk_AddRemoveCtrl_SetAdaptor(wxk_Window* control, wxk_Window* items, void* userdata) noexcept {
	return wxk::Guard<uint8_t>(0, [&]() -> uint8_t {
		wxAddRemoveCtrl* target = Unwrap(control);
		target->SetAdaptor(new ManagedAdaptor(wxk::Unwrap(items), userdata));
		Name(target, wxGetStockLabel(wxID_ADD, wxSTOCK_NOFLAGS), wxGetStockLabel(wxID_REMOVE, wxSTOCK_NOFLAGS));
		return 1;
	});
}

WXK_FUNCTION(void) wxk_AddRemoveCtrl_SetButtonsToolTips(wxk_Window* control, const char16_t* add, size_t addLength, const char16_t* remove, size_t removeLength) noexcept {
	wxk::Guard([&] { Name(Unwrap(control), wxk::FromUtf16(add, addLength), wxk::FromUtf16(remove, removeLength)); });
}
