namespace WxKit;

public static unsafe partial class SystemSettings {
	/// <summary>How long after a click another counts as a double click, or null when the platform doesn't say.</summary>
	public static TimeSpan? DoubleClickTime => TimeOf(SystemMetric.DoubleClickTime);

	/// <summary>How long the caret shows before it blinks, which is zero when it doesn't blink, or null when the platform doesn't say.</summary>
	public static TimeSpan? CaretBlinkTime => TimeOf(SystemMetric.CaretOnTime);

	private static TimeSpan? TimeOf(SystemMetric metric) => GetMetric(metric) is int milliseconds ? TimeSpan.FromMilliseconds(milliseconds) : null;
}
