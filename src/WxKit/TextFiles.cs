using WxKit.Interop;

namespace WxKit;

public unsafe partial class TextCtrl {
	/// <summary>
	/// Shows a file's text, in place of what the control has, and sets <see cref="IsModified"/> to
	/// false. Wraps LoadFile.
	/// </summary>
	/// <param name="fileName">The file's path.</param>
	/// <param name="fileType">The file's format. RTF is for macOS only.</param>
	/// <exception cref="FileNotFoundException">The file isn't there.</exception>
	/// <exception cref="IOException">The file can't be read.</exception>
	public void Load(string fileName, TextFileType fileType = TextFileType.Any) {
		ArgumentException.ThrowIfNullOrEmpty(fileName);
		WxkWindow* native = Native;
		using LogCapture log = LogCapture.Start();
		byte loaded;
		fixed (char* text = fileName) loaded = WxKitNative.TextCtrlLoadFile(native, text, NativeString.Length(fileName), (int)fileType);
		if (loaded == 0) throw log.NotLoaded(fileName);
	}

	/// <summary>Saves the control's text to a file, and sets <see cref="IsModified"/> to false. Wraps SaveFile.</summary>
	/// <param name="fileName">The file's path, or null for the file last loaded or saved.</param>
	/// <param name="fileType">The file's format. RTF is for macOS only.</param>
	/// <exception cref="IOException">The file can't be written, or no file is given, and none was loaded or saved.</exception>
	public void Save(string? fileName = null, TextFileType fileType = TextFileType.Any) {
		WxkWindow* native = Native;
		using LogCapture log = LogCapture.Start();
		byte saved;
		fixed (char* text = fileName) saved = WxKitNative.TextCtrlSaveFile(native, text, fileName is null ? 0 : NativeString.Length(fileName), (int)fileType);
		if (saved == 0) throw log.NotSaved(fileName);
	}
}

public unsafe partial class StyledTextCtrl {
	/// <summary>Shows a file's text, in place of what the control has, and sets <see cref="IsModified"/> to false. Wraps LoadFile.</summary>
	/// <param name="fileName">The file's path.</param>
	/// <exception cref="FileNotFoundException">The file isn't there.</exception>
	/// <exception cref="IOException">The file can't be read.</exception>
	public void Load(string fileName) {
		ArgumentException.ThrowIfNullOrEmpty(fileName);
		WxkWindow* native = Native;
		using LogCapture log = LogCapture.Start();
		byte loaded;
		fixed (char* text = fileName) loaded = WxKitNative.StyledTextCtrlLoadFile(native, text, NativeString.Length(fileName));
		if (loaded == 0) throw log.NotLoaded(fileName);
	}

	/// <summary>Saves the control's text to a file, and sets <see cref="IsModified"/> to false. Wraps SaveFile.</summary>
	/// <param name="fileName">The file's path.</param>
	/// <exception cref="IOException">The file can't be written.</exception>
	public void Save(string fileName) {
		ArgumentException.ThrowIfNullOrEmpty(fileName);
		WxkWindow* native = Native;
		using LogCapture log = LogCapture.Start();
		byte saved;
		fixed (char* text = fileName) saved = WxKitNative.StyledTextCtrlSaveFile(native, text, NativeString.Length(fileName));
		if (saved == 0) throw log.NotSaved(fileName);
	}
}
