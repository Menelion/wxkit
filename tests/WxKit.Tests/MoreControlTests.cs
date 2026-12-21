namespace WxKit.Tests;

public class MoreControlTests {
	[Fact]
	public Task SaysWhenAWindowModalDialogCloses() => Gui.WithFrame(async frame => {
		Dialog dialog = new(frame, "Window modal");
		Application.Post(() => dialog.EndModal(StandardId.Ok));
		Assert.Equal(StandardId.Ok, await dialog.ShowWindowModalAsync());
		dialog.Destroy();
	});

	[Fact]
	public Task MakesADialogsStandardButtons() => Gui.WithFrame(frame => {
		using Dialog dialog = new(frame, "Buttons");
		StdDialogButtonSizer buttons = dialog.CreateStdDialogButtonSizer(DialogButtons.Ok | DialogButtons.Cancel);
		Assert.Equal(StandardId.Ok, buttons.AffirmativeButton?.Id);
		Assert.Equal(StandardId.Cancel, buttons.CancelButton?.Id);
		Assert.Null(buttons.ApplyButton);
		BoxSizer column = new(Orientation.Vertical);
		column.Add(buttons, SizerFlags.Default.Expand());
		dialog.Sizer = column;
		Assert.NotNull(dialog.FindWindow(StandardId.Ok));
	});

	[Fact]
	public Task GivesALinksAddressAsAUri() => Gui.WithFrame(frame => {
		HyperlinkCtrl link = new(frame, "Site", new Uri("https://example.com/page?q=a b"));
		Assert.Equal(new Uri("https://example.com/page?q=a b"), link.Url);
		link.Url = new Uri("help/index.html", UriKind.Relative);
		Assert.Equal("help/index.html", link.Url?.OriginalString);
		Assert.False(link.Url?.IsAbsoluteUri);
		link.Url = null;
		Assert.Null(link.Url);
		HyperlinkCtrl typed = new(frame, "Mail", "mailto:someone@example.com");
		Assert.Equal("mailto", typed.Url?.Scheme);
		HyperlinkCtrl labelled = new(frame, "https://example.com/", (Uri?)null);
		Assert.Equal(new Uri("https://example.com/"), labelled.Url);
		HyperlinkCtrl odd = new(frame, "Odd", "http://a b/");
		Assert.Null(odd.Url);
	});

	[Fact]
	public void ReadsAddressesWxWidgetsGives() {
		Assert.Equal("about:blank", NativeUri.FromText("about:blank")?.AbsoluteUri);
		string page = "data:text/html," + new string('a', 100_000);
		Assert.Equal("data", NativeUri.FromText(page)?.Scheme);
		Assert.Null(NativeUri.FromText(string.Empty));
		Assert.Equal(string.Empty, NativeUri.ToText(null));
		Assert.Equal("https://example.com/a%20b", NativeUri.ToText(new Uri("https://example.com/a b")));
		Assert.True(NativeUri.FromText(Path.Combine(Path.GetTempPath(), "page.pdf"))?.IsFile);
	}

	[Fact]
	public Task ShowsProgress() => Gui.WithFrame(frame => {
		ProgressDialog progress = new("Copying", "Starting", 10, frame, ProgressDialogStyle.CanAbort);
		try {
			Assert.True(progress.Update(4, "Copying four"));
			Assert.Equal(4, progress.Value);
			Assert.Equal("Copying four", progress.Message);
			Assert.Equal(10, progress.Maximum);
			Assert.True(progress.Pulse("Still copying"));
			Assert.False(progress.IsCanceled);
			Assert.False(progress.IsSkipped);
		} finally {
			progress.Destroy();
		}
	});

	[Fact]
	public Task ShowsBitmapsAndBitmapButtons() => Gui.WithFrame(frame => {
		using Bitmap picture = new(32, 24);
		StaticBitmap bitmap = new(frame, picture);
		using Bitmap? shown = bitmap.Bitmap;
		Assert.Equal(new Size(32, 24), shown?.DipSize);
		BitmapButton button = new(frame, picture);
		int clicks = 0;
		button.Click += (_, _) => clicks++;
		CommandLinkButton link = new(frame, "&Save", "Keeps your changes.");
		Assert.Equal("&Save", link.MainLabel);
		Assert.Equal("Keeps your changes.", link.Note);
	});

	[Fact]
	public Task ShowsNoBitmapUntilGivenOne() => Gui.WithFrame(frame => {
		StaticBitmap bitmap = new(frame, null);
		using (Bitmap? none = bitmap.Bitmap) Assert.False(none?.IsOk ?? false);
		using Bitmap picture = new(32, 24);
		bitmap.Bitmap = picture;
		using Bitmap? shown = bitmap.Bitmap;
		Assert.Equal(new Size(32, 24), shown?.DipSize);
	});

