using WxKit.Interop;

namespace WxKit;

// SetTime, unlike a wxDateTime of today, can set a time that today's DST change skips.
public unsafe partial class TimePickerCtrl {
	/// <summary>Makes a time picker showing <paramref name="time"/>, or the time now when it is null.</summary>
	public TimePickerCtrl(Window parent, TimeOnly? time = null, int id = StandardId.Any, Point? position = null, Size? size = null, WindowStyle style = WindowStyle.None) : this(CreateNative(parent, id, position, size, style)) {
		if (time is TimeOnly value) Value = value;
	}

	/// <summary>The time entered, to the second.</summary>
	public TimeOnly Value {
		get => NativeDateTime.FromNative(WxKitNative.TimePickerCtrlGetValue(Native)) is DateTime value ? new TimeOnly(value.Hour, value.Minute, value.Second) : default;
		set => WxKitNative.TimePickerCtrlSetTime(Native, value.Hour, value.Minute, value.Second);
	}

	private static WxkWindow* CreateNative(Window parent, int id, Point? position, Size? size, WindowStyle style) {
		Application.VerifyAccess();
		ArgumentNullException.ThrowIfNull(parent);
		return WxKitNative.TimePickerCtrlNew((WxkWindow*)parent.Native, id, default, position ?? Point.Default, size ?? Size.Default, (long)style);
	}
}
