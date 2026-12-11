namespace WxKit.Tests;

public class AppPiecesTests {
	[Fact]
	public Task KeepsRecentFilesOnAMenu() => Gui.WithFrame(frame => {
		using FileHistory history = new(maxFiles: 3);
		Assert.Equal(StandardId.File1, history.BaseId);
		Menu recent = new();
		history.UseMenu(recent);
		foreach (string file in (string[])["/a/one.txt", "/a/two.txt", "/a/three.txt", "/a/four.txt"]) history.AddFileToHistory(file);
		// The newest file comes first, and the oldest goes past the maximum.
		Assert.Equal(3, history.Count);
		Assert.Equal("/a/four.txt", history.GetHistoryFile(0));
		Assert.Equal("/a/two.txt", history.GetHistoryFile(2));
		Assert.Equal(3, recent.ItemCount);
		Assert.NotNull(recent.FindItem(StandardId.File1));
		history.RemoveFileFromHistory(0);
		Assert.Equal("/a/three.txt", history.GetHistoryFile(0));
		Assert.Equal(2, recent.ItemCount);
		history.RemoveMenu(recent);
		recent.Dispose();
	});

	[Fact]
	public Task SavesAndRestoresTheFileHistory() => Gui.Run(() => {
		using FileHistory history = new(maxFiles: 3);
		Menu recent = new();
		history.UseMenu(recent);
		Assert.Empty(history.Files);
		history.AddFileToHistory("/a/one.txt");
		history.AddFileToHistory("/a/two.txt");
		Assert.Equal(["/a/two.txt", "/a/one.txt"], history.Files);
		// Restoring keeps the order, leaves out a repeat and an empty name, and stops at the maximum.
		history.Files = ["/b/new.txt", "/b/old.txt", "/b/new.txt", "", "/b/older.txt", "/b/oldest.txt"];
		Assert.Equal(["/b/new.txt", "/b/old.txt", "/b/older.txt"], history.Files);
		Assert.Equal(3, recent.ItemCount);
		history.Files = [];
		Assert.Empty(history.Files);
		Assert.Equal(0, recent.ItemCount);
		history.RemoveMenu(recent);
		recent.Dispose();
	});

	[Fact]
	public Task ShowsASplashScreenUntilItsTimeIsUp() => Gui.Run(async () => {
		using Bitmap picture = new(60, 40);
		SplashScreen splash = new(picture, SplashScreenFlags.CenterOnScreen | SplashScreenFlags.Timeout, TimeSpan.FromMilliseconds(200), null);
		Assert.Equal(SplashScreenFlags.CenterOnScreen | SplashScreenFlags.Timeout, splash.Flags);
		Assert.Equal(TimeSpan.FromMilliseconds(200), splash.Timeout);
		await Gui.WaitUntil(() => splash.IsDisposed, TimeSpan.FromSeconds(5));
	});

	private sealed class Popup(Window parent) : PopupTransientWindow(parent) {
		public int Dismissals { get; private set; }

		protected override void OnDismiss() => Dismissals++;
	}

	[Fact]
	public Task PopsUpAWindowBesideAnother() => Gui.WithFrame(frame => {
		Button button = new(frame, "Open");
		frame.Show();
		Popup popup = new(frame);
		_ = new StaticText(popup, "Inside");
		popup.Size = new Size(80, 40);
		popup.PlaceNear(button.ClientToScreen(new Point(0, 0)), button.Size);
		popup.Popup();
		Assert.True(popup.IsShown);
		// Dismiss hides it without OnDismiss, which only the user dismissing it calls.
		popup.Dismiss();
		Assert.False(popup.IsShown);
		Assert.Equal(0, popup.Dismissals);
		popup.Destroy();
	});

	[Fact]
	public Task ShowsARichToolTip() => Gui.WithFrame(frame => {
		TextCtrl password = new(frame);
		frame.Show();
		RichToolTip tip = new("Caps Lock is on", "The password might come out wrong.") { Icon = MessageIcon.Warning, Timeout = TimeSpan.FromMilliseconds(100) };
		tip.ShowFor(password);
		tip.ShowFor(password, new Rect(0, 0, 10, 10));
		tip.Timeout = TimeSpan.FromSeconds(-1);
		Assert.Throws<ArgumentOutOfRangeException>(() => tip.ShowFor(password));
	});

	[Fact]
	public Task SaysTheApplicationIsBusy() => Gui.WithFrame(frame => {
		BusyInfo busy = new("Loading", frame, title: "Please wait", opacity: 200);
		busy.Update("Still loading");
		busy.Dispose();
		busy.Dispose();
		Assert.Throws<ObjectDisposedException>(() => busy.Update("Done"));
	});

	[Fact]
	public Task ShowsProgressOnTheTaskbar() => Gui.WithFrame(frame => {
		AppProgressIndicator progress = new(frame, 10);
		Assert.Equal(!OperatingSystem.IsLinux(), progress.IsAvailable);
		progress.SetValue(5);
		progress.Pulse();
		progress.SetRange(20);
		Assert.Throws<ArgumentOutOfRangeException>(() => progress.SetValue(-1));
		progress.Dispose();
		Assert.Throws<ObjectDisposedException>(() => progress.Pulse());
	});
}
