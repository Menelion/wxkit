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

WXK_FUNCTION(uint8_t) wxk_DataViewCtrl_DeleteColumn(wxk_Window* view, wxk_DataViewColumn* column) noexcept {
	return wxk::Guard<uint8_t>(0, [&]() -> uint8_t {
		auto* control = static_cast<wxDataViewCtrl*>(wxk::Unwrap(view));
		wxDataViewColumn* deleted = wxk::Unwrap(column);
		if (!control->DeleteColumn(deleted)) return 0;
		// The control would otherwise keep the deleted column as its expander, so the first column,
		// which is the default, takes its place. wxGTK can't take none, so with no column left it
		// keeps the deleted one, which only GetExpanderColumn gives.
		if (control->GetExpanderColumn() == deleted) {
			if (control->GetColumnCount() > 0) control->SetExpanderColumn(control->GetColumn(0));
#ifndef __WXGTK__
			else control->SetExpanderColumn(nullptr);
#endif
		}
#ifdef wxHAS_GENERIC_DATAVIEWCTRL
		// The generic control drops the column without deleting it, where wxGTK and wxOSX delete it.
		delete deleted;
#endif
		return 1;
	});
}

WXK_FUNCTION(uint8_t) wxk_DataViewListCtrl_ReadValue(wxk_Window* list, wxk_Variant* value, int32_t row, int32_t column) noexcept {
	return wxk::Guard<uint8_t>(0, [&]() -> uint8_t {
		const auto& rows = static_cast<wxDataViewListCtrl*>(wxk::Unwrap(list))->GetStore()->m_data;
		if (row < 0 || column < 0 || static_cast<size_t>(row) >= rows.size() || static_cast<size_t>(column) >= rows[row]->m_values.size()) return 0;
		if (value != nullptr) *wxk::Unwrap(value) = rows[row]->m_values[column];
		return 1;
	});
}
