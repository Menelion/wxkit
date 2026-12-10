namespace WxKit.Tests;

public class PreferencesTests {
	private sealed class Page(string name) : PreferencesPage(name) {
		public int Created { get; private set; }

		public override Window CreateWindow(Window parent) {
			Created++;
			Panel panel = new(parent);
			_ = new CheckBox(panel, "Check for updates");
			return panel;
		}
	}

	private sealed class Advanced() : PreferencesPage(StockPreferencesPage.Advanced) {
		public override Window CreateWindow(Window parent) => new Panel(parent);
	}

	[Fact]
	public Task ShowsThePagesOfAPreferencesWindow() => Gui.WithFrame(frame => {
		Assert.Equal(OperatingSystem.IsMacOS(), PreferencesEditor.ShouldApplyChangesImmediately);
		Assert.Equal(!OperatingSystem.IsMacOS(), PreferencesEditor.ShownModally);
		frame.Show();
		Page general = new("General") { SymbolName = "gearshape" };
		Page unknown = new("Unknown") { SymbolName = "no such symbol" };
		Advanced advanced = new();
		Assert.Null(advanced.Name);
		using PreferencesEditor editor = new("Settings");
		editor.AddPage(general);
		editor.AddPage(advanced);
		editor.AddPage(unknown);
		// Elsewhere than macOS, Show returns once the dialog closes, which this closes from inside it.
		if (PreferencesEditor.ShownModally) Application.Post(editor.Dismiss);
		editor.Show(frame);
		Assert.Equal(1, general.Created);
		editor.Dismiss();
	});

	[Fact]
	public void RefusesAPageThatIsNoStockOne() =>
		Assert.Throws<ArgumentOutOfRangeException>(() => new BadPage());

	private sealed class BadPage() : PreferencesPage((StockPreferencesPage)7) {
		public override Window CreateWindow(Window parent) => new Panel(parent);
	}
}
