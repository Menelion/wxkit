// One format per file, so static linking pulls in only the formats added.
#include "../shim.h"

#include <wx/imagjpeg.h>

WXK_FUNCTION(void) wxk_Image_AddJpegHandler(void) noexcept {
	wxk::Guard([] {
		wxk::AddImageHandler<wxJPEGHandler>(wxBITMAP_TYPE_JPEG);
	});
}
