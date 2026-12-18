#include "shim.h"

#include <wx/dataview.h>

namespace {

wxk_RenderCallback renderCallback = nullptr;
wxk_RendererSizeCallback sizeCallback = nullptr;
wxk_RendererDescribeCallback describeCallback = nullptr;
wxk_RendererActivateCallback activateCallback = nullptr;
wxk_RendererHasEditorCallback hasEditorCallback = nullptr;
wxk_RendererCreateEditorCallback createEditorCallback = nullptr;
wxk_RendererEditorValueCallback editorValueCallback = nullptr;
wxk_Callback freeCallback = nullptr;

// The column deletes it, which lets the .NET renderer go. It takes values of any type, since the
// .NET side reads them as they come.
class ManagedRenderer final : public wxDataViewCustomRenderer {
public:
	ManagedRenderer(void* userdata, wxDataViewCellMode mode, int align) : wxDataViewCustomRenderer(wxS("string"), mode, align), _userdata(userdata) {}

	ManagedRenderer(const ManagedRenderer&) = delete;
	ManagedRenderer& operator=(const ManagedRenderer&) = delete;

	~ManagedRenderer() override {
		freeCallback(_userdata);
	}

	bool IsCompatibleVariantType(const wxString&) const override {
		return true;
	}

	bool SetValue(const wxVariant& value) override {
		_value = value;
		return true;
	}

	bool GetValue(wxVariant& value) const override {
		value = _value;
		return true;
	}

	bool Render(wxRect cell, wxDC* dc, int state) override {
		return renderCallback(_userdata, wxk::Wrap(static_cast<wxObject*>(dc)), wxk::ToRect(cell), state) != 0;
	}

	wxSize GetSize() const override {
		return wxk::FromSize(sizeCallback(_userdata));
	}

#if wxUSE_DATAVIEW_A11Y
	wxString GetAccessibleDescription() const override {
		return wxk::TakeString(describeCallback(_userdata));
	}
#endif

	bool ActivateCell(const wxRect& cell, wxDataViewModel*, const wxDataViewItem& item, unsigned int col, const wxMouseEvent* mouseEvent) override {
		const wxk_Point at = mouseEvent != nullptr ? wxk::ToPoint(mouseEvent->GetPosition()) : wxk_Point{0, 0};
		return activateCallback(_userdata, wxk::ToRect(cell), item.GetID(), col, mouseEvent != nullptr ? 1 : 0, at) != 0;
	}

	bool HasEditorCtrl() const override {
		return hasEditorCallback(_userdata) != 0;
	}

	wxWindow* CreateEditorCtrl(wxWindow* parent, wxRect labelRect, const wxVariant& value) override {
		return wxk::Unwrap(createEditorCallback(_userdata, wxk::Wrap(parent), wxk::ToRect(labelRect), wxk::Wrap(const_cast<wxVariant*>(&value))));
	}

	bool GetValueFromEditorCtrl(wxWindow* editor, wxVariant& value) override {
		return editorValueCallback(_userdata, wxk::Wrap(editor), wxk::Wrap(&value)) != 0;
	}

	const wxVariant& Value() const {
		return _value;
	}

private:
	void* _userdata;
	wxVariant _value;
};

ManagedRenderer* RendererOf(wxk_Object* renderer) {
	return static_cast<ManagedRenderer*>(static_cast<wxDataViewRenderer*>(wxk::Unwrap(renderer)));
}

} // namespace

WXK_FUNCTION(void) wxk_ManagedRenderer_SetCallbacks(wxk_RenderCallback render, wxk_RendererSizeCallback size, wxk_RendererDescribeCallback describe, wxk_RendererActivateCallback activate, wxk_RendererHasEditorCallback hasEditor, wxk_RendererCreateEditorCallback createEditor, wxk_RendererEditorValueCallback editorValue, wxk_Callback onFree) noexcept {
	renderCallback = render;
	sizeCallback = size;
	describeCallback = describe;
	activateCallback = activate;
	hasEditorCallback = hasEditor;
	createEditorCallback = createEditor;
	editorValueCallback = editorValue;
	freeCallback = onFree;
}

WXK_FUNCTION(wxk_Object*) wxk_ManagedRenderer_new(void* userdata, int32_t mode) noexcept {
	return wxk::Guard<wxk_Object*>(nullptr, [&]() -> wxk_Object* {
		try {
			return wxk::Wrap(static_cast<wxObject*>(new ManagedRenderer(userdata, static_cast<wxDataViewCellMode>(mode), wxDVR_DEFAULT_ALIGNMENT)));
		} catch (...) {
			freeCallback(userdata);
			throw;
		}
	});
}

WXK_FUNCTION(wxk_DataViewColumn*) wxk_DataViewCtrl_AddCustomColumn(wxk_Window* view, uint8_t prepend, const char16_t* label, size_t labelLength, wxk_Object* renderer, int32_t modelColumn, int32_t width, int32_t align, int32_t flags) noexcept {
	ManagedRenderer* added = RendererOf(renderer);
	wxDataViewColumn* column = nullptr;
	wxk_DataViewColumn* result = wxk::Guard<wxk_DataViewColumn*>(nullptr, [&]() -> wxk_DataViewColumn* {
		column = new wxDataViewColumn(wxk::FromUtf16(label, labelLength), added, static_cast<unsigned int>(modelColumn), width, static_cast<wxAlignment>(align), flags);
		auto* control = static_cast<wxDataViewCtrl*>(wxk::Unwrap(view));
		if (!(prepend != 0 ? control->PrependColumn(column) : control->AppendColumn(column))) return nullptr;
		return wxk::Wrap(column);
	});
	if (result == nullptr) {
		// The column owns the renderer once it has one.
		if (column != nullptr) delete column;
		else delete added;
	}
	return result;
}

WXK_FUNCTION(void) wxk_ManagedRenderer_GetValue(wxk_Object* renderer, wxk_Variant* value) noexcept {
	wxk::Guard([&] { *wxk::Unwrap(value) = RendererOf(renderer)->Value(); });
}

WXK_FUNCTION(void) wxk_ManagedRenderer_RenderText(wxk_Object* renderer, const char16_t* text, size_t textLength, int32_t xOffset, wxk_Rect cell, wxk_Object* dc, int32_t state) noexcept {
	wxk::Guard([&] { RendererOf(renderer)->RenderText(wxk::FromUtf16(text, textLength), xOffset, wxk::FromRect(cell), static_cast<wxDC*>(wxk::Unwrap(dc)), state); });
}

// Returns 0 when the model gave the cell no style.
WXK_FUNCTION(uint8_t) wxk_ManagedRenderer_GetStyle(wxk_Object* renderer, wxk_Colour* foreground, wxk_Colour* background, uint8_t* bold, uint8_t* italic, uint8_t* strikethrough) noexcept {
	return wxk::Guard<uint8_t>(0, [&]() -> uint8_t {
		const wxDataViewItemAttr& attr = RendererOf(renderer)->GetAttr();
		*foreground = attr.HasColour() ? wxk::ToColour(attr.GetColour()) : wxk_Colour{};
		*background = attr.HasBackgroundColour() ? wxk::ToColour(attr.GetBackgroundColour()) : wxk_Colour{};
		*bold = attr.GetBold() ? 1 : 0;
		*italic = attr.GetItalic() ? 1 : 0;
		*strikethrough = attr.GetStrikethrough() ? 1 : 0;
		return attr.IsDefault() ? 0 : 1;
	});
}
