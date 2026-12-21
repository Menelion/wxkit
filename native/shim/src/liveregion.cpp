#include "shim.h"

#ifdef __WXMSW__

#include <windows.h>
#include <commctrl.h>
#include <ole2.h>
#include <uiautomation.h>

#pragma comment(lib, "uiautomationcore.lib")
#pragma comment(lib, "comctl32.lib")
#pragma comment(lib, "oleaut32.lib")

namespace {

constexpr UINT_PTR SubclassId = 0x77786b6c;

// Raising on UiaHostProviderFromHwnd's provider succeeds but reaches no client.
class Announcer final : public IRawElementProviderSimple {
public:
	explicit Announcer(HWND hwnd) : _hwnd(hwnd) {}

	ULONG STDMETHODCALLTYPE AddRef() override { return static_cast<ULONG>(InterlockedIncrement(&_references)); }

	ULONG STDMETHODCALLTYPE Release() override {
		LONG left = InterlockedDecrement(&_references);
		if (left == 0) delete this;
		return static_cast<ULONG>(left);
	}

	HRESULT STDMETHODCALLTYPE QueryInterface(REFIID id, void** result) override {
		if (result == nullptr) return E_POINTER;
		if (id == __uuidof(IUnknown) || id == __uuidof(IRawElementProviderSimple)) {
			*result = static_cast<IRawElementProviderSimple*>(this);
			AddRef();
			return S_OK;
		}
		*result = nullptr;
		return E_NOINTERFACE;
	}

	HRESULT STDMETHODCALLTYPE get_ProviderOptions(ProviderOptions* options) override {
		*options = static_cast<ProviderOptions>(ProviderOptions_ServerSideProvider | ProviderOptions_UseComThreading);
		return S_OK;
	}

	HRESULT STDMETHODCALLTYPE GetPatternProvider(PATTERNID, IUnknown** pattern) override {
		*pattern = nullptr;
		return S_OK;
	}

	HRESULT STDMETHODCALLTYPE GetPropertyValue(PROPERTYID, VARIANT* value) override {
		value->vt = VT_EMPTY;
		return S_OK;
	}

	HRESULT STDMETHODCALLTYPE get_HostRawElementProvider(IRawElementProviderSimple** host) override {
		return UiaHostProviderFromHwnd(_hwnd, host);
	}

private:
	LONG _references = 1;
	HWND _hwnd;
};

// One provider per window, since UI Automation holds on to it across events.
LRESULT CALLBACK SubclassProc(HWND hwnd, UINT message, WPARAM wParam, LPARAM lParam, UINT_PTR, DWORD_PTR data) {
	auto* provider = reinterpret_cast<Announcer*>(data);
	if (message == WM_GETOBJECT && static_cast<LONG>(lParam) == static_cast<LONG>(UiaRootObjectId)) return UiaReturnRawElementProvider(hwnd, wParam, lParam, provider);
	if (message == WM_NCDESTROY) {
		UiaReturnRawElementProvider(hwnd, 0, 0, nullptr);
		RemoveWindowSubclass(hwnd, SubclassProc, SubclassId);
		provider->Release();
	}
	return DefSubclassProc(hwnd, message, wParam, lParam);
}

Announcer* Provider(HWND hwnd) {
	DWORD_PTR data = 0;
	if (GetWindowSubclass(hwnd, SubclassProc, SubclassId, &data)) return reinterpret_cast<Announcer*>(data);
	auto* provider = new Announcer(hwnd);
	if (!SetWindowSubclass(hwnd, SubclassProc, SubclassId, reinterpret_cast<DWORD_PTR>(provider))) {
		provider->Release();
		return nullptr;
	}
	return provider;
}

NotificationProcessing Processing(int32_t priority) {
	switch (priority) {
		case 0: return NotificationProcessing_All;
		case 1: return NotificationProcessing_CurrentThenMostRecent;
		default: return NotificationProcessing_ImportantMostRecent;
	}
}

} // namespace

WXK_FUNCTION(uint8_t) wxk_LiveRegion_Prepare(wxk_Window* window) noexcept {
	return wxk::Guard<uint8_t>(0, [&]() -> uint8_t {
		HWND hwnd = static_cast<HWND>(wxk::Unwrap(window)->GetHWND());
		return hwnd != nullptr && Provider(hwnd) != nullptr ? 1 : 0;
	});
}

WXK_FUNCTION(uint8_t) wxk_LiveRegion_Announce(wxk_Window* window, const char16_t* message, size_t messageLength, int32_t priority) noexcept {
	return wxk::Guard<uint8_t>(0, [&]() -> uint8_t {
		HWND hwnd = static_cast<HWND>(wxk::Unwrap(window)->GetHWND());
		Announcer* provider = hwnd != nullptr ? Provider(hwnd) : nullptr;
		if (provider == nullptr || !UiaClientsAreListening()) return 0;
		BSTR text = SysAllocStringLen(reinterpret_cast<const OLECHAR*>(message), static_cast<UINT>(messageLength));
		BSTR activity = SysAllocString(L"");
		HRESULT result = UiaRaiseNotificationEvent(provider, NotificationKind_Other, Processing(priority), text, activity);
		SysFreeString(activity);
		SysFreeString(text);
		return SUCCEEDED(result) ? 1 : 0;
	});
}

