namespace WxKit.Generator.Tweaks;

internal static class Core {
	public static void Apply(Binding.Tweaks tweaks) {
		Windows.Apply(tweaks);
		Events.Apply(tweaks);
		Sizers.Apply(tweaks);
		Controls.Apply(tweaks);
		Lists.Apply(tweaks);
		Dialogs.Apply(tweaks);
		Accessibility.Apply(tweaks);
		Drawing.Apply(tweaks);
		Printing.Apply(tweaks);
		Desktop.Apply(tweaks);
		Libraries.Apply(tweaks);
		Internals.Apply(tweaks);
		Names.Apply(tweaks);
		Summaries.Apply(tweaks);
	}
}
