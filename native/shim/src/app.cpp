#include "shim.h"
#include <atomic>
#include <cstdio>
#include <mutex>
#include <vector>

#ifdef __WXMSW__
	#include <wx/msw/private.h>
#endif
#ifdef __WXOSX__
	#include <pthread.h>
	#include <wx/menu.h>
#endif
#ifdef __WXGTK__
	#include <cerrno>
	#include <csignal>
	#include <sys/wait.h>
	#include <unistd.h>
	#include "gtk.h"
#endif

namespace {

// .NET posts from any thread, and the app is deleted once it exits, so posts and exit take turns.
std::mutex callsGate;
bool takesCalls = false;

void TakeCalls(bool take) {
	const std::lock_guard<std::mutex> lock(callsGate);
	takesCalls = take;
}

std::atomic<wxk_AssertCallback> assertCallback{nullptr};
thread_local bool inAssert = false;

void OnAssert(const wxString& file, int line, const wxString& function, const wxString& condition, const wxString& message) {
	if (inAssert) return;
	inAssert = true;
	wxk_AssertCallback callback = assertCallback.load();
	if (callback != nullptr) {
		callback(wxk::ToUtf16(file), line, wxk::ToUtf16(function), wxk::ToUtf16(condition), wxk::ToUtf16(message));
	} else {
		wxString text = wxString::Format("wxWidgets assertion \"%s\" failed in %s at %s:%d: %s\n", condition, function, file, line, message);
#ifdef __WXMSW__
		::OutputDebugStringW(text.wc_str());
#else
		fputs(text.utf8_str(), stderr);
#endif
	}
	inAssert = false;
}

// At load, so no assertion ever shows wxWidgets' dialog.
const struct AssertHandlerInstaller {
	AssertHandlerInstaller() {
		wxSetAssertHandler(OnAssert);
	}
} assertHandlerInstaller;

wxk_AppRequestCallback requestCallback = nullptr;
wxk_AppSessionCallback sessionCallback = nullptr;
// wxWidgets turns macOS's window tabbing off at launch.
bool automaticTabbing = false;

#ifdef __WXOSX__
// wxOSX shows About, Preferences, and Exit in the application menu, as items of the menu bar's own
// menu with the same ids, and hides the application's. Their commands and their UpdateUI then
// start at that menu, and never reach the application's, where MenuItem.Click is bound, so this
// gives them to it first, as they would be on Windows and Linux. Returns -1 if it doesn't take
// the event.
int ForwardFromAppleMenu(wxEvent& event) {
	const wxEventType type = event.GetEventType();
	if (type != wxEVT_MENU && type != wxEVT_UPDATE_UI) return -1;
	const int id = event.GetId();
	if (id != wxApp::s_macAboutMenuItemId && id != wxApp::s_macPreferencesMenuItemId && id != wxApp::s_macExitMenuItemId) return -1;
	wxMenuBar* bar = wxMenuBar::MacGetInstalledMenuBar();
	if (bar == nullptr || event.GetEventObject() == nullptr || event.GetEventObject() != bar->OSXGetAppleMenu()) return -1;
	wxMenu* menu = nullptr;
	if (bar->FindItem(id, &menu) == nullptr || menu == nullptr) return -1;
	return menu->ProcessEventLocally(event) ? 1 : -1;
}

bool Request(int32_t kind, const wxArrayString& items) {
	if (requestCallback == nullptr) return false;
	std::vector<wxk_String*> strings;
	strings.reserve(items.size());
	for (const wxString& item : items) strings.push_back(wxk::ToUtf16(item));
	return requestCallback(kind, strings.data(), static_cast<int32_t>(strings.size())) != 0;
}
#endif

wxString names[5];

void ApplyName(int32_t kind) {
	if (wxTheApp == nullptr) return;
	const wxString& name = names[kind];
	switch (kind) {
	case WXK_APP_NAME:
	case WXK_APP_ID:
		if (kind == WXK_APP_NAME) wxTheApp->SetAppName(name);
		else wxTheApp->SetClassName(name);
#ifdef __WXGTK__
		// X11 takes the window class from GTK's program name, which gets no command line here.
		g_set_prgname((names[WXK_APP_ID].empty() ? wxTheApp->GetAppName() : names[WXK_APP_ID]).utf8_str());
#endif
		break;
	case WXK_APP_DISPLAY_NAME:
		wxTheApp->SetAppDisplayName(name);
#ifdef __WXGTK__
		g_set_application_name(wxTheApp->GetAppDisplayName().utf8_str());
#endif
		break;
	case WXK_APP_VENDOR_NAME:
		wxTheApp->SetVendorName(name);
		break;
	case WXK_APP_VENDOR_DISPLAY_NAME:
		wxTheApp->SetVendorDisplayName(name);
		break;
	default:
		break;
	}
}

wxLayoutDirection layoutDirection = wxLayout_Default;
#ifdef __WXGTK__
int gtkDirection = 0;

// GTK's own windows, such as message boxes, follow its default direction.
void ApplyGtkDirection() {
	if (gtkDirection == 0) gtkDirection = gtk_widget_get_default_direction();
	gtk_widget_set_default_direction(layoutDirection == wxLayout_RightToLeft ? 2 : layoutDirection == wxLayout_LeftToRight ? 1 : gtkDirection);
}
#endif

class App final : public wxApp {
public:
	App(wxk_AppInitCallback onInit, void* userdata) : _onInit(onInit), _userdata(userdata) {
		// Bound handlers come before wxApp's event table, whose handlers this skips to.
		Bind(wxEVT_QUERY_END_SESSION, &App::OnSession, this);
		Bind(wxEVT_END_SESSION, &App::OnSession, this);
	}

