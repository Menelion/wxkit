// One format per file, so static linking pulls in only the formats added.
#include "../shim.h"

#include <wx/imagpnm.h>

WXK_FUNCTION(void) wxk_Image_AddPnmHandler(void) noexcept {
	wxk::Guard([] {
		wxk::AddImageHandler<wxPNMHandler>(wxBITMAP_TYPE_PNM);
	});
}