	[Fact]
	public Task AddsPagesToEachBook() => Gui.WithFrame(frame => {
		foreach (BookCtrlBase book in (BookCtrlBase[])[new Listbook(frame), new Choicebook(frame), new Simplebook(frame), new Treebook(frame)]) {
			book.AddPage(new Panel(book), "First");
			book.AddPage(new Panel(book), "Second", select: true);
			Assert.Equal(2, book.Pages.Count);
			Assert.Equal(1, book.SelectedIndex);
		}
		Treebook tree = new(frame);
		tree.AddPage(new Panel(tree), "Settings");
		tree.AddSubPage(new Panel(tree), "Display");
		Assert.Equal(0, tree.GetPageParent(1));
	});

	[Fact]
	public Task ShowsAnInfoBar() => Gui.WithFrame(frame => {
		InfoBar bar = new(frame);
		bar.AddButton(StandardId.Undo, "&Undo");
		Assert.True(bar.HasButtonId(StandardId.Undo));
		bar.ShowMessage("The file was deleted.", MessageIcon.Warning);
		bar.RemoveButton(StandardId.Undo);
		Assert.False(bar.HasButtonId(StandardId.Undo));
		bar.Dismiss();
	});

	[Fact]
	public Task HidesAnInfoBarAfterItsTimeout() => Gui.WithFrame(async frame => {
		InfoBar bar = new(frame) {
			ShowEffect = ShowEffect.None,
			HideEffect = ShowEffect.None,
		};
		bar.AddButton(StandardId.Undo, "&Undo");
		bar.CloseButton = InfoBarCloseButton.Yes;
		Assert.Equal(InfoBarCloseButton.Yes, bar.CloseButton);
		bar.ShowMessageFor("Saved.", TimeSpan.FromMilliseconds(100));
		Assert.True(bar.IsShown);
		await Gui.WaitUntil(() => !bar.IsShown);
		bar.RemoveAllButtons();
		Assert.False(bar.HasButtonId(StandardId.Undo));
		Assert.Throws<ArgumentOutOfRangeException>(() => bar.ShowMessageFor("Saved.", TimeSpan.Zero));
	});

	[Fact]
	public Task SetsAnInfoBarsEffectsOneAtATime() => Gui.WithFrame(frame => {
		InfoBar bar = new(frame);
		bar.ShowEffect = ShowEffect.SlideToBottom;
		bar.HideEffect = ShowEffect.SlideToTop;
		Assert.Equal(ShowEffect.SlideToBottom, bar.ShowEffect);
		Assert.Equal(ShowEffect.SlideToTop, bar.HideEffect);
	});

	[Fact]
	public Task RunsAnActivityIndicator() => Gui.WithFrame(frame => {
		ActivityIndicator indicator = new(frame);
		indicator.Start();
		Assert.True(indicator.IsRunning);
		indicator.Stop();
		Assert.False(indicator.IsRunning);
	});

	[Fact]
	public Task GivesComboBoxItemsBitmaps() => Gui.WithFrame(frame => {
		using Bitmap icon = new(16, 16);
		BitmapComboBox combo = new(frame);
		Assert.Equal(0, combo.Append("Red", icon));
		using Bitmap? given = combo.GetItemBitmap(0);
		Assert.Equal(new Size(16, 16), given?.DipSize);
	});

	[Fact]
	public Task RearrangesItems() => Gui.WithFrame(frame => {
		// A complemented position, ~1, is an item that starts unchecked.
		RearrangeList list = new(frame, [2, ~1, 0], ["Name", "Size", "Kind"]);
		Assert.Equal([2, ~1, 0], list.CurrentOrder);
		list.SelectedIndex = 0;
		Assert.True(list.MoveCurrentDown());
		Assert.Equal([~1, 2, 0], list.CurrentOrder);
		using RearrangeDialog dialog = new(frame, "Order the columns.", "Columns", [0, 1], ["Name", "Size"]);
		Assert.Equal([0, 1], dialog.Order);
	});

	[Fact]
	public Task ShowsABannerAndAMiniFrame() => Gui.WithFrame(frame => {
		BannerWindow banner = new(frame);
		banner.SetText("Welcome", "Choose where to start.");
		MiniFrame tools = new(frame, "Tools");
		tools.Destroy();
	});

	[Fact]
	public Task ScrollsAPanel() => Gui.WithFrame(frame => {
		ScrolledWindow scrolled = new(frame, size: new Size(200, 100));
		scrolled.SetScrollRate(0, 10);
		BoxSizer sizer = new(Orientation.Vertical);
		for (int index = 0; index < 30; index++) sizer.Add(new CheckBox(scrolled, $"Option {index}"));
		scrolled.Sizer = sizer;
		scrolled.FitInside();
		Assert.Equal(new Size(0, 10), scrolled.ScrollPixelsPerUnit);
		Assert.Same(scrolled, scrolled.Children[0].Parent);
	});
}
