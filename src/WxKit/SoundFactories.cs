using WxKit.Interop;

namespace WxKit;

public unsafe partial class Sound {
	/// <summary>
	/// Loads a sound from a WAV file. Windows only reads the file as it plays it, so there a file
	/// that isn't WAV is found out when <see cref="Play"/> returns false.
	/// </summary>
	/// <param name="fileName">The file's path.</param>
	/// <exception cref="FileNotFoundException">The file isn't there.</exception>
	/// <exception cref="IOException">The file can't be read, or isn't a sound wxWidgets can play.</exception>
	public static Sound FromFile(string fileName) {
		ArgumentNullException.ThrowIfNull(fileName);
		Application.VerifyAccess();
		using LogCapture log = LogCapture.Start();
		WxkObject* native;
		fixed (char* characters = fileName) native = WxKitNative.SoundFromFile(characters, (nuint)fileName.Length);
		return native is not null ? new Sound(native) : throw log.NotLoaded(fileName);
	}

	/// <summary>
	/// Loads a sound from a stream that holds a WAV file, such as a resource. Reads the stream to
	/// its end, and keeps a copy of what it read. Windows only reads the sound as it plays it, so
	/// there data that isn't WAV is found out when <see cref="Play"/> returns false. macOS can't
	/// play a sound from memory, so there an application saves the sound to a file, and loads that.
	/// </summary>
	/// <param name="stream">The stream, such as one from <see cref="System.Reflection.Assembly.GetManifestResourceStream(string)"/>.</param>
	/// <exception cref="IOException">The stream can't be read, is empty, or doesn't hold a sound wxWidgets can play.</exception>
	/// <exception cref="PlatformNotSupportedException">The application is running on macOS.</exception>
	public static Sound FromStream(Stream stream) {
		ArgumentNullException.ThrowIfNull(stream);
		Application.VerifyAccess();
		if (OperatingSystem.IsMacOS()) throw new PlatformNotSupportedException("macOS can't play a sound from memory. Save it to a file, and load it with Sound.FromFile.");
		ArraySegment<byte> data = StreamBytes.ReadToEnd(stream);
		using LogCapture log = LogCapture.Start();
		WxkObject* native = null;
		if (data.Count > 0) fixed (byte* bytes = data.AsSpan()) native = WxKitNative.SoundFromData(bytes, (nuint)data.Count);
		return native is not null ? new Sound(native) : throw log.NotLoaded(null);
	}
}
