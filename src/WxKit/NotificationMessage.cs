using System.Diagnostics.CodeAnalysis;
using WxKit.Interop;

namespace WxKit;

// wxWidgets never frees notifications itself; an undisposed one lives as long as the application.
public sealed unsafe partial class NotificationMessage : IDisposable {
	/// <summary>Creates a notification, which shows once <see cref="Show"/> is called.</summary>
	/// <param name="title">Its title, which is best kept under 64 characters.</param>
	/// <param name="message">What it says below the title.</param>
	/// <param name="parent">The window it is about, or null for the main one.</param>
	/// <param name="icon">The icon beside it.</param>
	public NotificationMessage(string title, string message = "", Window? parent = null, MessageIcon icon = MessageIcon.Information) : this() {
		Title = title;
		Message = message;
		Icon = icon;
		if (parent is not null) Parent = parent;
	}

	/// <summary>The title, which is best kept under 64 characters. Wraps SetTitle.</summary>
	public string Title {
		get;
		set {
			ArgumentNullException.ThrowIfNull(value);
			fixed (char* text = value) WxKitNative.NotificationMessageSetTitle(NativeHandler, text, NativeString.Length(value));
			field = value;
		}
	} = string.Empty;

	/// <summary>What the notification says below its title, which is best kept under 256 characters. Wraps SetMessage.</summary>
	public string Message {
		get;
		set {
			ArgumentNullException.ThrowIfNull(value);
			fixed (char* text = value) WxKitNative.NotificationMessageSetMessage(NativeHandler, text, NativeString.Length(value));
			field = value;
		}
	} = string.Empty;

	/// <summary>The icon beside the notification, other than <see cref="MessageIcon.Question"/>, where the platform shows one. Wraps SetFlags.</summary>
	public MessageIcon Icon {
		get;
		set {
			WxKitNative.NotificationMessageSetFlags(NativeHandler, (int)value);
			field = value;
		}
	} = MessageIcon.Information;

	/// <summary>An icon of the application's own, in place of <see cref="Icon"/>, where the platform shows one, or null when it hasn't been set. Wraps SetIcon.</summary>
	[DisallowNull]
	public Icon? CustomIcon {
		get;
		set {
			ArgumentNullException.ThrowIfNull(value);
			WxKitNative.NotificationMessageSetIcon(NativeHandler, value.Native);
			field = value;
		}
	}

	/// <summary>The window the notification is about, whose top-level window it belongs to, or null, when it hasn't been set, for the main one. Wraps SetParent.</summary>
	[DisallowNull]
	public Window? Parent {
		get;
		set {
			ArgumentNullException.ThrowIfNull(value);
			WxKitNative.NotificationMessageSetParent(NativeHandler, value.Native);
			field = value;
		}
	}

	/// <summary>
	/// Shows the notification, and hides it after <paramref name="timeout"/>, which the system
	/// rounds to seconds, and may ignore. Without one, the system hides it when it would any other,
	/// and with <see cref="Timeout.InfiniteTimeSpan"/> it stays until the user closes it.
	/// </summary>
	public bool Show(TimeSpan? timeout = null) {
		Application.VerifyAccess();
		// wxWidgets takes seconds, or -1 for the system's own timeout, or 0 for none.
		int seconds = -1;
		if (timeout == Timeout.InfiniteTimeSpan) {
			seconds = 0;
		} else if (timeout is TimeSpan time) {
			ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(time, TimeSpan.Zero, nameof(timeout));
			// 0 means never, so round up to a second.
			seconds = Math.Max(1, checked((int)Math.Round(time.TotalSeconds)));
		}
		return WxKitNative.NotificationMessageShow(NativeHandler, seconds) != 0;
	}

	/// <summary>Deletes the notification, which hides it if it is showing.</summary>
	public void Dispose() {
		if (!IsDisposed) WxKitNative.ObjectFree((WxkObject*)NativeHandler);
	}
}
