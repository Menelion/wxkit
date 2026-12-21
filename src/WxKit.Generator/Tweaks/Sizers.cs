namespace WxKit.Generator.Tweaks;

internal static class Sizers {
	public static void Apply(Binding.Tweaks tweaks) {
		// Written by hand, since WxKit tracks which window or sizer owns each sizer.
		tweaks.Class("wxSizer").Handwritten().Internal("Add", "AddSpacer", "AddStretchSpacer", "GetItemCount", "Show", "IsShown", "Detach", "Remove", "Replace", "Clear", "GetContainingWindow", "SetContainingWindow").DiscardUnboundReturns();
		tweaks.Class("wxSizerFlags", flags => flags.StaticOnly().InteropOnly().Only("GetDefaultBorder"));
		tweaks.Class("wxBoxSizer", sizer => sizer
			.ParameterEnum("wxBoxSizer", "orient", "Orientation")
			.ParameterEnum("GetOrientation", "return", "Orientation")
			.ParameterEnum("SetOrientation", "orient", "Orientation"));
		tweaks.Class("wxStaticBoxSizer", sizer => sizer.ParameterEnum("wxStaticBoxSizer", "orient", "Orientation").NonNullReturn("GetStaticBox"));
		tweaks.Class("wxGridSizer", sizer => sizer
			.Property("HorizontalGap", "GetHGap", "SetHGap")
			.Property("VerticalGap", "GetVGap", "SetVGap"));
		tweaks.Class("wxFlexGridSizer", sizer => sizer
			.Rename("IsColGrowable", "IsColumnGrowable")
			.Rename("AddGrowableCol", "AddGrowableColumn")
			.Rename("RemoveGrowableCol", "RemoveGrowableColumn")
			.Rename("GetColWidths", "ColumnWidths"));
		tweaks.Class("wxStdDialogButtonSizer");
		tweaks.ConstantEnumOf("WrapSizerFlags", isFlags: true, "wxEXTEND_LAST_ON_EACH_LINE", "wxREMOVE_LEADING_SPACES", "wxWRAPSIZER_DEFAULT_FLAGS");
		tweaks.Class("wxWrapSizer", sizer => sizer.ParameterEnum("wxWrapSizer", "flags", "WrapSizerFlags"));
		// Adding to a grid bag sizer is hand-written, so wxWidgets can't delete a sizer it fails to add.
		tweaks.Class("wxGridBagSizer", grid => grid.Internal("Add", "SetItemPosition", "SetItemSpan").DiscardUnboundReturns().Ignore("FindItem", "FindItemAtPoint", "FindItemAtPosition", "FindItemWithData"));
	}
}
