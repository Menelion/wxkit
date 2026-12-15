#include "shim.h"

#if wxUSE_ACCESSIBILITY

#include <wx/access.h>

// .NET returns these values.
static_assert(wxACC_FAIL == 0 && wxACC_FALSE == 1 && wxACC_OK == 2 && wxACC_NOT_IMPLEMENTED == 3 && wxACC_NOT_SUPPORTED == 4 && wxACC_INVALID_ARG == 5);

// The window takes ownership and deletes its old one, whose name the new one keeps.
WXK_FUNCTION(uint8_t) wxk_Window_GiveAccessible(wxk_Window* window, wxk_Accessible* accessible) noexcept {
	return wxk::Guard<uint8_t>(0, [&]() -> uint8_t {
		wxWindow* owner = wxk::Unwrap(window);
		auto* given = reinterpret_cast<wxAccessible*>(accessible);
		wxAccessible* previous = owner->GetAccessible();
		if (given == nullptr) {
			if (previous == nullptr) return 1;
			given = owner->CreateAccessible();
			if (given == nullptr && !previous->GetNameOverride().empty()) given = new wxAccessible(owner);
			if (given == nullptr) {
				owner->SetAccessible(nullptr);
				return 1;
			}
		}
		if (previous != nullptr) given->SetNameOverride(previous->GetNameOverride());
		owner->SetAccessible(given);
		return 1;
	});
}

#else

WXK_FUNCTION(uint8_t) wxk_Window_GiveAccessible(wxk_Window*, wxk_Accessible*) noexcept {
	return 0;
}

#endif
