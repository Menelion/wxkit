#include "shim.h"

#include <wx/progdlg.h>
#include <wx/tracker.h>
#include <wx/weakref.h>

namespace {

// Runs after wxEvtHandler's destructor, so .NET hears of it after every event, even the destroy event.
class Tracker final : public wxTrackerNode {
public:
	Tracker(wxk_Callback onDestroy, void* userdata) : _onDestroy(onDestroy), _userdata(userdata) {}

	void OnObjectDestroy() override {
		const wxk_Callback onDestroy = _onDestroy;
		void* const userdata = _userdata;
		delete this;
		onDestroy(userdata);
	}

private:
	wxk_Callback _onDestroy;
	void* _userdata;
};

#ifdef __WXMSW__
// wxMSW's native progress dialog keeps its parent but isn't destroyed with it.
class ProgressParent final : public wxTrackerNode {
public:
	explicit ProgressParent(wxProgressDialog* dialog) : _dialog(dialog) {}

	void OnObjectDestroy() override {
		// SetTopParent is protected.
		struct Access : wxProgressDialog {
			static void Forget(wxProgressDialog& dialog) { (dialog.*(&Access::SetTopParent))(nullptr); }
		};
		if (_dialog) Access::Forget(*_dialog);
		delete this;
	}

private:
	wxWeakRef<wxProgressDialog> _dialog;
};
#endif

} // namespace

WXK_FUNCTION(uint8_t) wxk_EvtHandler_Track(wxk_EvtHandler* handler, wxk_Callback onDestroy, void* userdata) noexcept {
	return wxk::Guard<uint8_t>(0, [&]() -> uint8_t {
		wxk::Unwrap(handler)->AddNode(new Tracker(onDestroy, userdata));
		return 1;
	});
}

WXK_FUNCTION(void) wxk_ProgressDialog_WatchParent(wxk_Window* dialog) noexcept {
	wxk::Guard([&] {
#ifdef __WXMSW__
		auto* const progress = static_cast<wxProgressDialog*>(wxk::Unwrap(dialog));
		if (wxWindow* const parent = progress->GetParent()) parent->AddNode(new ProgressParent(progress));
#else
		(void)dialog;
#endif
	});
}

WXK_FUNCTION(const wxk_ClassInfo*) wxk_Object_GetClassInfo(wxk_Object* object) noexcept {
	return wxk::Guard<const wxk_ClassInfo*>(nullptr, [&] { return wxk::Wrap(wxk::Unwrap(object)->GetClassInfo()); });
}

WXK_FUNCTION(wxk_String*) wxk_ClassInfo_GetClassName(const wxk_ClassInfo* info) noexcept {
	return wxk::Guard<wxk_String*>(nullptr, [&] { return wxk::ToUtf16(wxk::Unwrap(info)->GetClassName()); });
}

WXK_FUNCTION(const wxk_ClassInfo*) wxk_ClassInfo_GetBaseClass(const wxk_ClassInfo* info) noexcept {
	return wxk::Guard<const wxk_ClassInfo*>(nullptr, [&] { return wxk::Wrap(wxk::Unwrap(info)->GetBaseClass1()); });
}

WXK_FUNCTION(void) wxk_Object_Free(wxk_Object* object) noexcept {
	wxk::Guard([&] { delete wxk::Unwrap(object); });
}
