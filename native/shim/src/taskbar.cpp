#include "shim.h"

#include <wx/menu.h>
#include <wx/taskbar.h>
#include <wx/weakref.h>

namespace {

// wxWidgets doesn't delete the menu GetPopupMenu returns; .NET owns it.
class ManagedTaskBarIcon final : public wxTaskBarIcon {
public:
	explicit ManagedTaskBarIcon(wxTaskBarIconType type) : wxTaskBarIcon(type) {}

	wxWeakRef<wxMenu> menu;

protected:
	wxMenu* GetPopupMenu() override { return menu; }
};

ManagedTaskBarIcon* IconOf(wxk_EvtHandler* icon) {
	return static_cast<ManagedTaskBarIcon*>(static_cast<wxTaskBarIcon*>(wxk::Unwrap(icon)));
}

}

WXK_FUNCTION(wxk_EvtHandler*) wxk_ManagedTaskBarIcon_new(int32_t type) noexcept {
	const wxTaskBarIconType iconType = type < 0 ? wxTBI_DEFAULT_TYPE : static_cast<wxTaskBarIconType>(type);
	return wxk::Guard<wxk_EvtHandler*>(nullptr, [&]() -> wxk_EvtHandler* { return wxk::Wrap(static_cast<wxEvtHandler*>(new ManagedTaskBarIcon(iconType))); });
}

WXK_FUNCTION(void) wxk_ManagedTaskBarIcon_SetMenu(wxk_EvtHandler* icon, wxk_Menu* menu) noexcept {
	wxk::Guard([&] { IconOf(icon)->menu = wxk::Unwrap(menu); });
}

WXK_FUNCTION(void) wxk_ManagedTaskBarIcon_Destroy(wxk_EvtHandler* icon) noexcept {
	wxk::Guard([&] {
		ManagedTaskBarIcon* taskBarIcon = IconOf(icon);
		taskBarIcon->menu = nullptr;
		taskBarIcon->RemoveIcon();
		taskBarIcon->Destroy();
	});
}
