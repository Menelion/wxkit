#pragma once

#include <wx/wx.h>
#include <wx/variant.h>
#include <wx/dataview.h>
#include <wx/gbsizer.h>
#include <wx/geometry.h>
#include <wx/datetime.h>
#include <wx/treebase.h>
#include <wx/vector.h>

#include <cstring>
#include <new>
#include <stdexcept>
#include <string>
#include <type_traits>
#include <utility>
#include <vector>

#include "wxkit.h"

class wxDataViewColumn;
class wxToolBarToolBase;
class wxTreeItemData;

struct wxk_Numbers {
	std::vector<int64_t> values;
};

namespace wxk {

inline void* ItemPointer(wxk_ItemId item) {
	return reinterpret_cast<void*>(item);
}

// An exception reaching .NET would end the process.
template <typename R, typename F>
R Guard(R fallback, F&& body) noexcept {
	try {
		return std::forward<F>(body)();
	} catch (...) {
		return fallback;
	}
}

template <typename F>
void Guard(F&& body) noexcept {
	try {
		std::forward<F>(body)();
	} catch (...) {
	}
}

inline wxString FromUtf16(const char16_t* text, size_t length) {
	if (text == nullptr || length == 0) return wxString();
	if constexpr (sizeof(wchar_t) == sizeof(char16_t)) {
		return wxString(reinterpret_cast<const wchar_t*>(text), length);
	} else {
		wxString result;
		{
			wxStringBufferLength buffer(result, length);
			wchar_t* out = buffer;
			size_t written = 0;
			for (size_t i = 0; i < length; i++) {
				char32_t unit = text[i];
				if (unit >= 0xD800 && unit <= 0xDFFF) {
					if (unit <= 0xDBFF && i + 1 < length && text[i + 1] >= 0xDC00 && text[i + 1] <= 0xDFFF) {
						unit = 0x10000 + ((unit - 0xD800) << 10) + (text[++i] - 0xDC00);
					} else {
						unit = 0xFFFD;
					}
				}
				out[written++] = static_cast<wchar_t>(unit);
			}
			buffer.SetLength(written);
		}
		return result;
	}
}

inline char16_t* StringText(wxk_String* text) {
	return reinterpret_cast<char16_t*>(text + 1);
}

inline wxk_String* AllocString(size_t length) {
	auto* result = static_cast<wxk_String*>(::operator new(sizeof(wxk_String) + length * sizeof(char16_t)));
	result->length = length;
	return result;
}

inline wxk_String* NewString(const char16_t* text, size_t length) {
	wxk_String* result = AllocString(length);
	if (length > 0) std::memcpy(StringText(result), text, length * sizeof(char16_t));
	return result;
}

// Never null for empty data, since null means missing.
inline uint8_t* CopyBytes(const void* data, size_t length, size_t* size) {
	auto* copy = new uint8_t[length > 0 ? length : 1];
	if (length > 0) std::memcpy(copy, data, length);
	*size = length;
	return copy;
}

inline void FreeString(wxk_String* text) {
	::operator delete(text);
}

inline wxString TakeString(wxk_String* text) {
	if (text == nullptr) return wxString();
	wxString result = FromUtf16(StringText(text), text->length);
	FreeString(text);
	return result;
}

inline wxk_String* ToUtf16(const wxString& text) {
	if constexpr (sizeof(wchar_t) == sizeof(char16_t)) {
		return NewString(reinterpret_cast<const char16_t*>(text.wc_str()), text.length());
	} else {
		const wchar_t* source = text.wc_str();
		const size_t count = text.length();
		size_t length = count;
		for (size_t i = 0; i < count; i++) {
			if (static_cast<char32_t>(source[i]) > 0xFFFF && static_cast<char32_t>(source[i]) <= 0x10FFFF) length++;
		}
		wxk_String* result = AllocString(length);
		char16_t* out = StringText(result);
		for (size_t i = 0; i < count; i++) {
			auto code = static_cast<char32_t>(source[i]);
			if (code > 0x10FFFF) {
				*out++ = 0xFFFD;
			} else if (code > 0xFFFF) {
				code -= 0x10000;
				*out++ = static_cast<char16_t>(0xD800 + (code >> 10));
				*out++ = static_cast<char16_t>(0xDC00 + (code & 0x3FF));
			} else {
				*out++ = static_cast<char16_t>(code);
			}
		}
		return result;
	}
}

inline wxPoint FromPoint(wxk_Point point) {
	return wxPoint(point.x, point.y);
}

inline wxSize FromSize(wxk_Size size) {
	return wxSize(size.width, size.height);
}

inline wxk_Point ToPoint(const wxPoint& point) {
	return wxk_Point{point.x, point.y};
}

inline wxGBPosition FromGridPosition(wxk_GridPosition position) {
	return wxGBPosition(position.row, position.column);
}

inline wxk_GridPosition ToGridPosition(const wxGBPosition& position) {
	return wxk_GridPosition{position.GetRow(), position.GetCol()};
}

inline wxGBSpan FromGridSpan(wxk_GridSpan span) {
	return wxGBSpan(span.rows, span.columns);
}

inline wxk_GridSpan ToGridSpan(const wxGBSpan& span) {
	return wxk_GridSpan{span.GetRowspan(), span.GetColspan()};
}

inline wxk_Size ToSize(const wxSize& size) {
	return wxk_Size{size.x, size.y};
}

inline wxPoint2DDouble FromPoint2D(wxk_Point2D point) {
	return wxPoint2DDouble(point.x, point.y);
}

inline wxk_Point2D ToPoint2D(const wxPoint2DDouble& point) {
	return wxk_Point2D{point.m_x, point.m_y};
}

inline wxRect2DDouble FromRect2D(wxk_Rect2D rect) {
	return wxRect2DDouble(rect.x, rect.y, rect.width, rect.height);
}

inline wxk_Rect2D ToRect2D(const wxRect2DDouble& rect) {
	return wxk_Rect2D{rect.m_x, rect.m_y, rect.m_width, rect.m_height};
}

inline wxRect FromRect(wxk_Rect rect) {
	return wxRect(rect.x, rect.y, rect.width, rect.height);
}

inline wxk_Rect ToRect(const wxRect& rect) {
	return wxk_Rect{rect.x, rect.y, rect.width, rect.height};
}

inline wxColour FromColour(wxk_Colour colour) {
	return colour.valid != 0 ? wxColour(colour.red, colour.green, colour.blue, colour.alpha) : wxNullColour;
}

inline wxDateTime FromDateTime(wxk_DateTime value) {
	if (value.valid == 0) return wxInvalidDateTime;
	return wxDateTime(static_cast<wxDateTime::wxDateTime_t>(value.day), static_cast<wxDateTime::Month>(value.month - 1), value.year, static_cast<wxDateTime::wxDateTime_t>(value.hour), static_cast<wxDateTime::wxDateTime_t>(value.minute), static_cast<wxDateTime::wxDateTime_t>(value.second), static_cast<wxDateTime::wxDateTime_t>(value.millisecond));
}

inline wxk_DateTime ToDateTime(const wxDateTime& value) {
	if (!value.IsValid()) return wxk_DateTime{0, 0, 0, 0, 0, 0, 0, 0};
	const wxDateTime::Tm parts = value.GetTm();
	return wxk_DateTime{parts.year, parts.mon + 1, parts.mday, parts.hour, parts.min, parts.sec, parts.msec, 1};
}

inline wxk_Colour ToColour(const wxColour& colour) {
	if (!colour.IsOk()) return wxk_Colour{0, 0, 0, 0, 0};
	return wxk_Colour{colour.Red(), colour.Green(), colour.Blue(), colour.Alpha(), 1};
}

#define WXK_HANDLE(handle, type) \
	inline type* Unwrap(handle* value) { return reinterpret_cast<type*>(value); } \
	inline handle* Wrap(type* value) { return reinterpret_cast<handle*>(value); }

WXK_HANDLE(wxk_Object, wxObject)
WXK_HANDLE(wxk_Variant, wxVariant)
WXK_HANDLE(wxk_VariantList, wxVector<wxVariant>)
WXK_HANDLE(wxk_EvtHandler, wxEvtHandler)
WXK_HANDLE(wxk_Window, wxWindow)
WXK_HANDLE(wxk_Sizer, wxSizer)
WXK_HANDLE(wxk_DataViewColumn, wxDataViewColumn)
WXK_HANDLE(wxk_ToolBarTool, wxToolBarToolBase)
WXK_HANDLE(wxk_Menu, wxMenu)
WXK_HANDLE(wxk_MenuItem, wxMenuItem)
WXK_HANDLE(wxk_Event, wxEvent)
WXK_HANDLE(wxk_StringArray, wxArrayString)

#undef WXK_HANDLE

inline const wxArrayString* Unwrap(const wxk_StringArray* value) {
	return reinterpret_cast<const wxArrayString*>(value);
}

inline const wxClassInfo* Unwrap(const wxk_ClassInfo* value) {
	return reinterpret_cast<const wxClassInfo*>(value);
}

inline const wxk_ClassInfo* Wrap(const wxClassInfo* value) {
	return reinterpret_cast<const wxk_ClassInfo*>(value);
}

// A C long is 32 bits on Windows, so long out-parameters cross as int64_t.
struct OutLong {
	int64_t* target;
	long value = 0;

