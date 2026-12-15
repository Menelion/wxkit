#include "shim.h"
#include <wx/anybutton.h>
#include <wx/stattext.h>
#include <cstddef>

// wxGTK labels a multi-widget control's outer widget, so Orca reads the focused one without it.

#ifdef __WXGTK__

#include "gtk.h"

namespace {

// GLib's GList layout.
struct ListNode {
	void* data;
	ListNode* next;
	ListNode* previous;
};

void* Focusable(void* widget) {
	if (gtk_widget_get_can_focus(widget)) return widget;
	if (!g_type_check_instance_is_a(widget, gtk_container_get_type())) return nullptr;
	ListNode* children = static_cast<ListNode*>(gtk_container_get_children(widget));
	void* found = nullptr;
	for (ListNode* node = children; node != nullptr && found == nullptr; node = node->next) found = Focusable(node->data);
	g_list_free(children);
	return found;
}

void* Accessible(wxWindow* window) {
	GtkWidget* connect = window->GetConnectWidget();
	void* inner = connect == nullptr ? nullptr : Focusable(connect);
	if (inner == nullptr) inner = window->GetHandle();
	return inner == nullptr ? nullptr : gtk_widget_get_accessible(inner);
}

}

namespace wxk {

wxString AccessibleName(wxWindow* window) {
	void* accessible = Accessible(window);
	const char* name = accessible == nullptr ? nullptr : atk_object_get_name(accessible);
	return name == nullptr ? wxString() : wxString::FromUTF8(name);
}

void SetPlatformAccessibleName(wxWindow* window, const wxString& name) {
	if (void* accessible = Accessible(window)) atk_object_set_name(accessible, name.utf8_str());
}

}

WXK_FUNCTION(void) wxk_Window_LinkLabel(wxk_Window* window, wxk_Window* labelWindow) noexcept {
	wxk::Guard([window, labelWindow] {
		wxWindow* control = static_cast<wxWindow*>(wxk::Unwrap(window));
		wxWindow* label = static_cast<wxWindow*>(wxk::Unwrap(labelWindow));
		GtkWidget* connect = control->GetConnectWidget();
		void* inner = connect == nullptr ? nullptr : Focusable(connect);
		// wxGTK's own mnemonic covers a control whose outer widget takes the focus.
		if (inner == nullptr || inner == control->GetHandle()) return;
		void* target = gtk_widget_get_accessible(inner);
		void* source = gtk_widget_get_accessible(label->GetHandle());
		if (target == nullptr || source == nullptr) return;
		atk_object_add_relationship(target, atk_relation_type_for_name("labelled-by"), source);
		atk_object_add_relationship(source, atk_relation_type_for_name("label-for"), target);
	});
}

#elif defined(__WXOSX__)

#include <CoreFoundation/CoreFoundation.h>
#include <objc/message.h>
#include <objc/runtime.h>

void* wxkMacAccessibleElement(wxWindow* window);
bool wxkMacHasTitle(void* element);
wxString wxkMacRecordedName(void* element);
void wxkMacRecordName(void* element, const void* name);

namespace wxk {

// Only WxKit's own name: AppKit names an icon button by its image.
wxString AccessibleName(wxWindow* window) {
	void* element = wxkMacAccessibleElement(window);
	return element == nullptr ? wxString() : wxkMacRecordedName(element);
}

// Both the property and the override, which VoiceOver reads for a cell.
void SetPlatformAccessibleName(wxWindow* window, const wxString& name) {
	void* element = wxkMacAccessibleElement(window);
	if (element == nullptr) return;
	CFStringRef text = CFStringCreateWithCString(kCFAllocatorDefault, name.utf8_str(), kCFStringEncodingUTF8);
	Class type = object_getClass(static_cast<id>(element));
	SEL property = sel_registerName("setAccessibilityLabel:");
	if (class_respondsToSelector(type, property)) reinterpret_cast<void (*)(void*, SEL, const void*)>(objc_msgSend)(element, property, text);
	SEL override = sel_registerName("accessibilitySetOverrideValue:forAttribute:");
	if (class_respondsToSelector(type, override)) reinterpret_cast<signed char (*)(void*, SEL, const void*, const void*)>(objc_msgSend)(element, override, text, CFSTR("AXDescription"));
	wxkMacRecordName(element, text);
	CFRelease(text);
}

}

