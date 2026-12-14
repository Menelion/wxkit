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
#endif
#ifdef __WXGTK__
	#include <cerrno>
	#include <csignal>
	#include <sys/wait.h>
	#include <unistd.h>
// The shim is built without GTK's headers, so the calls it makes are declared here. A
// GtkTextDirection is none, left to right, or right to left. A GPid is a pid_t on Linux.
extern "C" {
int gtk_widget_get_default_direction(void);
void gtk_widget_set_default_direction(int direction);
const char* glib_check_version(unsigned int major, unsigned int minor, unsigned int micro);
void* g_child_watch_source_new(pid_t pid);
void g_set_prgname(const char* name);
void g_set_application_name(const char* name);
}
#endif

namespace {

// Whether the application takes calls to run later. .NET posts from any thread, including its
// finalizer's, and the application is deleted once it exits, so a post and the exit take turns.
std::mutex callsGate;
bool takesCalls = false;

void TakeCalls(bool take) {
	const std::lock_guard<std::mutex> lock(callsGate);
	takesCalls = take;
}

// Where a failed wxWidgets assertion goes: .NET's Application.AssertFailed, once it registers.
std::atomic<wxk_AssertCallback> assertCallback{nullptr};
thread_local bool inAssert = false;

// Replaces wxWidgets' handler, which would show a dialog, for assertions on any thread, before the
// application runs too. One that fails while another is reported, such as in .NET's handler, is
// left out rather than recursing.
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

// Installed when the library loads, so that no assertion ever shows wxWidgets' dialog.
const struct AssertHandlerInstaller {
	AssertHandlerInstaller() {
		wxSetAssertHandler(OnAssert);
	}
} assertHandlerInstaller;

// Where macOS's requests of the application go: .NET's Application, once it registers.
wxk_AppRequestCallback requestCallback = nullptr;
// Whether macOS puts windows in tabs, which wxWidgets turns off as the application launches.
bool automaticTabbing = false;

#ifdef __WXOSX__
bool Request(int32_t kind, const wxArrayString& items) {
	if (requestCallback == nullptr) return false;
	std::vector<wxk_String*> strings;
	strings.reserve(items.size());
	for (const wxString& item : items) strings.push_back(wxk::ToUtf16(item));
	return requestCallback(kind, strings.data(), static_cast<int32_t>(strings.size())) != 0;
}
#endif

// The application's names, as .NET sets them, which may be before it runs: its name, the name it
// shows, its vendor's, and the name its vendor shows. An empty one is wxWidgets' default, which
// setting it to empty goes back to.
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
		// X11 names a window's class after GTK's program name, which the shim gives GTK no command
		// line to take, so it is the application's ID, or else its name. wxWidgets gives Wayland
		// the ID itself.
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

// The direction the application gives what has no window to take it from, such as a new frame or
// a message box with no parent, or wxLayout_Default to follow the UI locale.
wxLayoutDirection layoutDirection = wxLayout_Default;
#ifdef __WXGTK__
// GTK's own default, from its translations, which wxLayout_Default goes back to.
int gtkDirection = 0;

// GTK lays out a window it makes, such as a message box, in its default direction. It is set
// once GTK has started.
void ApplyGtkDirection() {
	if (gtkDirection == 0) gtkDirection = gtk_widget_get_default_direction();
	gtk_widget_set_default_direction(layoutDirection == wxLayout_RightToLeft ? 2 : layoutDirection == wxLayout_LeftToRight ? 1 : gtkDirection);
}
#endif

class App final : public wxApp {
public:
	App(wxk_AppInitCallback onInit, void* userdata) : _onInit(onInit), _userdata(userdata) {}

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
	wxk_AppInitCallback _onInit;
	void* _userdata;
};

#ifdef __WXMSW__
// wxWidgets registers its window classes as the executable's, whose name screen readers know an
// application by, and keep its settings under. Its own resources, such as its cursors, are in the
// executable when it is linked into the application, but otherwise in wxkitnative.dll, so their
// module is looked up from an address in this file either way.
HINSTANCE ThisModule() {
	HMODULE module = nullptr;
	::GetModuleHandleExW(GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS | GET_MODULE_HANDLE_EX_FLAG_UNCHANGED_REFCOUNT, reinterpret_cast<LPCWSTR>(&ThisModule), &module);
	return module;
}
#endif

#ifdef __WXGTK__
// GLib before 2.74 watches child processes with a SIGCHLD handler of its own. It installs it over
// whatever handler there was, and sets SIGCHLD back to its default once it watches no child.
// .NET learns that its own children exit from SIGCHLD, and installs its handler only once, so
// after a web view's helper processes are watched and let go, .NET never sees another child exit
// (#25). One watch kept for the whole process keeps GLib from ever setting the default back. It
// is made before .NET starts a process, which is when .NET installs its handler, so .NET's goes
// over GLib's and calls it. GLib 2.74 and later watch with a pidfd, and leave SIGCHLD alone.
void KeepGLibFromResettingSigChld() {
	if (glib_check_version(2, 74, 0) == nullptr) return;
	// The watch is of a child that has exited, which GLib reaps as it starts watching, so it never
	// waits for it, or warns that something else reaped it.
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
