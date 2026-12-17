namespace WxKit.Tests;

public class ToolTipTests {
	[Fact]
	public Task SetsTheDelaysOfEveryTooltipOnWindows() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows applies every setting.");
		_ = new Button(frame, label: "Save") { ToolTipText = "Saves the file." };
		ToolTip.SetDelay(TimeSpan.FromMilliseconds(123));
		ToolTip.SetAutoPop(TimeSpan.FromSeconds(9));
		ToolTip.SetReshow(TimeSpan.FromMilliseconds(45));
		try {
			Assert.Contains((123, 9000, 45), Win32.ToolTipDelays());
		} finally {
			ToolTip.SetDelay(TimeSpan.FromMilliseconds(500));
			ToolTip.SetAutoPop(TimeSpan.FromSeconds(5));
			ToolTip.SetReshow(TimeSpan.FromMilliseconds(100));
		}
	});

	[Fact]
	public Task TurnsEveryTooltipOffAndOn() => Gui.Run(() => {
		ToolTip.Enable(false);
		ToolTip.Enable(true);
		ToolTip.SetMaxWidth(0);
	});
}
