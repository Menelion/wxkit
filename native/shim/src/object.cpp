#include "shim.h"

#include <wx/progdlg.h>
#include <wx/tracker.h>
#include <wx/weakref.h>

namespace {

// wxTrackable notifies its nodes from its own destructor, which runs after wxEvtHandler's. By
// then the handler's bound functors are gone, so .NET hears about the object last, after every
// event it will ever get, including the window's own destroy event.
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
// Makes a progress dialog forget its parent as the parent is destroyed. wxMSW's native one keeps
// the parent, but isn't one of its children, which are destroyed with it, so destroying the dialog
// afterwards would use the parent once it is freed.
class ProgressParent final : public wxTrackerNode {
public:
	explicit ProgressParent(wxProgressDialog* dialog) : _dialog(dialog) {}

	void OnObjectDestroy() override {
		// SetTopParent is protected, and a derived class can name it.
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
