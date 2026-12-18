#include "shim.h"

#include <memory>

#include <wx/treectrl.h>

WXK_FUNCTION(wxk_Numbers*) wxk_TreeCtrl_GetChildren(wxk_Window* tree, wxk_ItemId item) noexcept {
	return wxk::Guard<wxk_Numbers*>(nullptr, [&] {
		auto* control = static_cast<wxTreeCtrl*>(wxk::Unwrap(tree));
		const wxTreeItemId parent(wxk::ItemPointer(item));
		auto children = std::make_unique<wxk_Numbers>();
		wxTreeItemIdValue cookie;
		for (wxTreeItemId child = control->GetFirstChild(parent, cookie); child.IsOk(); child = control->GetNextChild(parent, cookie)) {
			children->values.push_back(reinterpret_cast<intptr_t>(child.GetID()));
		}
		return children.release();
	});
}
