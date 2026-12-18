#include "shim.h"

#include <wx/dataview.h>

WXK_FUNCTION(void) wxk_DataViewItems_Add(wxk_DataViewItems* items, wxk_ItemId item) noexcept {
	wxk::Guard([&] { reinterpret_cast<wxDataViewItemArray*>(items)->push_back(wxDataViewItem(wxk::ItemPointer(item))); });
}

WXK_FUNCTION(void) wxk_DataViewItemAttr_Set(wxk_DataViewItemAttr* attr, wxk_Colour foreground, wxk_Colour background, uint8_t bold, uint8_t italic, uint8_t strikethrough) noexcept {
	wxk::Guard([&] {
		auto* set = reinterpret_cast<wxDataViewItemAttr*>(attr);
		if (foreground.valid != 0) set->SetColour(wxk::FromColour(foreground));
		if (background.valid != 0) set->SetBackgroundColour(wxk::FromColour(background));
		set->SetBold(bold != 0);
		set->SetItalic(italic != 0);
		set->SetStrikethrough(strikethrough != 0);
	});
}
