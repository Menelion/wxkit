#include "shim.h"

#include <wx/textctrl.h>
#include <vector>
#include <cstdio>

#ifdef __WXMSW__
	#include <wx/fontutil.h>
	#include <wx/math.h>
	#include <wx/msw/wrapwin.h>
	#include <wx/msw/ole/oleutils.h>
	#include <wx/msw/private/comptr.h>

	#include <richedit.h>
	#include <richole.h>
	#include <tom.h>

	#include <charconv>
	#include <string_view>
#elif defined(__WXGTK__)
	#include <wx/math.h>

	#include "gtk.h"
#endif

namespace {

// The bits of wxk_TextStyle.set, as .NET sets them.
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

// wxWidgets fills a partial font from the standard font, so the control's fills it instead.
wxTextAttr WithWholeFont(wxTextCtrl* control, const wxTextAttr& attr) {
	if (!attr.HasFont()) return attr;
	wxTextAttr font;
	font.SetFont(control->GetFont());
	wxTextAttr defaults = control->GetDefaultStyle();
	defaults.SetFlags(defaults.GetFlags() & wxTEXT_ATTR_FONT);
	// Not Merge, which would make a whole font of the parts again.
	font.Apply(defaults);
	font.Apply(attr);
	return font;
}

#ifdef __WXMSW__

// wxWidgets styles through the selection, which scrolls a focused control and moves the caret, so
// this does what its MSWSetCharFormat, MSWSetParaFormat and GetStyle do through a TOM range instead.

// An underline's color, by its index: 0 is the text's color, and 1 to 16 are
// ITextDocument2::GetEffectColor's, as wxWidgets maps them.
const wxColour UnderlineColors[] = {
	wxNullColour,
	wxColour(0, 0, 0),
	wxColour(0, 0, 255),
	wxColour(0, 255, 255),
	wxColour(0, 255, 0),
	wxColour(255, 0, 255),
	wxColour(255, 0, 0),
	wxColour(255, 255, 0),
	wxColour(255, 255, 255),
	wxColour(0, 0, 128),
	wxColour(0, 128, 128),
	wxColour(0, 128, 0),
	wxColour(128, 0, 128),
	wxColour(128, 0, 0),
	wxColour(128, 128, 0),
	wxColour(128, 128, 128),
	wxColour(192, 192, 192),
};

// ITextFont::SetUnderline takes the color's index above the type; GetUnderline gives the type alone.
constexpr long UnderlineTypeMask = 0xFF;
constexpr int UnderlineColorShift = 8;

HWND WindowOf(wxTextCtrl* control) {
	return static_cast<HWND>(control->GetHWND());
}

// Null for a control that isn't a RichEdit 2.0 or later one, which wxWidgets then styles itself.
wxCOMPtr<ITextDocument> DocumentOf(wxTextCtrl* control) {
	wxCOMPtr<ITextDocument> document;
	if (control->GetRichVersion() < 2) return document;
	IRichEditOle* richEdit = nullptr;
	if (::SendMessage(WindowOf(control), EM_GETOLEINTERFACE, 0, reinterpret_cast<LPARAM>(&richEdit)) == 0 || richEdit == nullptr) return document;
	richEdit->QueryInterface(IID_PPV_ARGS(&document));
	richEdit->Release();
	return document;
}

// RichEdit sends EN_CHANGE for a change of format, which wxWidgets would raise as TextChanged;
// wxWidgets raises none for one on Linux or macOS.
class ChangesUnannounced {
public:
	explicit ChangesUnannounced(HWND window) : _window(window), _mask(::SendMessage(window, EM_GETEVENTMASK, 0, 0)) {
		::SendMessage(_window, EM_SETEVENTMASK, 0, _mask & ~static_cast<LRESULT>(ENM_CHANGE));
	}

	~ChangesUnannounced() { ::SendMessage(_window, EM_SETEVENTMASK, 0, _mask); }

