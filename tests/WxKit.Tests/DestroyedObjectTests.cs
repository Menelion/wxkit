using System.Runtime.Versioning;

namespace WxKit.Tests;

// Objects one side destroys while the other still uses them, most of which crashed the process.
public class DestroyedObjectTests {
	[Fact]
	public Task AHandlerCanDestroyItsWindowAndSkip() => Gui.WithFrame(frame => {
		Panel panel = new(frame);
		EvtHandler? before = null;
		EvtHandler? after = frame;
		panel.Bind(EventType.Closing, (_, e) => {
			before = e.EventObject;
			panel.Destroy();
			ReuseMemory(frame);
			after = e.EventObject;
			e.Skip();
		});
		panel.Close();
		Assert.True(panel.IsDisposed);
		Assert.Same(panel, before);
		Assert.Null(after);
	});

	[Fact]
	[SupportedOSPlatform("windows")]
	public Task AButtonsClickCanDestroyItAndSkip() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Clicks the button with a window message.");
		Button button = new(frame, "Close");
		button.Click += (_, e) => {
			button.Destroy();
			ReuseMemory(frame);
			e.Skip();
		};
		Win32.Click(button);
		Assert.True(button.IsDisposed);
	});

	// What was freed is then something else, so using it shows.
	private static void ReuseMemory(Window parent) {
		for (int index = 0; index < 200; index++) {
			Panel panel = new(parent);
			Menu menu = new();
			menu.Append(StandardId.Any, new string('x', index + 1));
			menu.Dispose();
			panel.Destroy();
		}
	}
}
