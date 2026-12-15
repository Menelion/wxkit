namespace WxKit.Generator.Tweaks;

internal static class Accessibility {
	public static void Apply(Binding.Tweaks tweaks) {
		const string accessibility = "wxUSE_ACCESSIBILITY";
		tweaks.Enum("wxAccRole", "AccessibleRole", memberPrefix: "wxROLE_SYSTEM_", guard: accessibility);
		tweaks.Enum("wxAccObject", "AccessibleObjectId", guard: accessibility);
		tweaks.Enum("wxNavDir", "NavigationDirection", guard: accessibility);
		tweaks.Enum("wxAccSelectionFlags", "AccessibleSelection", isFlags: true, guard: accessibility);
		tweaks.ConstantEnum("AccessibleStates", "wxACC_STATE_SYSTEM_", isFlags: true, guard: accessibility);
		tweaks.ConstantEnum("AccessibleEvent", "wxACC_EVENT_", guard: accessibility);
		tweaks.Class("wxAccessible", accessible => accessible
			.Handwritten()
			.Plain()
			.GuardClass(accessibility)
			.Internal("wxAccessible", "NotifyEvent")
			.InternalDirector("GetName", "GetDescription", "GetHelpText", "GetKeyboardShortcut", "GetDefaultAction", "GetValue", "GetRole", "GetState", "GetChildCount", "GetLocation", "GetChild", "GetFocus", "HitTest", "Navigate", "DoDefaultAction", "Select"));
	}
}
