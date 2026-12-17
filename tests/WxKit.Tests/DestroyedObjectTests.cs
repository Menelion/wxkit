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

	[Fact]
	public Task AFileHistoryForgetsADestroyedMenu() => Gui.WithFrame(frame => {
		using FileHistory history = new(3);
		Menu recent = new();
		history.UseMenu(recent);
		history.AddFileToHistory("/a/one.txt");
		recent.Dispose();
		ReuseMemory(frame);
		history.AddFileToHistory("/a/two.txt");
		history.RemoveFileFromHistory(0);
		Menu later = new();
		history.UseMenu(later);
		history.AddFilesToMenu(later);
		history.AddFileToHistory("/a/three.txt");
		Assert.Equal(2, later.ItemCount);
		Assert.Equal(2, history.Count);
		later.Dispose();
	});

	[Fact]
	public Task AnItemAFileHistoryRemovesIsDestroyed() => Gui.WithFrame(frame => {
		using FileHistory history = new(1);
		Menu recent = new();
		recent.Append(StandardId.Open);
		history.UseMenu(recent);
		for (int count = 0; count < 50; count++) {
			history.AddFileToHistory($"/a/{count}.txt");
			MenuItem[] items = [.. recent.Items];
			Assert.Equal([StandardId.Open, StandardId.Separator, StandardId.File1], items.Select(item => item.Id));
			history.RemoveFileFromHistory(0);
			ReuseMemory(frame, 2);
			Assert.Throws<ObjectDisposedException>(() => items[1].IsSeparator);
			Assert.Throws<ObjectDisposedException>(() => items[2].Label);
		}
		recent.Dispose();
	});

	// What was freed is then something else, so using it shows.
	private static void ReuseMemory(Window parent, int count = 200) {
		for (int index = 0; index < count; index++) {
			Panel panel = new(parent);
			Menu menu = new();
			menu.Append(StandardId.Any, new string('x', index + 1));
			menu.Dispose();
			panel.Destroy();
		}
	}
}