	ChangesUnannounced(const ChangesUnannounced&) = delete;
	ChangesUnannounced& operator=(const ChangesUnannounced&) = delete;

private:
	HWND _window;
	LRESULT _mask;
};

// TOM refuses to change the format of a read-only control's text, with E_ACCESSDENIED, though
// EM_SETCHARFORMAT, which wxWidgets styles through, changes it, so the control is made editable while
// it's styled. EM_SETREADONLY raises no WinEvent, and RichEdit's UI Automation provider raises no
// property change for it, so a screen reader hears nothing of it.
class Writable {
public:
	explicit Writable(HWND window) : _window(window), _readOnly((::GetWindowLongPtr(window, GWL_STYLE) & ES_READONLY) != 0) {
		if (_readOnly) ::SendMessage(_window, EM_SETREADONLY, FALSE, 0);
	}

	~Writable() {
		if (_readOnly) ::SendMessage(_window, EM_SETREADONLY, TRUE, 0);
	}

	Writable(const Writable&) = delete;
	Writable& operator=(const Writable&) = delete;

private:
	HWND _window;
	bool _readOnly;
};

long TomBool(bool value) {
	return value ? tomTrue : tomFalse;
}

int TenthsToTwips(int tenths) {
	return static_cast<int>(static_cast<double>(tenths) * mm2twips / 10.0);
}

int TwipsToTenths(int twips) {
	return wxRound(static_cast<double>(twips) * twips2mm * 10.0);
}

float TwipsToPoints(int twips) {
	return static_cast<float>(twips) / 20.0f;
}

int PointsToTwips(float points) {
	return wxRound(static_cast<double>(points) * 20.0);
}

// A copy of the range's format with every property undefined, so only what's set on it is applied,
// and all of it at once, as one step in the undo history.
template <typename T, typename Get>
wxCOMPtr<T> BlankFormat(Get get) {
	wxCOMPtr<T> live;
	wxCOMPtr<T> blank;
	if (FAILED(get(&live)) || FAILED(live->GetDuplicate(&blank)) || FAILED(blank->Reset(tomUndefined))) return wxCOMPtr<T>();
	return blank;
}

bool SetCharFormat(ITextFont* font, const wxTextAttr& style) {
	bool ok = true;
	auto set = [&ok](HRESULT result) { ok = ok && SUCCEEDED(result); };
	if (style.HasFont()) {
		const wxFont whole = style.GetFont();
		const LOGFONT& logFont = whole.GetNativeFontInfo()->lf;
		set(font->SetName(wxBasicString(wxString(logFont.lfFaceName))));
		set(font->SetSize(static_cast<float>(whole.GetFractionalPointSize())));
		set(font->SetItalic(TomBool(logFont.lfItalic != 0)));
		set(font->SetBold(TomBool(logFont.lfWeight == FW_BOLD)));
		set(font->SetUnderline(logFont.lfUnderline != 0 ? tomSingle : tomNone));
		set(font->SetStrikeThrough(TomBool(logFont.lfStrikeOut != 0)));
	}
	if (style.HasFontUnderlined()) {
		long underline = tomNone;
		switch (style.GetUnderlineType()) {
			case wxTEXT_ATTR_UNDERLINE_SOLID: underline = tomSingle; break;
			case wxTEXT_ATTR_UNDERLINE_DOUBLE: underline = tomDouble; break;
			case wxTEXT_ATTR_UNDERLINE_SPECIAL: underline = tomWave; break;
			default: break;
		}
		const wxColour& color = style.GetUnderlineColour();
		for (size_t index = 0; index < WXSIZEOF(UnderlineColors); index++) {
			if (color == UnderlineColors[index]) {
				underline |= static_cast<long>(index) << UnderlineColorShift;
				break;
			}
		}
		set(font->SetUnderline(underline));
	}
	if (style.HasTextColour()) set(font->SetForeColor(static_cast<long>(style.GetTextColour().GetRGB())));
	if (style.HasBackgroundColour()) set(font->SetBackColor(static_cast<long>(style.GetBackgroundColour().GetRGB())));
	return ok;
}

bool SetParaFormat(ITextPara* para, const wxTextAttr& style, bool rightToLeft) {
	bool ok = true;
	auto set = [&ok](HRESULT result) { ok = ok && SUCCEEDED(result); };
	if (style.HasAlignment()) {
		long alignment = tomAlignLeft;
		switch (style.GetAlignment()) {
			case wxTEXT_ALIGNMENT_RIGHT: alignment = tomAlignRight; break;
			case wxTEXT_ALIGNMENT_CENTRE: alignment = tomAlignCenter; break;
			case wxTEXT_ALIGNMENT_JUSTIFIED: alignment = tomAlignJustify; break;
			default: break;
		}
		set(para->SetAlignment(alignment));
	}
	// TOM's left indent is the other lines', and its first line's is from there.
	if (style.HasLeftIndent()) {
		const int start = TenthsToTwips(static_cast<int>(style.GetLeftIndent()));
		const int offset = TenthsToTwips(static_cast<int>(style.GetLeftSubIndent()));
		const float right = style.HasRightIndent() ? TwipsToPoints(TenthsToTwips(static_cast<int>(style.GetRightIndent()))) : static_cast<float>(tomUndefined);
		set(para->SetIndents(TwipsToPoints(-offset), TwipsToPoints(start + offset), right));
	} else if (style.HasRightIndent()) {
		set(para->SetRightIndent(TwipsToPoints(TenthsToTwips(static_cast<int>(style.GetRightIndent())))));
	}
	if (style.HasTabs()) {
		set(para->ClearAllTabs());
		const wxArrayInt& tabs = style.GetTabs();
		for (size_t index = 0; index < tabs.size() && index < MAX_TAB_STOPS; index++) set(para->AddTab(TwipsToPoints(TenthsToTwips(tabs[index])), tomAlignLeft, tomSpaces));
	}
	// wxWidgets makes every paragraph it styles right to left in a right-to-left control.
	if (rightToLeft) {
		wxCOMPtr<ITextPara2> para2;
		set(para->QueryInterface(IID_PPV_ARGS(&para2)));
		if (para2) set(para2->SetEffects(tomParaEffectRTL, tomParaEffectRTL));
	}
	return ok;
}

struct Formats {
	wxCOMPtr<ITextFont> font;
	wxCOMPtr<ITextPara> para;
};

bool MakeFormats(ITextRange* range, const wxTextAttr& style, bool rightToLeft, Formats& formats) {
	if (style.HasFont() || style.HasFontUnderlined() || style.HasTextColour() || style.HasBackgroundColour()) {
		formats.font = BlankFormat<ITextFont>([&](ITextFont** live) { return range->GetFont(live); });
		if (!formats.font || !SetCharFormat(formats.font, style)) return false;
	}
	if (style.HasAlignment() || style.HasLeftIndent() || style.HasRightIndent() || style.HasTabs() || rightToLeft) {
		formats.para = BlankFormat<ITextPara>([&](ITextPara** live) { return range->GetPara(live); });
		if (!formats.para || !SetParaFormat(formats.para, style, rightToLeft)) return false;
	}
	return true;
}

bool ApplyFormats(ITextRange* range, const Formats& formats) {
	bool ok = true;
	if (formats.font && FAILED(range->SetFont(formats.font))) ok = false;
	if (formats.para && FAILED(range->SetPara(formats.para))) ok = false;
	return ok;
}

// Diagnostics for CI only, to see why TOM refuses.
void DiagnoseRefusal(const char* where, wxTextCtrl* control, ITextDocument* document, ITextRange* range, long start, long end, const Formats& formats) {
	const HWND window = WindowOf(control);
	std::fprintf(stderr, "DIAG %s: style ES_READONLY %d, EM_GETOPTIONS 0x%lx, rich version %d\n", where,
		(::GetWindowLongPtr(window, GWL_STYLE) & ES_READONLY) != 0 ? 1 : 0, static_cast<unsigned long>(::SendMessage(window, EM_GETOPTIONS, 0, 0)), control->GetRichVersion());
	wchar_t className[64] = {};
	::GetClassNameW(window, className, 64);
	std::fprintf(stderr, "DIAG class %ls, msftedit %p, riched20 %p\n", className, static_cast<void*>(::GetModuleHandleW(L"msftedit.dll")), static_cast<void*>(::GetModuleHandleW(L"riched20.dll")));
	long canEdit = 0;
	HRESULT hr = range->CanEdit(&canEdit);
	std::fprintf(stderr, "DIAG range CanEdit hr 0x%08lx value %ld\n", static_cast<unsigned long>(hr), canEdit);
	if (formats.font) {
		hr = range->SetFont(formats.font);
		std::fprintf(stderr, "DIAG same range SetFont again 0x%08lx\n", static_cast<unsigned long>(hr));
		wxCOMPtr<ITextRange> fresh;
		hr = document->Range(start, end, &fresh);
		long freshCanEdit = 0;
		if (SUCCEEDED(hr)) fresh->CanEdit(&freshCanEdit);
		std::fprintf(stderr, "DIAG fresh range hr 0x%08lx CanEdit %ld SetFont 0x%08lx\n", static_cast<unsigned long>(hr), freshCanEdit,
			SUCCEEDED(hr) ? static_cast<unsigned long>(fresh->SetFont(formats.font)) : 0ul);
		wxCOMPtr<ITextDocument> freshDocument = DocumentOf(control);
		wxCOMPtr<ITextRange> fromFresh;
		if (freshDocument && SUCCEEDED(freshDocument->Range(start, end, &fromFresh))) {
			std::fprintf(stderr, "DIAG fresh document same %d SetFont 0x%08lx\n", freshDocument.get() == document ? 1 : 0, static_cast<unsigned long>(fromFresh->SetFont(formats.font)));
		}
		::SendMessage(window, EM_SETOPTIONS, ECOOP_AND, static_cast<LPARAM>(~static_cast<LPARAM>(ECO_READONLY)));
		std::fprintf(stderr, "DIAG after EM_SETOPTIONS AND ~ECO_READONLY: options 0x%lx SetFont 0x%08lx\n", static_cast<unsigned long>(::SendMessage(window, EM_GETOPTIONS, 0, 0)),
			static_cast<unsigned long>(range->SetFont(formats.font)));
		long protectedValue = 0;
		wxCOMPtr<ITextFont> live;
		if (SUCCEEDED(range->GetFont(&live))) live->GetProtected(&protectedValue);
		std::fprintf(stderr, "DIAG protected %ld\n", protectedValue);
		wxCOMPtr<ITextDocument2> document2;
		if (SUCCEEDED(document->QueryInterface(IID_PPV_ARGS(&document2)))) {
			long value = 0;
			HRESULT got = document2->GetProperty(tomCanCopy, &value);
			std::fprintf(stderr, "DIAG ITextDocument2 present, tomCanCopy hr 0x%08lx %ld\n", static_cast<unsigned long>(got), value);
		}
		CHARFORMAT2 format = {};
		format.cbSize = sizeof(format);
		format.dwMask = CFM_COLOR;
		format.crTextColor = RGB(1, 2, 3);
		CHARRANGE saved = {};
		::SendMessage(window, EM_EXGETSEL, 0, reinterpret_cast<LPARAM>(&saved));
		CHARRANGE wanted = { start, end };
		::SendMessage(window, EM_EXSETSEL, 0, reinterpret_cast<LPARAM>(&wanted));
		const LRESULT set = ::SendMessage(window, EM_SETCHARFORMAT, SCF_SELECTION, reinterpret_cast<LPARAM>(&format));
		::SendMessage(window, EM_EXSETSEL, 0, reinterpret_cast<LPARAM>(&saved));
		std::fprintf(stderr, "DIAG EM_SETCHARFORMAT on the selection: %ld\n", static_cast<long>(set));
	}
	std::fflush(stderr);
}

// RichEdit lays lines out late after a TOM paragraph change, giving -1 for their starts until then.
void LayOutLines(wxTextCtrl* control) {
	::SendMessage(WindowOf(control), EM_GETLINECOUNT, 0, 0);
}

bool IsRightToLeft(wxTextCtrl* control) {
	return control->GetLayoutDirection() == wxLayout_RightToLeft;
}

bool TomSetStyle(wxTextCtrl* control, ITextDocument* document, long start, long end, const wxTextAttr& style) {
	if (start == end) return true;
	wxCOMPtr<ITextRange> range;
	Formats formats;
	if (FAILED(document->Range(start, end, &range)) || !MakeFormats(range, style, IsRightToLeft(control), formats)) return false;
	const HWND window = WindowOf(control);
	const bool modified = ::SendMessage(window, EM_GETMODIFY, 0, 0) != 0;
	ChangesUnannounced unannounced(window);
	Writable writable(window);
	const bool ok = ApplyFormats(range, formats);
	if (!ok) DiagnoseRefusal("SetStyle", control, document, range, start, end, formats);
	::SendMessage(window, EM_SETMODIFY, modified ? TRUE : FALSE, 0);
	if (formats.para) LayOutLines(control);
	return ok;
}

class Unrecorded {
public:
	Unrecorded(ITextDocument* document, HWND window) : _document(document), _window(window) {
		long count = 0;
		_document->Freeze(&count);
		_document->Undo(tomSuspend, &count);
		_modified = ::SendMessage(_window, EM_GETMODIFY, 0, 0) != 0;
	}

