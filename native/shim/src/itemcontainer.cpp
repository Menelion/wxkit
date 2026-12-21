#include "shim.h"

#include <wx/ctrlsub.h>

namespace {

wxItemContainerImmutable& Items(wxk_Window* control) {
	return dynamic_cast<wxItemContainerImmutable&>(*wxk::Unwrap(control));
}

} // namespace

WXK_FUNCTION(int32_t) wxk_ItemContainer_GetCount(wxk_Window* control) noexcept {
	return wxk::Guard<int32_t>(0, [&] { return static_cast<int32_t>(Items(control).GetCount()); });
}

WXK_FUNCTION(wxk_String*) wxk_ItemContainer_GetItem(wxk_Window* control, int32_t index) noexcept {
	return wxk::Guard<wxk_String*>(nullptr, [&] { return wxk::ToUtf16(Items(control).GetString(static_cast<unsigned int>(index))); });
}

WXK_FUNCTION(void) wxk_ItemContainer_SetItem(wxk_Window* control, int32_t index, const char16_t* text, size_t textLength) noexcept {
	wxk::Guard([&] { Items(control).SetString(static_cast<unsigned int>(index), wxk::FromUtf16(text, textLength)); });
}

WXK_FUNCTION(wxk_StringArray*) wxk_ItemContainer_GetItems(wxk_Window* control) noexcept {
	return wxk::Guard<wxk_StringArray*>(nullptr, [&] { return wxk::Wrap(new wxArrayString(Items(control).GetStrings())); });
}
