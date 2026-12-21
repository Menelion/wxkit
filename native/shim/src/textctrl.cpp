#include "shim.h"

#include <wx/textctrl.h>

#ifdef __WXOSX__
#import <AppKit/AppKit.h>
#endif

namespace {

wxTextUrlEvent* UrlEvent(wxk_Event* event) {
	return static_cast<wxTextUrlEvent*>(wxk::Unwrap(event));
}

} // namespace

WXK_FUNCTION(uint8_t) wxk_TextUrlEvent_IsClick(wxk_Event* event) noexcept {
	return wxk::Guard<uint8_t>(0, [&]() -> uint8_t {
		const wxMouseEvent& mouse = UrlEvent(event)->GetMouseEvent();
#ifdef __WXOSX__
		// wxOSX sends only this, once the link is clicked.
		return mouse.LeftDown() ? 1 : 0;
#else
		return mouse.LeftUp() ? 1 : 0;
#endif
	});
}

WXK_FUNCTION(void) wxk_TextUrlEvent_GetRange(wxk_Event* event, int32_t* start, int32_t* end) noexcept {
	wxk::Guard([&] {
		const wxTextUrlEvent* url = UrlEvent(event);
		*start = static_cast<int32_t>(url->GetURLStart());
		*end = static_cast<int32_t>(url->GetURLEnd());
#ifdef __WXOSX__
		// wxOSX gives the character clicked as both.
		const auto* control = wxDynamicCast(url->GetEventObject(), wxTextCtrl);
		if (control == nullptr) return;
		NSView* view = control->GetHandle();
		if ([view isKindOfClass:[NSScrollView class]]) view = [static_cast<NSScrollView*>(view) documentView];
		if (![view isKindOfClass:[NSTextView class]]) return;
		NSTextStorage* storage = [static_cast<NSTextView*>(view) textStorage];
		if (*start < 0 || static_cast<NSUInteger>(*start) >= [storage length]) return;
		NSRange range;
		if ([storage attribute:NSLinkAttributeName atIndex:*start longestEffectiveRange:&range inRange:NSMakeRange(0, [storage length])] == nil) return;
		*start = static_cast<int32_t>(range.location);
		*end = static_cast<int32_t>(NSMaxRange(range));
#endif
	});
}

WXK_FUNCTION(void) wxk_TextCtrl_SetProofCheck(wxk_Window* control, uint8_t spelling, uint8_t grammar) noexcept {
#if wxUSE_SPELLCHECK
	wxk::Guard([&] {
		static_cast<wxTextCtrl*>(wxk::Unwrap(control))->EnableProofCheck(wxTextProofOptions::Disable().SpellCheck(spelling != 0).GrammarCheck(grammar != 0));
	});
#else
	// Can't throw: there is nothing to call.
	(void)control;
	(void)spelling;
	(void)grammar;
#endif
}

WXK_FUNCTION(void) wxk_TextCtrl_GetProofCheck(wxk_Window* control, uint8_t* spelling, uint8_t* grammar) noexcept {
	wxk::Guard([&] {
		*spelling = 0;
		*grammar = 0;
#if wxUSE_SPELLCHECK
		const wxTextProofOptions options = static_cast<wxTextCtrl*>(wxk::Unwrap(control))->GetProofCheckOptions();
		*spelling = options.IsSpellCheckEnabled() ? 1 : 0;
		*grammar = options.IsGrammarCheckEnabled() ? 1 : 0;
#else
		(void)control;
#endif
	});
}
