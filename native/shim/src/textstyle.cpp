#include "shim.h"

#include <wx/textctrl.h>
#include <vector>

namespace {

// Which of wxk_TextStyle's fields, and the face name and tabs passed beside it, are set. Its colors
// say so themselves.
constexpr uint32_t FaceName = 0x1;
constexpr uint32_t FontSize = 0x2;
constexpr uint32_t FontWeight = 0x4;
constexpr uint32_t FontStyle = 0x8;
constexpr uint32_t Underline = 0x10;
constexpr uint32_t Strikethrough = 0x20;
constexpr uint32_t Alignment = 0x40;
constexpr uint32_t LeftIndent = 0x80;
constexpr uint32_t RightIndent = 0x100;
constexpr uint32_t Tabs = 0x200;

wxTextAttr FromStyle(const wxk_TextStyle& style, const char16_t* faceName, size_t faceNameLength, const int32_t* tabs, size_t tabCount) {
	wxTextAttr attr;
	if (style.foreground.valid != 0) attr.SetTextColour(wxk::FromColour(style.foreground));
	if (style.background.valid != 0) attr.SetBackgroundColour(wxk::FromColour(style.background));
	if ((style.set & FaceName) != 0) attr.SetFontFaceName(wxk::FromUtf16(faceName, faceNameLength));
	if ((style.set & FontSize) != 0) attr.SetFontPointSize(static_cast<int>(style.fontSize));
	if ((style.set & FontWeight) != 0) attr.SetFontWeight(static_cast<wxFontWeight>(style.fontWeight));
	if ((style.set & FontStyle) != 0) attr.SetFontStyle(static_cast<wxFontStyle>(style.fontStyle));
	if ((style.set & Underline) != 0) attr.SetFontUnderlined(static_cast<wxTextAttrUnderlineType>(style.underline), wxk::FromColour(style.underlineColor));
	if ((style.set & Strikethrough) != 0) attr.SetFontStrikethrough(style.strikethrough != 0);
	if ((style.set & Alignment) != 0) attr.SetAlignment(static_cast<wxTextAttrAlignment>(style.alignment));
	if ((style.set & LeftIndent) != 0) attr.SetLeftIndent(style.leftIndent, style.leftSubIndent);
	if ((style.set & RightIndent) != 0) attr.SetRightIndent(style.rightIndent);
	if ((style.set & Tabs) != 0) {
		wxArrayInt stops;
		for (size_t index = 0; index < tabCount; index++) stops.Add(static_cast<int>(tabs[index]));
		attr.SetTabs(stops);
	}
	return attr;
}

// Every port makes a whole font of a style with any part of one, as wxTextAttr::GetFont does, which
// takes the parts the style lacks from the standard font, so making a word bold would also change
// its face and size to the standard font's. The parts the style lacks come from the control's
// default style, or else its own font, instead.
wxTextAttr WithWholeFont(wxTextCtrl* control, const wxTextAttr& attr) {
	if (!attr.HasFont()) return attr;
	wxTextAttr font;
	font.SetFont(control->GetFont());
	wxTextAttr defaults = control->GetDefaultStyle();
	defaults.SetFlags(defaults.GetFlags() & wxTEXT_ATTR_FONT);
	// Apply copies each attribute the other has, where Merge would make a whole font of its font's
	// parts, the same trouble again.
	font.Apply(defaults);
	wxTextAttr whole = font;
	whole.Apply(attr);
	return whole;
}

}

WXK_FUNCTION(uint8_t) wxk_TextCtrl_SetStyle(wxk_Window* control, int64_t start, int64_t end, const wxk_TextStyle* style, const char16_t* faceName, size_t faceNameLength, const int32_t* tabs, size_t tabCount) noexcept {
	return wxk::Guard<uint8_t>(0, [&] {
		auto* text = static_cast<wxTextCtrl*>(wxk::Unwrap(control));
		const wxTextAttr attr = WithWholeFont(text, FromStyle(*style, faceName, faceNameLength, tabs, tabCount));
		return static_cast<uint8_t>(text->SetStyle(static_cast<long>(start), static_cast<long>(end), attr) ? 1 : 0);
	});
}

