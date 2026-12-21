using System.Diagnostics.CodeAnalysis;
using WxKit.Interop;

namespace WxKit;

public static unsafe partial class ToolTip {
	/// <summary>Whether tooltips show, which only Windows can turn off. Wraps Enable.</summary>
	public static bool IsEnabled {
		get;
		set {
			Application.VerifyAccess();
			WxKitNative.ToolTipEnable(value ? (byte)1 : (byte)0);
			field = value;
		}
	} = true;

	/// <summary>How long the pointer must rest on a window before its tooltip shows, or null until it is set, for the system's. Windows and macOS apply it. Wraps SetDelay.</summary>
	[DisallowNull]
	public static TimeSpan? InitialDelay {
		get;
		set {
			WxKitNative.ToolTipSetDelay(Milliseconds(value));
			field = value;
		}
	}

	/// <summary>How long a tooltip stays shown, or null until it is set, for the system's. Only Windows applies it. Wraps SetAutoPop.</summary>
	[DisallowNull]
	public static TimeSpan? AutoPopDelay {
		get;
		set {
			WxKitNative.ToolTipSetAutoPop(Milliseconds(value));
			field = value;
		}
	}

	/// <summary>How long the pointer must rest on another window, while a tooltip shows, before that window's shows, or null until it is set, for the system's. Only Windows applies it. Wraps SetReshow.</summary>
	[DisallowNull]
	public static TimeSpan? ReshowDelay {
		get;
		set {
			WxKitNative.ToolTipSetReshow(Milliseconds(value));
			field = value;
		}
	}

	/// <summary>The width, in pixels, at which the text of tooltips made after it is set wraps, -1 for none, 0 for the system's, or null until it is set. Only Windows applies it. Wraps SetMaxWidth.</summary>
	[DisallowNull]
	public static int? MaxWidth {
		get;
		set {
			ArgumentNullException.ThrowIfNull(value);
			Application.VerifyAccess();
			WxKitNative.ToolTipSetMaxWidth(value.Value);
			field = value;
		}
	}

	private static long Milliseconds(TimeSpan? delay) {
		ArgumentNullException.ThrowIfNull(delay);
		Application.VerifyAccess();
		return checked((long)delay.Value.TotalMilliseconds);
	}
}
