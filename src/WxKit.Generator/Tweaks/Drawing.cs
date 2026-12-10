namespace WxKit.Generator.Tweaks;

// Fonts, pens, brushes, bitmaps, icons, cursors, and images, drawing contexts, dragging, and the
// system's colors, fonts, and metrics.
internal static class Drawing {
	public static void Apply(Binding.Tweaks tweaks) {
		// Copied like values.
		foreach (string value in (string[])["wxFont", "wxPen", "wxBrush", "wxBitmap", "wxIcon", "wxCursor", "wxImage"]) {
			tweaks.Class(value);
		}
		// Underlined and Strikethrough return changed copies, beside the properties of the same names.
		tweaks.Class("wxFont", font => font
			.Rename("GetNativeFontInfoDesc", "NativeFontInfoDescription")
			.Property("NativeFontInfoUserDescription", "GetNativeFontInfoUserDesc", "SetNativeFontInfoUserDesc")
			.Rename("Underlined", "WithUnderline")
			.Rename("Strikethrough", "WithStrikethrough")
			.Guard("wxUSE_PRIVATE_FONTS", "AddPrivateFont"));
		// Size returns a resized copy, beside the Size property, as Resize resizes the image itself.
		// SetAlpha with no array gives the image an alpha channel it leaves as it was in memory, rather
		// than opaque, as InitAlpha does.
		tweaks.Class("wxImage").Rename("GetImageExtWildcard", "ImageExtensionWildcard").Rename("Size", "Resized").IgnoreOverload("SetAlpha", "alpha", "unsigned char *");
		// wxMSW's wxIcon has no ConvertToDisabled, though the documentation gives it one.
		tweaks.Class("wxIcon").Ignore("ConvertToDisabled");
		// Drawing contexts. wxWidgets 3.3 moved a DC's font, text measurement, and other parts that
		// do not draw to wxReadOnlyDC, which wxDC derives from and which is not bound itself. A
		// getter that can fail returns whether it could, as .NET's Try methods do.
		foreach (string dc in (string[])["wxDC", "wxWindowDC", "wxClientDC", "wxPaintDC", "wxMemoryDC", "wxScreenDC"]) {
			tweaks.Class(dc);
		}
		tweaks.Class("wxDC", dc => dc
			.Property("MappingMode", "GetMapMode", "SetMapMode")
			.Rename("GetSizeMM", "SizeInMillimeters")
			// The scales are written by hand, as properties that give both numbers as one value.
			.Internal("GetUserScale", "SetUserScale", "GetLogicalScale", "SetLogicalScale")
			.InheritUnboundBases()
			// The background mode, solid or transparent, is IsBackgroundTransparent, and the contents,
			// a new bitmap each time, come from ToBitmap, both written by hand in LentDC.cs.
			.Internal("GetBackgroundMode", "SetBackgroundMode", "GetAsBitmap")
			.Property("AreAutomaticBoundingBoxUpdatesEnabled", "AreAutomaticBoundingBoxUpdatesEnabled")
			.Rename("GetClippingBox", "TryGetClippingBox")
			// The DC would own the context, which is for wxGCDC, which isn't bound.
			.Ignore("SetGraphicsContext"));
		// Anti-aliased drawing. A graphics context is made, used, and deleted, as a DC is, and draws
		// with pens, brushes, fonts, paths, and matrices it makes, which are shared like GDI objects.
		foreach (string graphics in (string[])["wxGraphicsObject", "wxGraphicsPen", "wxGraphicsBrush", "wxGraphicsFont", "wxGraphicsBitmap", "wxGraphicsPath", "wxGraphicsMatrix"]) {
			tweaks.Class(graphics);
		}
		// How a path that crosses itself is filled, by the rule each is named for.
		tweaks.NameEnumMember("wxODDEVEN_RULE", "OddEven");
		tweaks.NameEnumMember("wxWINDING_RULE", "Winding");
		// The parts of a graphics font CreateFont makes from a size in pixels and a face, as
		// FontFlags.Bold, without the mask of them all.
		tweaks.Enum("wxFontFlag", "FontFlags", isFlags: true, memberPrefix: "wxFONTFLAG_", exclude: ["wxFONTFLAG_MASK"]);
		// Each Create returns an object, never an empty one. A context is made by hand, in
		// GraphicsContext.cs, from a window, a DC, or an image, as is what is passed as arrays or
		// filled through pointers, and the native context.
		tweaks.Class("wxGraphicsContext", context => context
			.Owned()
			.NonNullReturn("CreateBitmap", "CreateBitmapFromImage", "CreateBrush", "CreateFont", "CreateLinearGradientBrush", "CreateMatrix", "CreatePath", "CreatePen", "CreateRadialGradientBrush", "CreateSubBitmap")
			.Property("IsOffsetEnabled", "OffsetEnabled")
			.Ignore("DisableOffset")
			.ParameterEnum("CreateFont", "flags", "FontFlags")
			.ParameterName("CreateFont", "facename", "faceName")
			.ParameterName("CreateLinearGradientBrush", "c1", "startColor")
			.ParameterName("CreateLinearGradientBrush", "c2", "endColor")
			.ParameterName("CreateRadialGradientBrush", "oColor", "startColor")
			.ParameterName("CreateRadialGradientBrush", "cColor", "endColor")
			.ParameterName("CreateMatrix", "d", "d"));
		// Get fills six pointers, which TransformPoint and TransformDistance take the place of, and
		// the matrix's numbers are what CreateMatrix and Set take.
		tweaks.Class("wxGraphicsMatrix", matrix => matrix
			// wxWidgets' Core Graphics matrix compares d with 0 where it means c, so it is never the
			// identity on macOS. IsIdentity is written by hand, from the matrix's numbers.
			.Ignore("Get", "IsIdentity")
			.ParameterName("Set", "d", "d")
			.ParameterName("Concat", "t", "matrix")
			.ParameterName("IsEqual", "t", "matrix"));
		tweaks.Class("wxGraphicsPath", path => path
			.ParameterName("AddArc", "c", "center")
			.ParameterName("AddArc", "r", "radius")
			.ParameterName("AddArcToPoint", "r", "radius")
			.ParameterName("AddCircle", "r", "radius")
			.ParameterName("AddLineToPoint", "p", "point")
			.ParameterName("MoveToPoint", "p", "point")
			.ParameterName("Contains", "c", "point")
			.ParameterName("AddCurveToPoint", "c1", "control1")
			.ParameterName("AddCurveToPoint", "c2", "control2")
			.ParameterName("AddCurveToPoint", "e", "end")
			.ParameterName("AddQuadCurveToPoint", "cp", "control")
			.ParameterName("AddQuadCurveToPoint", "e", "end"));
		// What a drag may do, and what it did, such as DragResult.Copy, without the type's name again.
		tweaks.ConstantEnumOf("DragFlags", isFlags: true, "wxDrag_CopyOnly", "wxDrag_AllowMove", "wxDrag_DefaultMove");
		tweaks.Enum("wxDragResult", "DragResult", memberPrefix: "wxDrag");
		// The system's colors, fonts, and metrics, and the standard icons.
		tweaks.Class("wxSystemSettings").StaticOnly();
		// Pop takes the newest provider off the stack, which without Push is one of wxWidgets' own, so
		// the standard icons go.
		tweaks.Class("wxArtProvider", art => art
			.StaticOnly()
			.Ignore("Pop")
			// The message box's icons are named by the icon, the only one of a message dialog's styles they read.
			.ParameterEnum("GetMessageBoxIcon", "flags", "MessageIcon")
			.ParameterEnum("GetMessageBoxIconId", "flags", "MessageIcon")
			.ParameterName("GetMessageBoxIcon", "flags", "icon")
			.ParameterName("GetMessageBoxIconId", "flags", "icon"));
	}
}
