namespace WxKit.Generator.Tweaks;

internal static class Drawing {
	public static void Apply(Binding.Tweaks tweaks) {
		foreach (string value in (string[])["wxFont", "wxPen", "wxBrush", "wxBitmap", "wxIcon", "wxCursor", "wxImage"]) {
			tweaks.Class(value);
		}
		tweaks.Class("wxFont", font => font
			.Rename("GetNativeFontInfoDesc", "NativeFontInfoDescription")
			.Property("NativeFontInfoUserDescription", "GetNativeFontInfoUserDesc", "SetNativeFontInfoUserDesc")
			.Rename("Underlined", "WithUnderline")
			.Rename("Strikethrough", "WithStrikethrough")
			.Guard("wxUSE_PRIVATE_FONTS", "AddPrivateFont"));
		// Enumerating through OnFacename needs a subclass; the static members give the same lists.
		tweaks.Class("wxFontEnumerator", enumerator => enumerator
			.StaticOnly()
			.ParameterName("GetEncodings", "facename", "faceName")
			.ParameterName("IsValidFacename", "facename", "faceName")
			.Summary("GetEncodings", "The encodings a face, or every face, is available in.")
			.Summary("GetFacenames", "The installed font faces, only those available in an encoding or of fixed width when those are given."));
		// SetAlpha without an array leaves the new alpha uninitialized, where InitAlpha makes it opaque.
		tweaks.Class("wxImage").Rename("GetImageExtWildcard", "ImageExtensionWildcard").IgnoreOverload("SetAlpha", "alpha", "unsigned char *");
		// wxMSW's wxIcon has no ConvertToDisabled, though the documentation gives it one.
		tweaks.Class("wxIcon").Ignore("ConvertToDisabled");
		tweaks.Class("wxScreenDC").Ignore("StartDrawingOnTop", "EndDrawingOnTop");
		foreach (string dc in (string[])["wxDC", "wxWindowDC", "wxClientDC", "wxPaintDC", "wxMemoryDC", "wxScreenDC"]) {
			tweaks.Class(dc);
		}
		tweaks.Class("wxDC", dc => dc
			.Property("MappingMode", "GetMapMode", "SetMapMode")
			.Rename("GetSizeMM", "SizeInMillimeters")
			.Internal("GetUserScale", "SetUserScale", "GetLogicalScale", "SetLogicalScale")
			.InheritUnboundBases()
			.Internal("GetBackgroundMode", "SetBackgroundMode", "GetAsBitmap")
			.Property("AreAutomaticBoundingBoxUpdatesEnabled", "AreAutomaticBoundingBoxUpdatesEnabled")
			// The DC would own the context, which is for wxGCDC, which isn't bound.
			.Ignore("SetGraphicsContext"));
		foreach (string graphics in (string[])["wxGraphicsObject", "wxGraphicsPen", "wxGraphicsBrush", "wxGraphicsFont", "wxGraphicsBitmap", "wxGraphicsPath", "wxGraphicsMatrix"]) {
			tweaks.Class(graphics);
		}
		tweaks.NameEnumMember("wxODDEVEN_RULE", "OddEven");
		tweaks.NameEnumMember("wxWINDING_RULE", "Winding");
		tweaks.Enum("wxFontFlag", "FontFlags", isFlags: true, memberPrefix: "wxFONTFLAG_");
		tweaks.ExcludeEnumMembers("wxFontFlag", "wxFONTFLAG_MASK");
		tweaks.Class("wxGraphicsContext", context => context
			.Owned()
			.NonNullReturn("CreateBitmap", "CreateBitmapFromImage", "CreateBrush", "CreateFont", "CreateLinearGradientBrush", "CreateMatrix", "CreatePath", "CreatePen", "CreateRadialGradientBrush", "CreateSubBitmap")
			.Property("IsOffsetEnabled", "OffsetEnabled", "EnableOffset")
			.Ignore("DisableOffset")
			.ParameterEnum("CreateFont", "flags", "FontFlags")
			.ParameterName("CreateFont", "facename", "faceName")
			.ParameterName("CreateLinearGradientBrush", "c1", "startColor")
			.ParameterName("CreateLinearGradientBrush", "c2", "endColor")
			.ParameterName("CreateRadialGradientBrush", "oColor", "startColor")
			.ParameterName("CreateRadialGradientBrush", "cColor", "endColor")
			.ParameterName("CreateMatrix", "d", "d"));
		tweaks.Class("wxGraphicsMatrix", matrix => matrix
			.Ignore("Get")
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
		tweaks.ConstantEnumOf("DragFlags", isFlags: true, "wxDrag_CopyOnly", "wxDrag_AllowMove", "wxDrag_DefaultMove");
		tweaks.Enum("wxDragResult", "DragResult", memberPrefix: "wxDrag");
		tweaks.Class("wxSystemSettings").StaticOnly()
			.NullForNegative("GetMetric", "return")
			.Summary("GetMetric", "Returns a system metric, or null for one the platform doesn't have. Some need a window to be given.");
		// Without a Push, Pop removes one of wxWidgets' own providers, and the standard icons with it.
		tweaks.Class("wxArtProvider", art => art
			.StaticOnly()
			.Ignore("Pop")
			.ParameterEnum("GetMessageBoxIcon", "flags", "MessageIcon")
			.ParameterEnum("GetMessageBoxIconId", "flags", "MessageIcon")
			.ParameterName("GetMessageBoxIcon", "flags", "icon")
			.ParameterName("GetMessageBoxIconId", "flags", "icon"));
	}
}
