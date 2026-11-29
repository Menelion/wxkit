#include "shim.h"

#include <wx/menu.h>

namespace {

// As wxMenu::FindItem searches by label, in the menu and then in each submenu before the items
// after it, but giving the item rather than its id, which other items can share.
wxMenuItem* FindItemByLabel(const wxMenu& menu, const wxString& label) {
	for (wxMenuItemList::compatibility_iterator node = menu.GetMenuItems().GetFirst(); node; node = node->GetNext()) {
		wxMenuItem* item = node->GetData();
		if (item->IsSubMenu()) {
			wxMenuItem* found = FindItemByLabel(*item->GetSubMenu(), label);
			if (found != nullptr) return found;
		}
		// A submenu is found by its own label too.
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
