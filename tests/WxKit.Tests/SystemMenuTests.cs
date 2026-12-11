namespace WxKit.Tests;

public class SystemMenuTests {
	[Fact]
	public Task AddsAnItemToTheSystemMenu() => Gui.WithFrame(frame => {
		frame.Show();
		if (!OperatingSystem.IsWindows()) {
			Assert.Null(frame.SystemMenu);
			return;
		}
		Menu menu = frame.SystemMenu!;
		Assert.Same(menu, frame.SystemMenu);
		menu.AppendSeparator();
		MenuItem onTop = menu.Append(TopLevelWindow.SystemMenuId(1), "Always on top", kind: MenuItemKind.Check);
		int clicks = 0;
		onTop.Click += (_, _) => clicks++;
		Win32.ChooseSystemMenuItem(frame, onTop);
		Assert.Equal(1, clicks);
	});

	[Fact]
	public void GivesIdsWindowsReports() {
		Assert.Equal(16, TopLevelWindow.SystemMenuId(1));
		Assert.Equal(0xEFF0, TopLevelWindow.SystemMenuId(3839));
		Assert.Throws<ArgumentOutOfRangeException>(() => TopLevelWindow.SystemMenuId(0));
		Assert.Throws<ArgumentOutOfRangeException>(() => TopLevelWindow.SystemMenuId(3840));
	}
}
