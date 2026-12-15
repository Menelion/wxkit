using WxKit.Interop;

namespace WxKit;

public unsafe partial class Sound {
	/// <summary>
	/// Loads a sound from a WAV file, and returns null if it could not, such as when the file is
	/// missing. Windows only reads the file as it plays it, so there a file that isn't WAV is found
	/// out when <see cref="Play"/> returns false.
	/// </summary>
	/// <param name="fileName">The file's path.</param>
	public static Sound? FromFile(string fileName) {
		ArgumentNullException.ThrowIfNull(fileName);
		Application.VerifyAccess();
		fixed (char* characters = fileName) return Wrap(WxKitNative.SoundFromFile(characters, (nuint)fileName.Length));
	}

	/// <summary>
	/// Loads a sound from a stream that holds a WAV file, such as a resource, and returns null if it
	/// could not, such as when the stream is empty. Reads the stream to its end, and keeps a copy of
	/// what it read. Windows only reads the sound as it plays it, so there data that isn't WAV is
	/// found out when <see cref="Play"/> returns false. macOS can't play a sound from memory, so there it returns null.
	/// </summary>
	/// <param name="stream">The stream, such as one from <see cref="System.Reflection.Assembly.GetManifestResourceStream(string)"/>.</param>
	public static Sound? FromStream(Stream stream) {
		ArgumentNullException.ThrowIfNull(stream);
		Application.VerifyAccess();
		ArraySegment<byte> data = StreamBytes.ReadToEnd(stream);
		if (data.Count == 0) return null;
		fixed (byte* bytes = data.AsSpan()) return Wrap(WxKitNative.SoundFromData(bytes, (nuint)data.Count));
	}

	private static Sound? Wrap(WxkObject* native) => native is null ? null : new Sound(native);
}
