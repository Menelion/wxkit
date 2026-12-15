// One format per file, so static linking pulls in only the formats added.
#include "../shim.h"

#include <wx/imagiff.h>

WXK_FUNCTION(void) wxk_Image_AddIffHandler(void) noexcept {
	wxk::Guard([] {
		wxk::AddImageHandler<wxIFFHandler>(wxBITMAP_TYPE_IFF);
	});
}
