namespace WxKit.Tests;

public class AboutBoxTests {
	[Fact]
	public Task ShowsAnAboutBox() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows shows the About box as a modal dialog, which the test can close.");
		AboutDialogInfo info = new() {
			Name = "Tester",
			Version = "1.2",
			Description = "Checks the About box.",
			Copyright = "(c) 2026 WxKit",
			License = "MIT",
			WebSite = new Uri("https://github.com/trypsynth/wxkit"),
			Developers = { "Ada", "Grace" },
		};
		string? title = null;
		// wxWidgets destroys the box once it closes, so the title is read in its modal loop.
		Application.Post(() => {
			for (Window? window = Window.FindFocus(); window is not null; window = window.Parent) {
				if (window is Dialog dialog && dialog.IsModal) {
					title = dialog.Title;
					dialog.EndModal(StandardId.Ok);
					return;
				}
			}
		});
		AboutBox.Show(info, frame);
		Assert.NotNull(title);
		Assert.Contains("Tester", title);
	});

	[Fact]
	public void NeedsInfo() => Assert.Throws<ArgumentNullException>(() => AboutBox.Show(null!));
}
