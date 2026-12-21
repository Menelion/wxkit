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
		get => NativeDateTime.TimeFromNative(WxKitNative.TimePickerCtrlGetValue(Native)) ?? default;
		set => WxKitNative.TimePickerCtrlSetTime(Native, value.Hour, value.Minute, value.Second);
	}

	private static WxkWindow* CreateNative(Window parent, int id, Point? position, Size? size, WindowStyle style) {
		Application.VerifyAccess();
		ArgumentNullException.ThrowIfNull(parent);
		return WxKitNative.TimePickerCtrlNew((WxkWindow*)parent.Native, id, default, position ?? Point.Default, size ?? Size.Default, (long)style);
	}
}

public unsafe partial class DateEventArgs {
	/// <summary>In a <see cref="TimePickerCtrl.TimeChanged"/> event, the time entered, to the second, and null in any other. Its <see cref="Date"/> is then only the day the control keeps with the time.</summary>
	public TimeOnly? Time => EventObject is TimePickerCtrl ? NativeDateTime.TimeFromNative(WxKitNative.DateEventGetDate(Handle)) : null;
}
