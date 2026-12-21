using System.Text;

namespace WxKit.Tests;

public class SoundTests {
	// Silence, so a test that plays it can't be heard over a screen reader.
	private static byte[] Silence() {
		const int rate = 8000;
		byte[] samples = new byte[rate / 20];
		Array.Fill(samples, (byte)128);
		using MemoryStream wave = new();
		using (BinaryWriter writer = new(wave, Encoding.ASCII, leaveOpen: true)) {
			writer.Write("RIFF"u8);
			writer.Write(36 + samples.Length);
			writer.Write("WAVE"u8);
			writer.Write("fmt "u8);
			writer.Write(16);
			writer.Write((short)1);
			writer.Write((short)1);
			writer.Write(rate);
			writer.Write(rate);
			writer.Write((short)1);
			writer.Write((short)8);
			writer.Write("data"u8);
			writer.Write(samples.Length);
			writer.Write(samples);
		}
		return wave.ToArray();
	}

	// Windows can't play without an output device, and on macOS wxWidgets' Play returns false even when it plays.
	private static bool CanPlay => OperatingSystem.IsWindows() ? Win32.HasAudioOutput : !OperatingSystem.IsMacOS();

	// macOS can't play a sound from memory, so a stream throws there.
	private static bool CanLoadFromAStream => !OperatingSystem.IsMacOS();

	[Fact]
	public Task PlaysASoundFromAStream() => Gui.Run(() => {
		if (!CanLoadFromAStream) {
			Assert.Throws<PlatformNotSupportedException>(() => Sound.FromStream(new MemoryStream(Silence())));
			return;
		}
		using Sound sound = Sound.FromStream(new MemoryStream(Silence()));
		bool played = sound.Play();
		if (CanPlay) Assert.True(played);
		Sound.Stop();
	});

	[Fact]
	public Task PlaysASoundFromAFile() => Gui.Run(() => {
		string path = Path.Combine(Path.GetTempPath(), $"wxkit-{Guid.NewGuid():N}.wav");
		File.WriteAllBytes(path, Silence());
		try {
			using Sound sound = Sound.FromFile(path);
			bool played = sound.Play(SoundFlags.Sync);
			if (CanPlay) Assert.True(played);
		} finally {
			File.Delete(path);
		}
	});

	[Fact]
	public Task GoesOnPlayingASoundFromAStreamOnceItIsDisposed() => Gui.Run(() => {
		Assert.SkipUnless(CanLoadFromAStream, "macOS can't play a sound from memory.");
		Sound sound = Sound.FromStream(new MemoryStream(Silence()));
		sound.Play(SoundFlags.Async | SoundFlags.Loop);
		sound.Dispose();
		Assert.True(sound.IsDisposed);
		using Sound next = Sound.FromStream(new MemoryStream(Silence()));
		next.Play();
		Sound.Stop();
	});

	[Fact]
	public Task ThrowsForASoundThatIsNotThere() => Gui.Run(() => {
		Assert.Throws<FileNotFoundException>(() => Sound.FromFile(Path.Combine(Path.GetTempPath(), $"wxkit-{Guid.NewGuid():N}.wav")));
		if (CanLoadFromAStream) Assert.Throws<IOException>(() => Sound.FromStream(new MemoryStream()));
	});

	// Only Windows reads a sound as it plays it, rather than as it's loaded.
	[Fact]
	public Task FailsToPlayWhatIsNotASound() => Gui.Run(() => {
		MemoryStream wrong = new("not a sound"u8.ToArray());
		if (!OperatingSystem.IsWindows()) {
			Assert.ThrowsAny<Exception>(() => Sound.FromStream(wrong));
			return;
		}
		using Sound sound = Sound.FromStream(wrong);
		Assert.False(sound.Play(SoundFlags.Sync));
	});
}
