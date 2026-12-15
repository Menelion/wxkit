using WxKit.Interop;

namespace WxKit;

public unsafe partial class InfoBar {
	/// <summary>
	/// Shows <paramref name="message"/> as <see cref="ShowMessage"/> does, and hides the bar once
	/// <paramref name="timeout"/> passes, unless it is closed or shows another message first.
	/// </summary>
	/// <param name="message">The text of the message.</param>
	/// <param name="timeout">
	/// How long the message shows, rounded up to whole seconds, or null, the default, for as long as
	/// the system says notifications show. On Windows that is the "Dismiss notifications after this
	/// amount of time" accessibility setting, and elsewhere 5 seconds. Prefer the default: a message
	/// that goes too soon is one some users can't finish reading.
	/// </param>
	/// <param name="icon">The icon to show beside the message.</param>
	public void ShowMessageFor(string message, TimeSpan? timeout = null, MessageIcon icon = MessageIcon.Information) {
		ArgumentNullException.ThrowIfNull(message);
		if (timeout is TimeSpan duration && duration <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(timeout), "A message that doesn't hide is one ShowMessage shows.");
		// -1 is wxInfoBar::Timeout_Auto, the system's timeout.
		int seconds = timeout is TimeSpan given ? checked((int)Math.Ceiling(given.TotalSeconds)) : -1;
		fixed (char* text = message) WxKitNative.InfoBarShowMessageFor(Native, text, NativeString.Length(message), seconds, (int)icon);
	}
}
