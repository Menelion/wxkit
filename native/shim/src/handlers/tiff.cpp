// One format per file, so static linking pulls in only the formats added.
#include "../shim.h"

#include <wx/imagtiff.h>

WXK_FUNCTION(void) wxk_Image_AddTiffHandler(void) noexcept {
	wxk::Guard([] {
		wxk::AddImageHandler<wxTIFFHandler>(wxBITMAP_TYPE_TIFF);
	});
}