// Both NSAccessibility's property and the older API's override, which aren't bridged for cells.
WXK_FUNCTION(void) wxk_Window_LinkLabel(wxk_Window* window, wxk_Window* labelWindow) noexcept {
	wxk::Guard([window, labelWindow] {
		wxWindow* control = static_cast<wxWindow*>(wxk::Unwrap(window));
		wxWindow* label = static_cast<wxWindow*>(wxk::Unwrap(labelWindow));
		void* target = wxkMacAccessibleElement(control);
		void* source = wxkMacAccessibleElement(label);
		if (target == nullptr || source == nullptr || wxkMacHasTitle(target)) return;
		Class type = object_getClass(static_cast<id>(target));
		SEL property = sel_registerName("setAccessibilityTitleUIElement:");
		if (class_respondsToSelector(type, property)) reinterpret_cast<void (*)(void*, SEL, void*)>(objc_msgSend)(target, property, source);
		SEL override = sel_registerName("accessibilitySetOverrideValue:forAttribute:");
		if (class_respondsToSelector(type, override)) reinterpret_cast<signed char (*)(void*, SEL, void*, const void*)>(objc_msgSend)(target, override, source, CFSTR("AXTitleUIElement"));
	});
}

#else

// Windows does this itself.
WXK_FUNCTION(void) wxk_Window_LinkLabel(wxk_Window*, wxk_Window*) noexcept {
}

#endif

#if defined(__WXGTK__) || defined(__WXOSX__)

namespace {

bool IsIconButton(wxWindow* window) {
	return dynamic_cast<wxAnyButton*>(window) != nullptr && window->GetLabel().empty();
}

void NameIconButtons(wxWindow* window) {
	if (IsIconButton(window) && !window->GetToolTipText().empty() && wxk::AccessibleName(window).empty()) wxk::SetPlatformAccessibleName(window, window->GetToolTipText());
	for (wxWindow* child : window->GetChildren()) NameIconButtons(child);
}

}

WXK_FUNCTION(void) wxk_Window_SetAccessibleName(wxk_Window* window, const char16_t* name, size_t nameLength) noexcept {
	wxk::Guard([&] { wxk::SetPlatformAccessibleName(wxk::Unwrap(window), wxk::FromUtf16(name, nameLength)); });
}

WXK_FUNCTION(void) wxk_Window_SetToolTip(wxk_Window* window, const char16_t* text, size_t textLength) noexcept {
	wxk::Guard([&] {
		wxWindow* control = wxk::Unwrap(window);
		wxString old = control->GetToolTipText();
		wxString tip = wxk::FromUtf16(text, textLength);
		control->SetToolTip(tip);
		if (!IsIconButton(control)) return;
		wxString name = wxk::AccessibleName(control);
		if (name.empty() || name == old) wxk::SetPlatformAccessibleName(control, tip);
	});
}

WXK_FUNCTION(void) wxk_Window_NameIconButtons(wxk_Window* window) noexcept {
	wxk::Guard([&] { NameIconButtons(wxk::Unwrap(window)); });
}

#else

WXK_FUNCTION(void) wxk_Window_SetAccessibleName(wxk_Window* window, const char16_t* name, size_t nameLength) noexcept {
	wxk::Guard([&] { wxk::Unwrap(window)->SetAccessibleName(wxk::FromUtf16(name, nameLength)); });
}

WXK_FUNCTION(void) wxk_Window_SetToolTip(wxk_Window* window, const char16_t* text, size_t textLength) noexcept {
	wxk::Guard([&] { wxk::Unwrap(window)->SetToolTip(wxk::FromUtf16(text, textLength)); });
}

WXK_FUNCTION(void) wxk_Window_NameIconButtons(wxk_Window*) noexcept {
}

#endif
