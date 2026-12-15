// One format per file, so static linking pulls in only the formats added.
#include "../shim.h"

#include <wx/imagwebp.h>

WXK_FUNCTION(void) wxk_Image_AddWebpHandler(void) noexcept {
	wxk::Guard([] {
		wxk::AddImageHandler<wxWEBPHandler>(wxBITMAP_TYPE_WEBP);
	});
}