	~Unrecorded() {
		::SendMessage(_window, EM_SETMODIFY, _modified ? TRUE : FALSE, 0);
		long count = 0;
		_document->Undo(tomResume, &count);
		_document->Unfreeze(&count);
	}

	Unrecorded(const Unrecorded&) = delete;
	Unrecorded& operator=(const Unrecorded&) = delete;

private:
	ITextDocument* _document;
	HWND _window;
	bool _modified = false;
};

// One range moved from run to run, since making one for each is several times slower.
bool TomSetStyles(wxTextCtrl* control, ITextDocument* document, const wxk_TextStyleRange* ranges, size_t rangeCount, const std::vector<wxTextAttr>& styles) {
	wxCOMPtr<ITextRange> range;
	if (FAILED(document->Range(0, 0, &range))) return false;
	const bool rightToLeft = IsRightToLeft(control);
	std::vector<Formats> formats(styles.size());
	for (size_t index = 0; index < styles.size(); index++) {
		if (!MakeFormats(range, styles[index], rightToLeft, formats[index])) return false;
	}
	const HWND window = WindowOf(control);
	bool ok = true;
	bool paragraphs = false;
	{
		Unrecorded unrecorded(document, window);
		ChangesUnannounced unannounced(window);
		Writable writable(window);
		for (size_t index = 0; index < rangeCount; index++) {
			const wxk_TextStyleRange& run = ranges[index];
			if (run.start == run.end) continue;
			if (FAILED(range->SetRange(static_cast<long>(run.start), static_cast<long>(run.end))) || !ApplyFormats(range, formats[run.style])) {
				if (ok) DiagnoseRefusal("SetStyles", control, document, range, static_cast<long>(run.start), static_cast<long>(run.end), formats[run.style]);
				ok = false;
			}
			if (formats[run.style].para) paragraphs = true;
		}
	}
	// Not while the document is frozen, which puts laying out off again.
	if (paragraphs) LayOutLines(control);
	return ok;
}

int NumberAfter(std::string_view rtf, std::string_view word) {
	for (size_t at = rtf.find(word); at != std::string_view::npos; at = rtf.find(word, at + 1)) {
		const char* begin = rtf.data() + at + word.size();
		int number = 0;
		const auto [end, error] = std::from_chars(begin, rtf.data() + rtf.size(), number);
		if (error == std::errc() && end != begin) return number;
	}
	return -1;
}

// TOM gives an underline's type but not its color, which the range's RTF has: \ulcN names the Nth
// entry of its color table, counted from 0.
wxColour UnderlineColorOf(ITextRange* range) {
	wxCOMPtr<ITextRange2> range2;
	wxBasicString text;
	if (FAILED(range->QueryInterface(IID_PPV_ARGS(&range2))) || FAILED(range2->GetText2(tomConvertRTF, text.ByRef())) || !text) return wxNullColour;
	// The RTF's bytes, not UTF-16.
	const std::string_view rtf(reinterpret_cast<const char*>(static_cast<BSTR>(text)), SysStringByteLen(text));
	const int index = NumberAfter(rtf, "\\ulc");
	constexpr std::string_view tableWord = "{\\colortbl";
	const size_t table = rtf.find(tableWord);
	if (index <= 0 || table == std::string_view::npos) return wxNullColour;
	std::string_view entries = rtf.substr(table + tableWord.size());
	entries = entries.substr(0, entries.find('}'));
	for (int entry = 0; entry < index; entry++) {
		const size_t end = entries.find(';');
		if (end == std::string_view::npos) return wxNullColour;
		entries.remove_prefix(end + 1);
	}
	entries = entries.substr(0, entries.find(';'));
	const int red = NumberAfter(entries, "\\red");
	const int green = NumberAfter(entries, "\\green");
	const int blue = NumberAfter(entries, "\\blue");
	if (red < 0 || green < 0 || blue < 0) return wxNullColour;
	return wxColour(static_cast<unsigned char>(red), static_cast<unsigned char>(green), static_cast<unsigned char>(blue));
}

bool TomGetStyle(wxTextCtrl* control, ITextDocument* document, long position, wxTextAttr& style) {
	wxCOMPtr<ITextRange> range;
	wxCOMPtr<ITextFont> font;
	wxCOMPtr<ITextPara> para;
	if (FAILED(document->Range(position, position + 1, &range)) || FAILED(range->GetFont(&font)) || FAILED(range->GetPara(&para))) return false;
	wxBasicString name;
	float size = 0;
	long italic = tomFalse;
	long bold = tomFalse;
	long underline = tomNone;
	long strikethrough = tomFalse;
	long foreground = 0;
	long background = 0;
	float firstIndent = 0;
	float leftIndent = 0;
	float rightIndent = 0;
	long alignment = tomAlignLeft;
	long tabCount = 0;
	if (FAILED(font->GetName(name.ByRef())) || FAILED(font->GetSize(&size)) || FAILED(font->GetItalic(&italic)) || FAILED(font->GetBold(&bold))
		|| FAILED(font->GetUnderline(&underline)) || FAILED(font->GetStrikeThrough(&strikethrough)) || FAILED(font->GetForeColor(&foreground))
		|| FAILED(font->GetBackColor(&background)) || FAILED(para->GetFirstLineIndent(&firstIndent)) || FAILED(para->GetLeftIndent(&leftIndent))
		|| FAILED(para->GetRightIndent(&rightIndent)) || FAILED(para->GetAlignment(&alignment)) || FAILED(para->GetTabCount(&tabCount))) {
		return false;
	}
	LOGFONT logFont{};
	logFont.lfCharSet = DEFAULT_CHARSET;
	if (name) wxStrlcpy(logFont.lfFaceName, static_cast<const wchar_t*>(name), WXSIZEOF(logFont.lfFaceName));
	logFont.lfItalic = italic == tomTrue ? TRUE : FALSE;
	logFont.lfStrikeOut = strikethrough == tomTrue ? TRUE : FALSE;
	logFont.lfUnderline = (underline & UnderlineTypeMask) != tomNone ? TRUE : FALSE;
	logFont.lfWeight = bold == tomTrue ? FW_BOLD : FW_NORMAL;
	wxFont whole(wxNativeFontInfo(logFont, control));
	whole.SetFractionalPointSize(size);
	if (whole.IsOk()) style.SetFont(whole);
	// The system's color for automatic text, as EM_GETCHARFORMAT reports it.
	style.SetTextColour(foreground == tomAutoColor ? wxSystemSettings::GetColour(wxSYS_COLOUR_WINDOWTEXT) : wxColour(static_cast<unsigned long>(foreground)));
	if (background != tomAutoColor) style.SetBackgroundColour(wxColour(static_cast<unsigned long>(background)));
	wxTextAttrUnderlineType underlineType = wxTEXT_ATTR_UNDERLINE_NONE;
	switch (underline & UnderlineTypeMask) {
		case tomSingle: underlineType = wxTEXT_ATTR_UNDERLINE_SOLID; break;
		case tomDouble: underlineType = wxTEXT_ATTR_UNDERLINE_DOUBLE; break;
		case tomWave: underlineType = wxTEXT_ATTR_UNDERLINE_SPECIAL; break;
		default: break;
	}
	if (underlineType != wxTEXT_ATTR_UNDERLINE_NONE) style.SetFontUnderlined(underlineType, UnderlineColorOf(range));
	const int first = PointsToTwips(firstIndent);
	style.SetLeftIndent(TwipsToTenths(PointsToTwips(leftIndent) + first), TwipsToTenths(-first));
	style.SetRightIndent(TwipsToTenths(PointsToTwips(rightIndent)));
	switch (alignment) {
		case tomAlignCenter: style.SetAlignment(wxTEXT_ALIGNMENT_CENTRE); break;
		case tomAlignRight: style.SetAlignment(wxTEXT_ALIGNMENT_RIGHT); break;
		case tomAlignJustify: style.SetAlignment(wxTEXT_ALIGNMENT_JUSTIFIED); break;
		default: style.SetAlignment(wxTEXT_ALIGNMENT_LEFT); break;
	}
	wxArrayInt tabs;
	for (long index = 0; index < tabCount; index++) {
		float tab = 0;
		long tabAlignment = 0;
		long leader = 0;
		if (FAILED(para->GetTab(index, &tab, &tabAlignment, &leader))) return false;
		tabs.Add(TwipsToTenths(PointsToTwips(tab)));
	}
	style.SetTabs(tabs);
	return true;
}

#endif

bool SetStyle(wxTextCtrl* control, long start, long end, const wxTextAttr& style) {
#ifdef __WXMSW__
	if (wxCOMPtr<ITextDocument> document = DocumentOf(control)) return TomSetStyle(control, document, start, end, style);
#endif
	return control->SetStyle(start, end, style);
}

bool SetStyles(wxTextCtrl* control, const wxk_TextStyleRange* ranges, size_t rangeCount, const std::vector<wxTextAttr>& styles) {
#ifdef __WXMSW__
	if (wxCOMPtr<ITextDocument> document = DocumentOf(control)) return TomSetStyles(control, document, ranges, rangeCount, styles);
#endif
	// Not frozen: wxGTK's freeze swaps the text buffer out and back, which loses the selection.
	bool ok = true;
	for (size_t index = 0; index < rangeCount; index++) {
		const wxk_TextStyleRange& run = ranges[index];
		if (!control->SetStyle(static_cast<long>(run.start), static_cast<long>(run.end), styles[run.style])) ok = false;
	}
	return ok;
}

bool SetDefaultTabInterval(wxTextCtrl* control, double millimeters) {
	if (!control->IsMultiLine()) return false;
#if defined(__WXMSW__)
	// No undo record, modified flag, EN_CHANGE or selection, and RichEdit lays out and draws again itself.
	wxCOMPtr<ITextDocument> document = DocumentOf(control);
	return document && SUCCEEDED(document->SetDefaultTabStop(static_cast<float>(millimeters * 72.0 / 25.4)));
#elif defined(__WXGTK__)
	// Pango repeats a lone stop's distance across the line. In pixels at the resolution GTK sizes fonts
	// by, so the interval keeps to the text's points.
	void* view = control->GetConnectWidget();
	double resolution = gdk_screen_get_resolution(gtk_widget_get_screen(view));
	if (resolution <= 0) resolution = 96;
	const int pixels = wxRound(millimeters / 25.4 * resolution);
	if (pixels <= 0) return false;
	void* tabs = pango_tab_array_new(1, 1);
	pango_tab_array_set_tab(tabs, 0, 0, pixels);
	gtk_text_view_set_tabs(view, tabs);
	pango_tab_array_free(tabs);
	return true;
#else
	wxUnusedVar(millimeters);
	return false;
#endif
}

bool GetStyle(wxTextCtrl* control, long position, wxTextAttr& style) {
#ifdef __WXMSW__
	if (wxCOMPtr<ITextDocument> document = DocumentOf(control)) return TomGetStyle(control, document, position, style);
#endif
	return control->GetStyle(position, style);
}

}

