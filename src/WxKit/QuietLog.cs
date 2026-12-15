using WxKit.Interop;

namespace WxKit;

// wxWidgets' failed-load log shows the user an error dialog, though the caller is told.
internal readonly ref struct QuietLog {
	private readonly bool _wasEnabled;

	private QuietLog(bool wasEnabled) => _wasEnabled = wasEnabled;

	public static QuietLog Start() => new(WxKitNative.LogEnable(0) != 0);

	public void Dispose() => WxKitNative.LogEnable(_wasEnabled ? (byte)1 : (byte)0);
}