	operator long*() { return &value; }

	~OutLong() {
		if (target != nullptr) *target = value;
	}
};

template <typename Target, typename Value>
struct CallbackOut {
	Target* target;
	Value value{};

	operator Value*() { return &value; }

	~CallbackOut() {
		if constexpr (std::is_pointer_v<Target>) {
			*target = reinterpret_cast<Target>(value);
		} else {
			*target = static_cast<Target>(value);
		}
	}
};

template <>
struct CallbackOut<wxString, wxk_String*> {
	wxString* target;
	wxk_String* value = nullptr;

	operator wxk_String**() { return &value; }

	~CallbackOut() { *target = TakeString(value); }
};

template <>
struct CallbackOut<wxRect, wxk_Rect> {
	wxRect* target;
	wxk_Rect value{};

	operator wxk_Rect*() { return &value; }

	~CallbackOut() { *target = FromRect(value); }
};

inline wxk_Numbers* ToNumbers(const wxArrayInt& values) {
	auto* numbers = new wxk_Numbers;
	for (int value : values) numbers->values.push_back(value);
	return numbers;
}

inline wxk_Numbers* ToNumbers(const wxArrayTreeItemIds& items) {
	auto* numbers = new wxk_Numbers;
	for (const wxTreeItemId& item : items) numbers->values.push_back(reinterpret_cast<intptr_t>(item.GetID()));
	return numbers;
}

inline wxk_Numbers* ToNumbers(const wxDataViewItemArray& items) {
	auto* numbers = new wxk_Numbers;
	for (const wxDataViewItem& item : items) numbers->values.push_back(reinterpret_cast<intptr_t>(item.GetID()));
	return numbers;
}

template <typename Items>
inline auto ToNumbers(const Items& items) -> decltype(items.begin()->GetID(), static_cast<wxk_Numbers*>(nullptr)) {
	auto* numbers = new wxk_Numbers;
	for (const auto& item : items) numbers->values.push_back(reinterpret_cast<intptr_t>(item.GetID()));
	return numbers;
}

inline wxArrayInt ToIntArray(const int64_t* values, size_t count) {
	wxArrayInt result;
	for (size_t index = 0; index < count; index++) result.push_back(static_cast<int>(values[index]));
	return result;
}

inline wxDataViewItemArray ToDataViewItems(const int64_t* values, size_t count) {
	wxDataViewItemArray result;
	for (size_t index = 0; index < count; index++) result.push_back(wxDataViewItem(reinterpret_cast<void*>(static_cast<intptr_t>(values[index]))));
	return result;
}

template <typename T, typename Native, Native (*Convert)(const T&)>
struct OutValue {
	Native* target;
	T value{};