WXK_FUNCTION(uint8_t) wxk_TextCtrl_SetDefaultStyle(wxk_Window* control, const wxk_TextStyle* style, const char16_t* faceName, size_t faceNameLength, const int32_t* tabs, size_t tabCount) noexcept {
	return wxk::Guard<uint8_t>(0, [&] {
		auto* text = static_cast<wxTextCtrl*>(wxk::Unwrap(control));
		wxTextAttr attr = FromStyle(*style, faceName, faceNameLength, tabs, tabCount);
		// An empty style resets the default one, which wxWidgets otherwise merges the style into.
		if (!attr.IsDefault()) attr = WithWholeFont(text, attr);
		return static_cast<uint8_t>(text->SetDefaultStyle(attr) ? 1 : 0);
	});
}

// Gives the style a control has at a position, or its default style for a position of -1. The tabs
// fill as much of the array as there is room for, and tabCount says how many there are.
WXK_FUNCTION(uint8_t) wxk_TextCtrl_GetStyle(wxk_Window* control, int64_t position, wxk_TextStyle* style, wxk_String** faceName, int32_t* tabs, size_t tabCapacity, size_t* tabCount) noexcept {
	return wxk::Guard<uint8_t>(0, [&] {
		auto* text = static_cast<wxTextCtrl*>(wxk::Unwrap(control));
		wxTextAttr attr;
		if (position < 0) attr = text->GetDefaultStyle();
		else if (!text->GetStyle(static_cast<long>(position), attr)) return static_cast<uint8_t>(0);
		*style = wxk_TextStyle{};
		*faceName = nullptr;
		*tabCount = 0;
		if (attr.HasTextColour()) style->foreground = wxk::ToColour(attr.GetTextColour());
		if (attr.HasBackgroundColour()) style->background = wxk::ToColour(attr.GetBackgroundColour());
		if (attr.HasFontFaceName()) {
			style->set |= FaceName;
			*faceName = wxk::ToUtf16(attr.GetFontFaceName());
		}
		if (attr.HasFontPointSize()) {
			style->set |= FontSize;
			style->fontSize = static_cast<int32_t>(attr.GetFontSize());
		}
		if (attr.HasFontWeight()) {
			style->set |= FontWeight;
			style->fontWeight = static_cast<int32_t>(attr.GetFontWeight());
		}
		if (attr.HasFontItalic()) {
			style->set |= FontStyle;
			style->fontStyle = static_cast<int32_t>(attr.GetFontStyle());
		}
		if (attr.HasFontUnderlined()) {
			style->set |= Underline;
			style->underline = static_cast<int32_t>(attr.GetUnderlineType());
			style->underlineColor = wxk::ToColour(attr.GetUnderlineColour());
		}
		if (attr.HasFontStrikethrough()) {
			style->set |= Strikethrough;
			style->strikethrough = attr.GetFontStrikethrough() ? 1 : 0;
		}
		if (attr.HasAlignment() && attr.GetAlignment() != wxTEXT_ALIGNMENT_DEFAULT) {
			style->set |= Alignment;
			style->alignment = static_cast<int32_t>(attr.GetAlignment());
		}
		if (attr.HasLeftIndent()) {
			style->set |= LeftIndent;
			style->leftIndent = static_cast<int32_t>(attr.GetLeftIndent());
			style->leftSubIndent = static_cast<int32_t>(attr.GetLeftSubIndent());
		}
		if (attr.HasRightIndent()) {
			style->set |= RightIndent;
			style->rightIndent = static_cast<int32_t>(attr.GetRightIndent());
		}
		if (attr.HasTabs()) {
			style->set |= Tabs;
			const wxArrayInt& stops = attr.GetTabs();
			*tabCount = stops.size();
			for (size_t index = 0; index < stops.size() && index < tabCapacity; index++) tabs[index] = static_cast<int32_t>(stops[index]);
		}
		return static_cast<uint8_t>(1);
	});
}