#elif defined(__WXOSX__)

#include <CoreFoundation/CoreFoundation.h>
#include <dispatch/dispatch.h>
#include <objc/message.h>
#include <objc/runtime.h>

// AppKit's, declared by hand with toll-free bridged CF types.
extern "C" void NSAccessibilityPostNotificationWithUserInfo(void* element, CFStringRef notification, CFDictionaryRef userInfo);

namespace {

struct PendingAnnouncement {
	CFStringRef message;
	long priority;
};

// On the next run loop pass, so VoiceOver speech from this one doesn't drown it out.
void PostAnnouncement(void* context) {
	auto* pending = static_cast<PendingAnnouncement*>(context);
	using SendId = void* (*)(void*, SEL);
	void* application = reinterpret_cast<SendId>(objc_msgSend)(reinterpret_cast<void*>(objc_getClass("NSApplication")), sel_registerName("sharedApplication"));
	CFNumberRef priority = CFNumberCreate(nullptr, kCFNumberLongType, &pending->priority);
	const void* keys[] = {CFSTR("AXAnnouncementKey"), CFSTR("AXPriorityKey")};
	const void* values[] = {pending->message, priority};
	CFDictionaryRef userInfo = CFDictionaryCreate(nullptr, keys, values, 2, &kCFTypeDictionaryKeyCallBacks, &kCFTypeDictionaryValueCallBacks);
	NSAccessibilityPostNotificationWithUserInfo(application, CFSTR("AXAnnouncementRequested"), userInfo);
	CFRelease(userInfo);
	CFRelease(priority);
	CFRelease(pending->message);
	delete pending;
}

} // namespace

WXK_FUNCTION(uint8_t) wxk_LiveRegion_Prepare(wxk_Window*) noexcept {
	return 1;
}

// NSAccessibilityPriorityLow, Medium, and High.
WXK_FUNCTION(uint8_t) wxk_LiveRegion_Announce(wxk_Window*, const char16_t* message, size_t messageLength, int32_t priority) noexcept {
	return wxk::Guard<uint8_t>(0, [&]() -> uint8_t {
		CFStringRef text = CFStringCreateWithCharacters(nullptr, reinterpret_cast<const UniChar*>(message), static_cast<CFIndex>(messageLength));
		if (text == nullptr) return 0;
		dispatch_async_f(dispatch_get_main_queue(), new PendingAnnouncement{text, priority == 0 ? 10L : priority == 1 ? 50L : 90L}, PostAnnouncement);
		return 1;
	});
}

#elif defined(__WXGTK__)

#include "gtk.h"

namespace {

constexpr int AtkLivePolite = 1;
constexpr int AtkLiveAssertive = 2;

// A GObject starts with its class, whose type is its first field.
std::size_t TypeOf(void* instance) {
	auto* type = *static_cast<std::size_t**>(instance);
	return *type;
}

void* Accessible(wxk_Window* window) {
	void* widget = wxk::Unwrap(window)->GetHandle();
	return widget != nullptr ? gtk_widget_get_accessible(widget) : nullptr;
}

} // namespace

WXK_FUNCTION(uint8_t) wxk_LiveRegion_Prepare(wxk_Window* window) noexcept {
	return wxk::Guard<uint8_t>(0, [&]() -> uint8_t { return Accessible(window) != nullptr ? 1 : 0; });
}

// ATK 2.50's notification signal carries a politeness; the older announcement signal doesn't.
WXK_FUNCTION(uint8_t) wxk_LiveRegion_Announce(wxk_Window* window, const char16_t* message, size_t messageLength, int32_t priority) noexcept {
	return wxk::Guard<uint8_t>(0, [&]() -> uint8_t {
		void* accessible = Accessible(window);
		if (accessible == nullptr) return 0;
		// The string owns the buffer utf8_str gives.
		const wxString string = wxk::FromUtf16(message, messageLength);
		const wxScopedCharBuffer text = string.utf8_str();
		std::size_t type = TypeOf(accessible);
		if (g_signal_lookup("notification", type) != 0) {
			g_signal_emit_by_name(accessible, "notification", text.data(), priority >= 2 ? AtkLiveAssertive : AtkLivePolite);
			return 1;
		}
		if (g_signal_lookup("announcement", type) != 0) {
			g_signal_emit_by_name(accessible, "announcement", text.data());
			return 1;
		}
		return 0;
	});
}

#else

WXK_FUNCTION(uint8_t) wxk_LiveRegion_Prepare(wxk_Window*) noexcept {
	return 0;
}

WXK_FUNCTION(uint8_t) wxk_LiveRegion_Announce(wxk_Window*, const char16_t*, size_t, int32_t) noexcept {
	return 0;
}

#endif