WXK_FUNCTION(uint8_t) wxk_TextCtrl_SetStyle(wxk_Window* control, int64_t start, int64_t end, const wxk_TextStyle* style, const char16_t* faceName, size_t faceNameLength, const int32_t* tabs, size_t tabCount) noexcept {
	return wxk::Guard<uint8_t>(0, [&] {
		auto* text = static_cast<wxTextCtrl*>(wxk::Unwrap(control));
		const wxTextAttr attr = WithWholeFont(text, FromStyle(*style, faceName, faceNameLength, tabs, tabCount));
		return static_cast<uint8_t>(SetStyle(text, static_cast<long>(start), static_cast<long>(end), attr) ? 1 : 0);
	});
}

WXK_FUNCTION(uint8_t) wxk_TextCtrl_SetStyles(wxk_Window* control, const wxk_TextStyleRange* ranges, size_t rangeCount, const wxk_TextStyle* styles, size_t styleCount, const char16_t* faceNames, const size_t* faceNameLengths, const int32_t* tabs, const size_t* tabCounts) noexcept {
	return wxk::Guard<uint8_t>(0, [&] {
		auto* text = static_cast<wxTextCtrl*>(wxk::Unwrap(control));
		std::vector<wxTextAttr> attrs;
		attrs.reserve(styleCount);
		for (size_t index = 0; index < styleCount; index++) {
			attrs.push_back(WithWholeFont(text, FromStyle(styles[index], faceNames, faceNameLengths[index], tabs, tabCounts[index])));
			faceNames += faceNameLengths[index];
			tabs += tabCounts[index];
		}
		return static_cast<uint8_t>(SetStyles(text, ranges, rangeCount, attrs) ? 1 : 0);
	});
}

