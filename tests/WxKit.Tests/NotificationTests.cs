namespace WxKit.Tests;

// Never shown: a test's notification can stay on the desktop, and macOS posts only from an app bundle.
public class NotificationTests {
	[Fact]
	public Task MakesAndFreesANotification() => Gui.WithFrame(frame => {
		NotificationMessage notification = new("Saved", "Your tasks are saved.", frame, MessageIcon.Warning);
		notification.Title = "Backed up";
		notification.Message = "Your tasks are backed up.";
		notification.Icon = MessageIcon.Error;
		notification.Click += (_, _) => { };
		Assert.False(notification.IsDisposed);
		notification.Dispose();
		Assert.True(notification.IsDisposed);
		notification.Dispose();
	});
}
