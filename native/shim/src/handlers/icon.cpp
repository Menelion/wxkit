// One format per file, so static linking pulls in only the formats added.
#include "../shim.h"

#include <wx/imagbmp.h>

WXK_FUNCTION(void) wxk_Image_AddIconHandler(void) noexcept {
	wxk::Guard([] {
		wxk::AddImageHandler<wxICOHandler>(wxBITMAP_TYPE_ICO);
		wxk::AddImageHandler<wxCURHandler>(wxBITMAP_TYPE_CUR);
		wxk::AddImageHandler<wxANIHandler>(wxBITMAP_TYPE_ANI);
	});
}