WXK_FUNCTION(uint8_t) wxk_TextCtrl_SetDefaultStyle(wxk_Window* control, const wxk_TextStyle* style, const char16_t* faceName, size_t faceNameLength, const int32_t* tabs, size_t tabCount) noexcept {
	return wxk::Guard<uint8_t>(0, [&] {
		auto* text = static_cast<wxTextCtrl*>(wxk::Unwrap(control));
		wxTextAttr attr = FromStyle(*style, faceName, faceNameLength, tabs, tabCount);
		if (!attr.IsDefault()) attr = WithWholeFont(text, attr);
		return static_cast<uint8_t>(text->SetDefaultStyle(attr) ? 1 : 0);
	});
}

WXK_FUNCTION(uint8_t) wxk_TextCtrl_SetDefaultTabInterval(wxk_Window* control, double millimeters) noexcept {
	return wxk::Guard<uint8_t>(0, [&] {
		auto* text = static_cast<wxTextCtrl*>(wxk::Unwrap(control));
		return static_cast<uint8_t>(SetDefaultTabInterval(text, millimeters) ? 1 : 0);
	});
}

WXK_FUNCTION(uint8_t) wxk_TextCtrl_GetStyle(wxk_Window* control, int64_t position, wxk_TextStyle* style, wxk_String** faceName, int32_t* tabs, size_t tabCapacity, size_t* tabCount) noexcept {
	return wxk::Guard<uint8_t>(0, [&] {
		auto* text = static_cast<wxTextCtrl*>(wxk::Unwrap(control));
		wxTextAttr attr;
		if (position < 0) attr = text->GetDefaultStyle();
		else if (!GetStyle(text, static_cast<long>(position), attr)) return static_cast<uint8_t>(0);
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
