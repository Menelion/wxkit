// One format per file, so static linking pulls in only the formats added.
#include "../shim.h"

#include <wx/imaggif.h>

WXK_FUNCTION(void) wxk_Image_AddGifHandler(void) noexcept {
	wxk::Guard([] {
		wxk::AddImageHandler<wxGIFHandler>(wxBITMAP_TYPE_GIF);
	});
}
