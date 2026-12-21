namespace WxKit.Tests;

public class ToolTipTests {
	[Fact]
	public Task SetsTheDelaysOfEveryTooltipOnWindows() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows applies every setting.");
		ToolTip.AutoPopDelay = TimeSpan.FromSeconds(9);
		ToolTip.ReshowDelay = TimeSpan.FromMilliseconds(45);
		_ = new Button(frame, label: "Save") { ToolTipText = "Saves the file." };
		ToolTip.InitialDelay = TimeSpan.FromMilliseconds(123);
		try {
			Assert.Contains((123, 9000, 45), Win32.ToolTipDelays());
		} finally {
			ToolTip.InitialDelay = TimeSpan.FromMilliseconds(500);
			ToolTip.AutoPopDelay = TimeSpan.FromSeconds(5);
			ToolTip.ReshowDelay = TimeSpan.FromMilliseconds(100);
		}
	});

	[Fact]
	public Task TurnsEveryTooltipOffAndOn() => Gui.Run(() => {
		ToolTip.IsEnabled = false;
		ToolTip.IsEnabled = true;
		ToolTip.MaxWidth = 0;
	});
}
