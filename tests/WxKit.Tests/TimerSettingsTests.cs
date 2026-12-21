namespace WxKit.Tests;

public class TimerSettingsTests {
	[Fact]
	public Task TicksOnceAfterItsInterval() => Gui.Run(async () => {
		using Timer timer = new() { IsOneShot = true };
		Assert.Throws<InvalidOperationException>(() => timer.Start());
		Assert.Throws<ArgumentOutOfRangeException>(() => timer.Interval = TimeSpan.Zero);
		TaskCompletionSource ticked = new();
		timer.Tick += (_, _) => ticked.SetResult();
		timer.Interval = TimeSpan.FromMilliseconds(10);
		Assert.False(timer.IsRunning);
		Assert.True(timer.Start());
		await ticked.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
		Assert.False(timer.IsRunning);
	});

	[Fact]
	public Task RemembersWhatItWasStartedWith() => Gui.Run(() => {
		using Timer timer = new();
		Assert.True(timer.Start(TimeSpan.FromMinutes(1), oneShot: true));
		Assert.Equal((TimeSpan.FromMinutes(1), true), (timer.Interval, timer.IsOneShot));
		timer.IsOneShot = false;
		Assert.True(timer.IsRunning);
	});
}