	// wxApp::OnInit parses the command line, which belongs to .NET, so it is not called.
	bool OnInit() override {
		for (int32_t kind = 0; kind < 4; kind++) ApplyName(kind);
#ifdef __WXGTK__
		if (layoutDirection != wxLayout_Default) ApplyGtkDirection();
#endif
		TakeCalls(true);
		if (_onInit(_userdata) != 0) return true;
		TakeCalls(false);
		return false;
	}

	int OnExit() override {
		TakeCalls(false);
		return wxApp::OnExit();
	}

	wxLayoutDirection GetLayoutDirection() const override {
		return layoutDirection != wxLayout_Default ? layoutDirection : wxApp::GetLayoutDirection();
	}

#ifdef __WXOSX__
	int FilterEvent(wxEvent& event) override {
		const int forwarded = ForwardFromAppleMenu(event);
		return forwarded != -1 ? forwarded : wxApp::FilterEvent(event);
	}

	void OSXOnWillFinishLaunching() override {
		wxApp::OSXOnWillFinishLaunching();
		OSXEnableAutomaticTabbing(automaticTabbing);
	}

	void MacOpenFiles(const wxArrayString& fileNames) override {
		Request(WXK_APP_REQUEST_OPEN_FILES, fileNames);
	}

	void MacPrintFiles(const wxArrayString& fileNames) override {
		Request(WXK_APP_REQUEST_PRINT_FILES, fileNames);
	}

	void MacOpenURL(const wxString& url) override {
		Request(WXK_APP_REQUEST_OPEN_URL, wxArrayString(1, &url));
	}

	void MacNewFile() override {
		Request(WXK_APP_REQUEST_NEW_FILE, wxArrayString());
	}

	void MacReopenApp() override {
		if (!Request(WXK_APP_REQUEST_REOPEN, wxArrayString())) wxApp::MacReopenApp();
	}
#endif

private:
	// wxWidgets' own handlers close the windows, or clean up and end the process, unless .NET
	// vetoes or handles the event.
	void OnSession(wxCloseEvent& event) {
		if (sessionCallback == nullptr) {
			event.Skip();
			return;
		}
		const int32_t kind = event.GetEventType() == wxEVT_QUERY_END_SESSION ? WXK_APP_SESSION_QUERY_END : WXK_APP_SESSION_END;
		const uint8_t answer = sessionCallback(kind, event.CanVeto() ? 1 : 0, event.GetLoggingOff() ? 1 : 0);
		if ((answer & WXK_APP_SESSION_VETO) != 0 && event.CanVeto()) {
			event.Veto();
			return;
		}
		if ((answer & WXK_APP_SESSION_HANDLED) == 0) event.Skip();
	}

	wxk_AppInitCallback _onInit;
	void* _userdata;
};

#ifdef __WXMSW__
// Window classes are the executable's, which screen readers know an app by. Resources are in
// whichever module holds this code.
HINSTANCE ThisModule() {
	HMODULE module = nullptr;
	::GetModuleHandleExW(GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS | GET_MODULE_HANDLE_EX_FLAG_UNCHANGED_REFCOUNT, reinterpret_cast<LPCWSTR>(&ThisModule), &module);
	return module;
}
#endif

#ifdef __WXGTK__
// GLib before 2.74 resets SIGCHLD to its default once it watches no child, and .NET installs
// its handler only once (#25). One watch kept for the process, made before .NET starts any
// process, prevents that.
void KeepGLibFromResettingSigChld() {
	if (glib_check_version(2, 74, 0) == nullptr) return;
	// An exited child, which GLib reaps as it starts watching, so it never waits for it.
	const pid_t child = fork();
	if (child < 0) return;
	if (child == 0) _exit(0);
	siginfo_t info{};
	while (waitid(P_PID, static_cast<id_t>(child), &info, WEXITED | WNOWAIT) != 0 && errno == EINTR) {
	}
	// Never unreferenced, since letting go of it would set SIGCHLD back to its default.
	g_child_watch_source_new(child);
}
#endif

} // namespace

