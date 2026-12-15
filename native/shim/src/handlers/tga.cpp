// One format per file, so static linking pulls in only the formats added.
#include "../shim.h"

#include <wx/imagtga.h>

WXK_FUNCTION(void) wxk_Image_AddTgaHandler(void) noexcept {
	wxk::Guard([] {
		wxk::AddImageHandler<wxTGAHandler>(wxBITMAP_TYPE_TGA);
	});
}
