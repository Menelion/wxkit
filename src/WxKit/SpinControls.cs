using WxKit.Interop;

namespace WxKit;

public unsafe partial class SpinCtrl {
	/// <summary>Makes a spin control, showing <paramref name="value"/>, which can be from <paramref name="min"/> to <paramref name="max"/>.</summary>
	public SpinCtrl(Window parent, int value = 0, int min = 0, int max = 100, int id = StandardId.Any, Point? position = null, Size? size = null, SpinCtrlStyle style = SpinCtrlStyle.ArrowKeys) : this(CreateNative(parent, value, min, max, id, position, size, style)) {
	}

	/// <summary>The smallest value the control takes. Setting it keeps <see cref="Max"/>.</summary>
	public int Min {
		get => WxKitNative.SpinCtrlGetMin(Native);
		set => SetRange(value, Max);
	}

	/// <summary>The largest value the control takes. Setting it keeps <see cref="Min"/>.</summary>
	public int Max {
		get => WxKitNative.SpinCtrlGetMax(Native);
		set => SetRange(Min, value);
	}

	private static WxkWindow* CreateNative(Window parent, int value, int min, int max, int id, Point? position, Size? size, SpinCtrlStyle style) {
		Application.VerifyAccess();
		ArgumentNullException.ThrowIfNull(parent);
		fixed (char* text = string.Empty) {
			return WxKitNative.SpinCtrlNew((WxkWindow*)parent.Native, id, text, 0, position ?? Point.Default, size ?? Size.Default, (long)style, min, max, value);
		}
	}
}

public unsafe partial class SpinCtrlDouble {
	/// <summary>Makes a spin control, showing <paramref name="value"/>, which can be from <paramref name="min"/> to <paramref name="max"/>, and changes by <paramref name="increment"/> at each step.</summary>
	public SpinCtrlDouble(Window parent, double value = 0, double min = 0, double max = 100, double increment = 1, int id = StandardId.Any, Point? position = null, Size? size = null, SpinCtrlDoubleStyle style = SpinCtrlDoubleStyle.ArrowKeys) : this(CreateNative(parent, value, min, max, increment, id, position, size, style)) {
	}

	/// <summary>The smallest value the control takes. Setting it keeps <see cref="Max"/>.</summary>
	public double Min {
		get => WxKitNative.SpinCtrlDoubleGetMin(Native);
		set => SetRange(value, Max);
	}

	/// <summary>The largest value the control takes. Setting it keeps <see cref="Min"/>.</summary>
	public double Max {
		get => WxKitNative.SpinCtrlDoubleGetMax(Native);
		set => SetRange(Min, value);
	}

	private static WxkWindow* CreateNative(Window parent, double value, double min, double max, double increment, int id, Point? position, Size? size, SpinCtrlDoubleStyle style) {
		Application.VerifyAccess();
		ArgumentNullException.ThrowIfNull(parent);
		fixed (char* text = string.Empty) {
			return WxKitNative.SpinCtrlDoubleNew((WxkWindow*)parent.Native, id, text, 0, position ?? Point.Default, size ?? Size.Default, (long)style, min, max, value, increment);
		}
	}
}

public unsafe partial class SpinButton {
	/// <summary>The smallest value the button takes. Setting it keeps <see cref="Max"/>.</summary>
	public int Min {
		get => WxKitNative.SpinButtonGetMin(Native);
		set => SetRange(value, Max);
	}

	/// <summary>The largest value the button takes. Setting it keeps <see cref="Min"/>.</summary>
	public int Max {
		get => WxKitNative.SpinButtonGetMax(Native);
		set => SetRange(Min, value);
	}
}
