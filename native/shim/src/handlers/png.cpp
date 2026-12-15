// One format per file, so static linking pulls in only the formats added.
#include "../shim.h"

#include <wx/imagpng.h>

WXK_FUNCTION(void) wxk_Image_AddPngHandler(void) noexcept {
	wxk::Guard([] {
		wxk::AddImageHandler<wxPNGHandler>(wxBITMAP_TYPE_PNG);
	});
}
