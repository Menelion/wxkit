namespace WxKit;

internal static class TextRanges {
	// The length can be slow to ask for, so it's only asked for when an index counts from the end.
	// Negative positions mean something else to wxWidgets.
	internal static (int Start, int End) Resolve<T>(Range range, T control, Func<T, int> length) {
		int last = range.Start.IsFromEnd || range.End.IsFromEnd ? length(control) : 0;
		return (Math.Max(range.Start.GetOffset(last), 0), Math.Max(range.End.GetOffset(last), 0));
	}
}
