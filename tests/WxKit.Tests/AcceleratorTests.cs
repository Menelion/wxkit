namespace WxKit.Tests;

public class AcceleratorTests {
	[Fact]
	public Task ReadsAndWritesShortcuts() => Gui.Run(() => {
		Accelerator open = Accelerator.Parse("Ctrl+Shift+O", 10);
		Assert.Equal(new Accelerator(KeyModifiers.Control | KeyModifiers.Shift, 'o', 10), open);
		Assert.Equal("Ctrl+Shift+O", open.ToString());
		Assert.Equal(new Accelerator(KeyModifiers.Alt, KeyCode.F4, 11), Accelerator.Parse("alt-f4", 11));
		Assert.Equal(KeyCode.Delete, Accelerator.Parse("Del", 12).Key);
		Assert.False(Accelerator.TryParse("Crtl+O", 13, out _));
		Assert.False(Accelerator.TryParse("", 13, out _));
		// A menu item's text isn't a shortcut, though wxWidgets would read past its tab.
		Assert.False(Accelerator.TryParse("&Open\tCtrl+O", 13, out _));
		Assert.Throws<FormatException>(() => Accelerator.Parse("Ctrl+", 14));
	});

	[Fact]
	public void RefusesModifiersAShortcutCannotHave() {
		Assert.Throws<ArgumentOutOfRangeException>(() => new Accelerator(KeyModifiers.Meta, 'A', 1));
		Assert.Throws<ArgumentOutOfRangeException>(() => new Accelerator(KeyModifiers.None, KeyCode.None, 1));
		Assert.Throws<ArgumentOutOfRangeException>(() => new Accelerator(KeyModifiers.Control, '\n', 1));
	}

	[Fact]
	public Task KeepsAWindowsShortcuts() => Gui.WithFrame(frame => {
		Assert.Empty(frame.Accelerators);
		Accelerator[] shortcuts = [new(KeyModifiers.Control, 'K', 20), new(KeyModifiers.None, KeyCode.F6, 21)];
		frame.Accelerators = shortcuts;
		Assert.Equal(shortcuts, frame.Accelerators);
		Assert.Throws<ArgumentException>(() => frame.Accelerators = [default]);
		Assert.Equal(shortcuts, frame.Accelerators);
		frame.Accelerators = [];
		Assert.Empty(frame.Accelerators);
	});
}
