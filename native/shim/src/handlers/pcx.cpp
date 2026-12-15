// One format per file, so static linking pulls in only the formats added.
#include "../shim.h"

#include <wx/imagpcx.h>

WXK_FUNCTION(void) wxk_Image_AddPcxHandler(void) noexcept {
	wxk::Guard([] {
		wxk::AddImageHandler<wxPCXHandler>(wxBITMAP_TYPE_PCX);
	});
}
