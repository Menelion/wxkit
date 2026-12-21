using WxKit.Interop;

namespace WxKit;

// wxWidgets shows what it logs in a dialog, so while loading or saving, it's kept for the exception.
internal readonly unsafe ref struct LogCapture {
	private readonly WxkLogCapture* _native;

	private LogCapture(WxkLogCapture* native) => _native = native;

	public static LogCapture Start() => new(WxKitNative.LogCaptureNew());

	public IOException NotLoaded(string? fileName) {
		if (fileName is null) return new IOException(Message("The stream", "loaded"));
		string message = Message($"'{fileName}'", "loaded");
		return File.Exists(fileName) ? new IOException(message) : new FileNotFoundException(message, fileName);
	}

	public IOException NotSaved(string? fileName) => new(Message(fileName is null ? "The data" : $"'{fileName}'", "saved"));

	public void Dispose() => WxKitNative.LogCaptureDelete(_native);

	private string Message(string subject, string done) {
		string why = NativeString.Take(WxKitNative.LogCaptureGetText(_native));
		return $"{subject} could not be {done}.{(why.Length > 0 ? " " + why : "")}";
	}
}