	operator T&() { return value; }

	~OutValue() {
		if (target != nullptr) *target = Convert(value);
	}
};

inline wxk_StringArray* CopyStrings(const wxArrayString& strings) {
	return Wrap(new wxArrayString(strings));
}

template <typename T>
struct OutNumbers {
	wxk_Numbers** target;
	T value{};

	operator T&() { return value; }

	~OutNumbers() {
		if (target != nullptr) *target = ToNumbers(value);
	}
};

struct WindowList {
	std::vector<wxWindow*> windows;
};

template <typename T>
const T& ValueOf(const wxk_Object* object) {
	static const T none;
	return object != nullptr ? *static_cast<const T*>(reinterpret_cast<const wxObject*>(object)) : none;
}

template <typename T>
T& ValueRef(wxk_Object* object) {
	return *static_cast<T*>(reinterpret_cast<wxObject*>(object));
}

template <typename T>
wxk_Object* CopyValue(const T& value) {
	if constexpr (requires { value.IsOk(); }) {
		if (!value.IsOk()) return nullptr;
	}
	wxObject* copy = new T(value);
	return reinterpret_cast<wxk_Object*>(copy);
}

template <typename List>
wxk_WindowList* ToWindowList(const List& list) {
	auto* copy = new WindowList();
	for (wxWindow* window : list) copy->windows.push_back(window);
	return reinterpret_cast<wxk_WindowList*>(copy);
}

wxClientData* ToClientData(void* handle);
wxTreeItemData* ToTreeItemData(void* handle);
void* FromClientData(const wxClientData* data);

inline wxVector<wxBitmapBundle> ToBitmapBundles(wxk_Object* const* bitmaps, size_t count) {
	wxVector<wxBitmapBundle> bundles;
	bundles.reserve(count);
	for (size_t index = 0; index < count; index++) bundles.push_back(wxBitmapBundle(*static_cast<wxBitmap*>(Unwrap(bitmaps[index]))));
	return bundles;
}

// wxImage::AddHandler takes ownership of the handler, which the analyzer can't see.
// NOLINTBEGIN(clang-analyzer-cplusplus.NewDeleteLeaks)
template <typename Handler>
void AddImageHandler(wxBitmapType type) {
	if (wxImage::FindHandler(type) == nullptr) wxImage::AddHandler(new Handler());
}
// NOLINTEND(clang-analyzer-cplusplus.NewDeleteLeaks)

template <typename T>
T* As(wxk_Event* event) {
	return static_cast<T*>(Unwrap(event));
}

} // namespace wxk
