#include "shim.h"

#include <wx/dataview.h>

WXK_FUNCTION(void) wxk_DataViewItems_Add(wxk_DataViewItems* items, wxk_ItemId item) noexcept {
	wxk::Guard([&] { reinterpret_cast<wxDataViewItemArray*>(items)->push_back(wxDataViewItem(wxk::ItemPointer(item))); });
}
