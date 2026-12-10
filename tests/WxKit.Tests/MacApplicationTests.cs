using System.ComponentModel;

namespace WxKit.Tests;

public class MacApplicationTests {
	[Fact]
	public Task RaisesWhatMacOSAsks() => Gui.Run(() => {
		List<string> seen = [];
		EventHandler<FilesRequestedEventArgs> open = (_, e) => seen.Add("open " + string.Join(",", e.Paths));
		EventHandler<FilesRequestedEventArgs> print = (_, e) => seen.Add("print " + string.Join(",", e.Paths));
		EventHandler<UrlRequestedEventArgs> url = (_, e) => seen.Add("url " + e.Url);
		EventHandler newDocument = (_, _) => seen.Add("new");
		EventHandler<HandledEventArgs> reopened = (_, e) => {
			seen.Add("reopen");
			e.Handled = true;
		};
		Application.OpenFilesRequested += open;
		Application.PrintFilesRequested += print;
		Application.OpenUrlRequested += url;
		Application.NewDocumentRequested += newDocument;
		Application.Reopened += reopened;
		try {
			Assert.True(Application.HandleRequest(0, ["/a.txt", "/b.txt"]));
			Assert.True(Application.HandleRequest(1, ["/c.txt"]));
			Assert.True(Application.HandleRequest(2, ["myapp://open?id=5"]));
			Assert.True(Application.HandleRequest(3, []));
			Assert.True(Application.HandleRequest(4, []));
			Assert.Equal(["open /a.txt,/b.txt", "print /c.txt", "url myapp://open?id=5", "new", "reopen"], seen);
		} finally {
			Application.OpenFilesRequested -= open;
			Application.PrintFilesRequested -= print;
			Application.OpenUrlRequested -= url;
			Application.NewDocumentRequested -= newDocument;
			Application.Reopened -= reopened;
		}
		// Unhandled, a reopen is left to wxWidgets.
		Assert.False(Application.HandleRequest(4, []));
	});

	[Fact]
	public Task TurnsWindowTabbingOnAndOff() => Gui.Run(() => {
		Assert.False(Application.AutomaticWindowTabbing);
		Application.AutomaticWindowTabbing = true;
		Assert.True(Application.AutomaticWindowTabbing);
		Application.AutomaticWindowTabbing = false;
		Assert.False(Application.AutomaticWindowTabbing);
	});
}
