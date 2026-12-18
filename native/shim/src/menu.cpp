#include "shim.h"

#include <wx/menu.h>

// What wxWindow::PopupMenu is showing, which no header declares.
extern wxMenu* wxCurrentPopupMenu;

namespace {

// Unlike wxMenu::FindItem, gives the item rather than its id, which items can share.
wxMenuItem* FindItemByLabel(const wxMenu& menu, const wxString& label) {
	for (wxMenuItemList::compatibility_iterator node = menu.GetMenuItems().GetFirst(); node; node = node->GetNext()) {
		wxMenuItem* item = node->GetData();
		if (item->IsSubMenu()) {
			wxMenuItem* found = FindItemByLabel(*item->GetSubMenu(), label);
			if (found != nullptr) return found;
		}
		if (!item->IsSeparator() && item->GetItemLabelText() == label) return item;
	}
	return nullptr;
}

} // namespace

WXK_FUNCTION(wxk_MenuItem*) wxk_Menu_FindItemByLabel(wxk_Menu* menu, const char16_t* label, size_t labelLength) noexcept {
	return wxk::Guard<wxk_MenuItem*>(nullptr, [&]() -> wxk_MenuItem* {
		wxString text = wxMenuItem::GetLabelText(wxk::FromUtf16(label, labelLength));
		return wxk::Wrap(FindItemByLabel(*static_cast<wxMenu*>(wxk::Unwrap(menu)), text));
	});
}

// By address, so item can have been deleted, and by id, in case another is there now.
WXK_FUNCTION(uint8_t) wxk_Menu_HasItem(wxk_Menu* menu, const wxk_MenuItem* item, int32_t id) noexcept {
	return wxk::Guard<uint8_t>(0, [&]() -> uint8_t {
		const wxMenuItemList& items = static_cast<wxMenu*>(wxk::Unwrap(menu))->GetMenuItems();
		for (wxMenuItemList::compatibility_iterator node = items.GetFirst(); node; node = node->GetNext()) {
			if (reinterpret_cast<const wxk_MenuItem*>(node->GetData()) == item) return node->GetData()->GetId() == id ? 1 : 0;
		}
		return 0;
	});
}

// Not by the menu's invoking window, which the macOS Dock icon never clears.
WXK_FUNCTION(uint8_t) wxk_Menu_IsPoppingUp(wxk_Menu* menu) noexcept {
	return wxk::Guard<uint8_t>(0, [&]() -> uint8_t { return wxk::Unwrap(menu) == wxCurrentPopupMenu ? 1 : 0; });
}

WXK_FUNCTION(uint8_t) wxk_MenuBar_GetAutoWindowMenu(void) noexcept {
#ifdef __WXOSX__
	return wxk::Guard<uint8_t>(0, []() -> uint8_t { return wxMenuBar::GetAutoWindowMenu() ? 1 : 0; });
#else
	return 0;
#endif
}

WXK_FUNCTION(void) wxk_MenuBar_SetAutoWindowMenu(uint8_t enable) noexcept {
#ifdef __WXOSX__
	wxk::Guard([&] { wxMenuBar::SetAutoWindowMenu(enable != 0); });
#else
	(void)enable;
#endif
}