WXK_FUNCTION(int32_t) wxk_App_Run(wxk_AppInitCallback onInit, void* userdata) noexcept {
	return wxk::Guard(-1, [&] {
#ifdef __WXMSW__
		wxSetInstance(::GetModuleHandleW(nullptr));
		wxSetResourceInstance(ThisModule());
#endif
#ifdef __WXGTK__
		KeepGLibFromResettingSigChld();
#endif
		App* app = new App(onInit, userdata);
		// wxMSW gives Windows the ID as it initializes, before OnInit, which is too late for it.
		app->SetClassName(names[WXK_APP_ID]);
		wxApp::SetInstance(app);
		int argc = 0;
		char* argv[] = {nullptr};
		return static_cast<int32_t>(wxEntry(argc, argv));
	});
}

// Can't throw: pthread_main_np is a C function.
WXK_FUNCTION(uint8_t) wxk_App_CanRunOnThisThread(void) noexcept {
#ifdef __WXOSX__
	// Cocoa only runs a user interface on the process's main thread.
	return pthread_main_np() != 0 ? 1 : 0;
#else
	return 1;
#endif
}

WXK_FUNCTION(uint8_t) wxk_App_CallAfter(wxk_Callback callback, void* userdata) noexcept {
	return wxk::Guard<uint8_t>(0, [&]() -> uint8_t {
		const std::lock_guard<std::mutex> lock(callsGate);
		if (!takesCalls || wxTheApp == nullptr) return 0;
		wxTheApp->CallAfter([callback, userdata] { callback(userdata); });
		return 1;
	});
}

WXK_FUNCTION(void) wxk_App_ExitMainLoop(void) noexcept {
	wxk::Guard([] {
		if (wxTheApp != nullptr) wxTheApp->ExitMainLoop();
	});
}

// Can't throw: storing a pointer in an atomic.
WXK_FUNCTION(void) wxk_App_SetAssertCallback(wxk_AssertCallback callback) noexcept {
	assertCallback.store(callback);
}

WXK_FUNCTION(void) wxk_App_SetLayoutDirection(int32_t direction) noexcept {
	wxk::Guard([direction] {
		layoutDirection = static_cast<wxLayoutDirection>(direction);
#ifdef __WXGTK__
		if (wxTheApp != nullptr) ApplyGtkDirection();
#endif
	});
}

WXK_FUNCTION(wxk_String*) wxk_Version_GetString(void) noexcept {
	return wxk::Guard<wxk_String*>(nullptr, [] { return wxk::ToUtf16(wxVERSION_STRING); });
}

WXK_FUNCTION(void) wxk_App_SetRequestCallback(wxk_AppRequestCallback callback) noexcept {
	requestCallback = callback;
}

// Can't throw: storing a pointer.
WXK_FUNCTION(void) wxk_App_SetSessionCallback(wxk_AppSessionCallback callback) noexcept {
	sessionCallback = callback;
}

WXK_FUNCTION(void) wxk_App_SetAutomaticTabbing(uint8_t enable) noexcept {
	wxk::Guard([&] {
		automaticTabbing = enable != 0;
#ifdef __WXOSX__
		if (wxTheApp != nullptr) wxTheApp->OSXEnableAutomaticTabbing(automaticTabbing);
#endif
	});
}

WXK_FUNCTION(void) wxk_App_SetName(int32_t kind, const char16_t* name, size_t nameLength) noexcept {
	wxk::Guard([&] {
		if (kind < 0 || kind > 4) return;
		names[kind] = wxk::FromUtf16(name, nameLength);
		ApplyName(kind);
	});
}

WXK_FUNCTION(wxk_String*) wxk_App_GetName(int32_t kind) noexcept {
	return wxk::Guard<wxk_String*>(nullptr, [&]() -> wxk_String* {
		if (kind < 0 || kind > 4) return nullptr;
		if (wxTheApp == nullptr) return wxk::ToUtf16(names[kind]);
		switch (kind) {
		case WXK_APP_ID:
			return wxk::ToUtf16(wxTheApp->GetClassName());
		case WXK_APP_NAME:
			return wxk::ToUtf16(wxTheApp->GetAppName());
		case WXK_APP_DISPLAY_NAME:
			return wxk::ToUtf16(wxTheApp->GetAppDisplayName());
		case WXK_APP_VENDOR_NAME:
			return wxk::ToUtf16(wxTheApp->GetVendorName());
		default:
			return wxk::ToUtf16(wxTheApp->GetVendorDisplayName());
		}
	});
}
