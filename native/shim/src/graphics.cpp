#include "shim.h"

#include <wx/dcgraph.h>
#include <wx/graphics.h>
#include <vector>

namespace {

wxk_Object* Hand(wxGraphicsContext* context) {
	return reinterpret_cast<wxk_Object*>(static_cast<wxObject*>(context));
}

wxGraphicsContext* ContextOf(wxk_Object* context) {
	return static_cast<wxGraphicsContext*>(reinterpret_cast<wxObject*>(context));
}

std::vector<wxPoint2DDouble> PointsOf(const wxk_Point2D* points, size_t count) {
	std::vector<wxPoint2DDouble> converted;
	converted.reserve(count);
	for (size_t index = 0; index < count; index++) converted.push_back(wxk::FromPoint2D(points[index]));
	return converted;
}

}

WXK_FUNCTION(wxk_Object*) wxk_GraphicsContext_CreateForWindow(wxk_Window* window) noexcept {
	return wxk::Guard<wxk_Object*>(nullptr, [&] { return Hand(wxGraphicsContext::Create(static_cast<wxWindow*>(wxk::Unwrap(window)))); });
}

WXK_FUNCTION(wxk_Object*) wxk_GraphicsContext_CreateForDC(wxk_Object* dc) noexcept {
	return wxk::Guard<wxk_Object*>(nullptr, [&] { return Hand(wxGraphicsContext::CreateFromUnknownDC(*static_cast<wxDC*>(reinterpret_cast<wxObject*>(dc)))); });
}

WXK_FUNCTION(wxk_Object*) wxk_GraphicsContext_CreateForImage(wxk_Object* image) noexcept {
	return wxk::Guard<wxk_Object*>(nullptr, [&] { return Hand(wxGraphicsContext::Create(wxk::ValueRef<wxImage>(image))); });
}

WXK_FUNCTION(wxk_Object*) wxk_GraphicsContext_CreateForMeasuring(void) noexcept {
	return wxk::Guard<wxk_Object*>(nullptr, [&] { return Hand(wxGraphicsContext::Create()); });
}

WXK_FUNCTION(void*) wxk_GraphicsContext_GetNativeContext(wxk_Object* context) noexcept {
	return wxk::Guard<void*>(nullptr, [&] { return ContextOf(context)->GetNativeContext(); });
}

WXK_FUNCTION(void) wxk_GraphicsContext_DrawLines(wxk_Object* context, const wxk_Point2D* points, size_t count, int32_t fillStyle) noexcept {
	wxk::Guard([&] {
		const std::vector<wxPoint2DDouble> converted = PointsOf(points, count);
		ContextOf(context)->DrawLines(converted.size(), converted.data(), static_cast<wxPolygonFillMode>(fillStyle));
	});
}

WXK_FUNCTION(void) wxk_GraphicsContext_StrokeLines(wxk_Object* context, const wxk_Point2D* points, size_t count) noexcept {
	wxk::Guard([&] {
		const std::vector<wxPoint2DDouble> converted = PointsOf(points, count);
		ContextOf(context)->StrokeLines(converted.size(), converted.data());
	});
}

WXK_FUNCTION(void) wxk_GraphicsContext_StrokeLineSegments(wxk_Object* context, const wxk_Point2D* begins, const wxk_Point2D* ends, size_t count) noexcept {
	wxk::Guard([&] {
		const std::vector<wxPoint2DDouble> starts = PointsOf(begins, count);
		const std::vector<wxPoint2DDouble> finishes = PointsOf(ends, count);
		ContextOf(context)->StrokeLines(count, starts.data(), finishes.data());
	});
}

WXK_FUNCTION(void) wxk_GraphicsContext_GetTextExtent(wxk_Object* context, const char16_t* text, size_t textLength, double* width, double* height, double* descent, double* externalLeading) noexcept {
	wxk::Guard([&] { ContextOf(context)->GetTextExtent(wxk::FromUtf16(text, textLength), width, height, descent, externalLeading); });
}

WXK_FUNCTION(size_t) wxk_GraphicsContext_GetPartialTextExtents(wxk_Object* context, const char16_t* text, size_t textLength, double* widths, size_t capacity) noexcept {
	return wxk::Guard<size_t>(0, [&] {
		wxArrayDouble extents;
		ContextOf(context)->GetPartialTextExtents(wxk::FromUtf16(text, textLength), extents);
		for (size_t index = 0; index < extents.size() && index < capacity; index++) widths[index] = extents[index];
		return extents.size();
	});
}

WXK_FUNCTION(void) wxk_GraphicsContext_GetSize(wxk_Object* context, double* width, double* height) noexcept {
	wxk::Guard([&] { ContextOf(context)->GetSize(width, height); });
}

WXK_FUNCTION(void) wxk_GraphicsContext_GetDPI(wxk_Object* context, double* x, double* y) noexcept {
	wxk::Guard([&] { ContextOf(context)->GetDPI(x, y); });
}

WXK_FUNCTION(void) wxk_GraphicsMatrix_Get(const wxk_Object* matrix, double* elements) noexcept {
	wxk::Guard([&] { wxk::ValueOf<wxGraphicsMatrix>(matrix).Get(&elements[0], &elements[1], &elements[2], &elements[3], &elements[4], &elements[5]); });
}

WXK_FUNCTION(wxk_Point2D) wxk_GraphicsMatrix_TransformPoint(const wxk_Object* matrix, wxk_Point2D point, uint8_t distance) noexcept {
	return wxk::Guard<wxk_Point2D>(wxk_Point2D{0, 0}, [&] {
		const wxGraphicsMatrix& value = wxk::ValueOf<wxGraphicsMatrix>(matrix);
		double x = point.x;
		double y = point.y;
		if (distance != 0) value.TransformDistance(&x, &y);
		else value.TransformPoint(&x, &y);
		return wxk_Point2D{x, y};
	});
}
