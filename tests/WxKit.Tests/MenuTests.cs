namespace WxKit.Tests;

public class MenuTests {
	[Fact]
	public Task KeepsStandardIdsAndPicksOthers() => Gui.WithFrame(frame => {
		Menu menu = new();
		MenuItem exit = menu.Append(StandardId.Exit);
		MenuItem custom = menu.Append(StandardId.Any, "&Custom", "Does something");
		MenuItem check = menu.Append(StandardId.Any, "&Check", kind: MenuItemKind.Check);
		menu.AppendSeparator();
		Assert.Equal(StandardId.Exit, exit.Id);
		Assert.NotEqual(StandardId.Any, custom.Id);
		Assert.NotEqual(custom.Id, check.Id);
		Assert.Same(menu, exit.Menu);
		MenuBar bar = new();
		bar.Append(menu, "&File");
		frame.MenuBar = bar;
		MenuBar next = new();
		next.Append(new Menu(), "&Edit");
		frame.MenuBar = next;
		Assert.True(bar.IsDisposed);
		Assert.Same(next, frame.MenuBar);
	});

	[Fact]
	public Task ListsAndFindsItems() => Gui.WithFrame(frame => {
		Menu file = new();
		Assert.Equal(0, file.ItemCount);
		Assert.Empty(file.Items);
		MenuItem open = file.Append(StandardId.Open, "&Open	Ctrl+O");
		MenuItem separator = file.AppendSeparator();
		Menu recent = new();
		MenuItem first = recent.Append(StandardId.Any, "&First file");
		MenuItem submenu = file.AppendSubMenu(recent, "&Recent");
		MenuItem exit = file.Append(StandardId.Exit);
		Assert.Equal(4, file.ItemCount);
		Assert.Equal([open, separator, submenu, exit], file.Items);
		Assert.True(file.Items[1].IsSeparator);
		Assert.Same(recent, file.Items[2].SubMenu);
		Assert.Same(open, file.FindItem(StandardId.Open));
		Assert.Same(first, file.FindItem(first.Id));
		Assert.Same(recent, file.FindItem(first.Id)!.Menu);
		Assert.Null(recent.FindItem(StandardId.Open));
		Assert.Null(file.FindItem(StandardId.Copy));
		Assert.Same(open, file.FindItem("Open"));
		Assert.Same(open, file.FindItem("&Open"));
		Assert.Same(first, file.FindItem("First file"));
		Assert.Same(submenu, file.FindItem("Recent"));
		Assert.Null(file.FindItem("Close"));
		Assert.Throws<ArgumentNullException>(() => file.FindItem(null!));
		MenuBar bar = new();
		bar.Append(file, "&File");
		frame.MenuBar = bar;
		Assert.Same(open, bar.GetMenu(0)!.Items[0]);
	});

	[Fact]
	public Task FindsAnItemByLabelAmongItemsThatShareItsId() => Gui.Run(() => {
		using Menu menu = new();
		MenuItem first = menu.Append(1000, "&First");
		Menu more = new();
		MenuItem second = more.Append(1000, "&Second");
		MenuItem submenu = menu.AppendSubMenu(more, "&More");
		MenuItem third = menu.Append(1000, "&Third");
		Assert.Same(first, menu.FindItem("First"));
		Assert.Same(second, menu.FindItem("Second"));
		Assert.Same(more, menu.FindItem("Second")!.Menu);
		Assert.Same(submenu, menu.FindItem("More"));
		Assert.Same(third, menu.FindItem("&Third"));
		Assert.Same(first, menu.FindItem(1000));
	});

	[Fact]
	public Task SaysWhatKindAnItemIs() => Gui.WithFrame(frame => {
		Menu view = new();
		MenuItem normal = view.Append(StandardId.Any, "&Refresh");
		MenuItem check = view.Append(StandardId.Any, "&Word wrap", kind: MenuItemKind.Check);
		MenuItem small = view.Append(StandardId.Any, "&Small", kind: MenuItemKind.Radio);
		MenuItem large = view.Append(StandardId.Any, "&Large", kind: MenuItemKind.Radio);
		MenuItem separator = view.AppendSeparator();
		MenuItem separatorById = view.Append(StandardId.Separator);
		MenuItem submenu = view.AppendSubMenu(new Menu(), "&Zoom");
		(MenuItem Item, MenuItemKind Kind, bool IsCheckable, bool IsRadio, bool IsSeparator)[] expected = [
			(normal, MenuItemKind.Normal, false, false, false),
			(check, MenuItemKind.Check, true, false, false),
			(small, MenuItemKind.Radio, true, true, false),
			(large, MenuItemKind.Radio, true, true, false),
			(separator, MenuItemKind.Separator, false, false, true),
			(separatorById, MenuItemKind.Separator, false, false, true),
			(submenu, MenuItemKind.Normal, false, false, false),
		];
		void AssertKinds() {
			foreach ((MenuItem item, MenuItemKind kind, bool isCheckable, bool isRadio, bool isSeparator) in expected) {
				Assert.Equal(kind, item.Kind);
				Assert.Equal(isCheckable, item.IsCheckable);
				Assert.Equal(isRadio, item.IsRadio);
				Assert.Equal(isSeparator, item.IsSeparator);
			}
		}
		AssertKinds();
		MenuBar bar = new();
		bar.Append(view, "&View");
		frame.MenuBar = bar;
		AssertKinds();
		Assert.Equal(MenuItemKind.Radio, bar.FindItem(large.Id)!.Kind);
		frame.MenuBar = new MenuBar();
		Assert.True(view.IsDisposed);
		Assert.Throws<ObjectDisposedException>(() => check.Kind);
		Assert.Throws<ObjectDisposedException>(() => check.IsCheckable);
		Assert.Throws<ObjectDisposedException>(() => small.IsRadio);
	});

	[Fact]
	public Task EnablesChecksAndRelabelsItems() => Gui.WithFrame(frame => {
		Menu menu = new();
		MenuItem open = menu.Append(StandardId.Any, "&Open	Ctrl+O");
		MenuItem wrap = menu.Append(StandardId.Any, "&Wrap", kind: MenuItemKind.Check);
		MenuBar bar = new();
		bar.Append(menu, "&File");
		frame.MenuBar = bar;
		Assert.True(open.IsEnabled);
		open.IsEnabled = false;
		Assert.False(open.IsEnabled);
		Assert.False(wrap.IsChecked);
		wrap.IsChecked = true;
		Assert.True(wrap.IsChecked);
		Assert.Equal("&Open	Ctrl+O", open.Label);
		open.Label = "&Open...	Ctrl+O";
		Assert.Equal("&Open...	Ctrl+O", open.Label);
	});

	[Fact]
	public Task FindsItemsThroughTheMenuBar() => Gui.WithFrame(frame => {
		Menu menu = new();
		MenuItem wrap = menu.Append(StandardId.Any, "&Wrap", kind: MenuItemKind.Check);
		MenuBar bar = new();
		bar.Append(menu, "&View");
		frame.MenuBar = bar;
		Assert.Same(wrap, bar.FindItem(wrap.Id));
		Assert.Null(bar.FindItem(StandardId.Exit));
	});

	[Fact]
	public Task FreesAMenuNothingOwns() => Gui.WithFrame(frame => {
		Menu popup = new();
		popup.Append(StandardId.Copy);
		int disposed = 0;
		popup.Disposed += (_, _) => disposed++;
		popup.Dispose();
		Assert.True(popup.IsDisposed);
		Assert.Equal(1, disposed);
		popup.Dispose();
		Menu inner = new();
		Menu file = new();
		file.AppendSubMenu(inner, "&Recent");
		MenuBar bar = new();
		bar.Append(file, "&File");
		frame.MenuBar = bar;
		inner.Dispose();
		file.Dispose();
		Assert.False(inner.IsDisposed);
		Assert.False(file.IsDisposed);
	});

	[Fact]
	public Task RaisesDisposedForAMenuDestroyedWithItsMenuBar() => Gui.Run(async () => {
		Frame frame = new(null, "Menus");
		Menu file = new();
		file.Append(StandardId.Exit);
		MenuBar bar = new();
		bar.Append(file, "&File");
		frame.MenuBar = bar;
		int disposed = 0;
		file.Disposed += (_, _) => disposed++;
		frame.Destroy();
		await Gui.WaitUntil(() => frame.IsDisposed);
		Assert.True(file.IsDisposed);
		Assert.Equal(1, disposed);
	});

	[Fact]
	public Task ReachesItemsInASubmenu() => Gui.WithFrame(frame => {
		Menu presets = new();
		MenuItem empty = presets.Append(StandardId.Any, "No presets yet");
		Menu convert = new();
		MenuItem submenu = convert.AppendSubMenu(presets, "&Presets");
		MenuBar bar = new();
		bar.Append(convert, "&Convert");
		frame.MenuBar = bar;
		empty.IsEnabled = false;
		Assert.False(empty.IsEnabled);
		Assert.False(convert.Append(StandardId.Any, "x").Id == submenu.Id);
		Assert.Equal("&Presets", submenu.Label);
		Assert.Same(presets, submenu.SubMenu);
		Assert.Null(empty.SubMenu);
		MenuItem line = convert.AppendSeparator();
		Assert.True(line.IsSeparator);
		Assert.False(empty.IsSeparator);
		empty.Help = "Presets you save show here";
		Assert.Equal("Presets you save show here", empty.Help);
		MenuItem check = convert.Append(StandardId.Any, "&Loop", kind: MenuItemKind.Check);
		check.IsChecked = true;
		Assert.True(check.IsChecked);
		Menu popup = new();
		MenuItem copy = popup.Append(StandardId.Copy);
		popup.Dispose();
		Assert.Throws<ObjectDisposedException>(() => copy.IsEnabled);
	});

	[Fact]
	public Task GivesTheMenuAndTheItemEachTheirOwnSender() => Gui.WithFrame(frame => {
		if (!OperatingSystem.IsWindows()) return;
		Menu menu = new();
		MenuItem item = menu.Append(StandardId.Any, "&Item");
		MenuBar bar = new();
		bar.Append(menu, "&File");
		frame.MenuBar = bar;
		List<object?> senders = [];
		EventHandler<CommandEventArgs> fromMenu = (sender, _) => senders.Add(sender);
		EventHandler<CommandEventArgs> fromItem = (sender, _) => senders.Add(sender);
		menu.Bind(EventType.MenuItemClick, item.Id, fromMenu);
		item.Click += fromItem;
		Win32.ChooseMenuItem(frame, item);
		Assert.Equal([menu, item], senders);
		item.Click -= fromItem;
		Win32.ChooseMenuItem(frame, item);
		Assert.Equal([menu, item, menu], senders);
	});

	[Fact]
	public Task InsertsAndPrependsItems() => Gui.WithFrame(frame => {
		Menu window = new();
		MenuItem second = window.Append(StandardId.Any, "&2 two.txt");
		MenuItem first = window.Insert(0, StandardId.Any, "&1 one.txt", "Shows one.txt");
		MenuItem last = window.Insert(2, StandardId.Any, "&3 three.txt", kind: MenuItemKind.Radio);
		MenuItem line = window.InsertSeparator(0);
		MenuItem tile = window.Prepend(StandardId.Any, "&Tile");
		MenuItem top = window.PrependSeparator();
		Menu layouts = new();
		layouts.Append(StandardId.Any, "&Two columns");
		MenuItem submenu = window.InsertSubMenu(2, layouts, "&Layouts");
		Assert.Equal([top, tile, submenu, line, first, second, last], window.Items);
		Assert.Equal("&1 one.txt", first.Label);
		Assert.Equal("Shows one.txt", first.Help);
		Assert.True(line.IsSeparator && top.IsSeparator);
		Assert.Same(layouts, submenu.SubMenu);
		Assert.Same(window, submenu.Menu);
		Assert.Throws<ArgumentOutOfRangeException>(() => window.Insert(-1, StandardId.Any, "&Before"));
		Assert.Throws<ArgumentOutOfRangeException>(() => window.Insert(window.ItemCount + 1, StandardId.Any, "&After"));
		Assert.Throws<ArgumentOutOfRangeException>(() => window.InsertSeparator(window.ItemCount + 1));
		Assert.Throws<InvalidOperationException>(() => window.InsertSubMenu(0, layouts, "&Again"));
		Assert.Throws<ArgumentException>(() => layouts.InsertSubMenu(0, window, "&Itself"));
		MenuBar bar = new();
		bar.Append(window, "&Files");
		frame.MenuBar = bar;
		MenuItem appended = window.Insert(window.ItemCount, StandardId.Any, "&4 four.txt");
		Assert.Same(appended, window.Items[^1]);
		Assert.Same(appended, bar.FindItem(appended.Id));
	});

	[Fact]
	public Task DeletesAndDestroysItems() => Gui.WithFrame(frame => {
		Menu window = new();
		MenuItem one = window.Append(StandardId.Any, "&1 one.txt");
		MenuItem two = window.Append(StandardId.Any, "&2 two.txt");
		Menu kept = new();
		kept.Append(StandardId.Any, "&Kept");
		MenuItem keptItem = window.AppendSubMenu(kept, "&Kept");
		Menu dropped = new();
		dropped.Append(StandardId.Any, "&Dropped");
		MenuItem droppedItem = window.AppendSubMenu(dropped, "&Dropped");
		MenuBar bar = new();
		bar.Append(window, "&Files");
		frame.MenuBar = bar;
		int disposed = 0;
		dropped.Disposed += (_, _) => disposed++;
		window.Delete(one);
		Assert.Equal([two, keptItem, droppedItem], window.Items);
		Assert.Null(window.FindItem(one.Id));
		Assert.Null(bar.FindItem(one.Id));
		Assert.Throws<ObjectDisposedException>(() => one.Label);
		Assert.Throws<ObjectDisposedException>(() => window.Delete(one));
		Assert.Throws<ArgumentException>(() => kept.Delete(two));
		Assert.Throws<ArgumentNullException>(() => window.Delete(null!));
		// Delete leaves the submenu, which is then the application's.
		window.Delete(keptItem);
		Assert.False(kept.IsDisposed);
		Menu other = new();
		other.AppendSubMenu(kept, "&Kept");
		other.Dispose();
		Assert.True(kept.IsDisposed);
		// Destroy frees the submenu with the item.
		window.Destroy(droppedItem);
		Assert.True(dropped.IsDisposed);
		Assert.Equal(1, disposed);
		Assert.Equal([two], window.Items);
		MenuItem again = window.Append(StandardId.Any, "&3 three.txt");
		Assert.Equal([two, again], window.Items);
	});

	[Fact]
	public Task LetsGoOfADeletedItemsClickHandlers() => Gui.WithFrame(frame => {
		if (!OperatingSystem.IsWindows()) return;
		Menu window = new();
		MenuItem old = window.Append(6300, "&1 one.txt");
		int oldClicks = 0;
		old.Click += (_, _) => oldClicks++;
		MenuBar bar = new();
		bar.Append(window, "&Files");
		frame.MenuBar = bar;
		Win32.ChooseMenuItem(frame, old);
		Assert.Equal(1, oldClicks);
		window.Delete(old);
		// An application that numbers its items gives the next one the same id.
		MenuItem next = window.Append(6300, "&1 two.txt");
		int nextClicks = 0;
		next.Click += (_, _) => nextClicks++;
		Win32.ChooseMenuItem(frame, next);
		Assert.Equal((1, 1), (oldClicks, nextClicks));
	});

	[Fact]
	public Task StopsAnsweringTheShortcutOfADeletedItemOnWindows() => Gui.WithFrame(async frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Posts the key to wxMSW's message loop; InputTests simulates it everywhere.");
		const int F5 = 0x74;
		const int F6 = 0x75;
		Menu menu = new();
		int marked = 0;
		int kept = 0;
		MenuItem mark = menu.Append(StandardId.Any, "&Mark\tF5");
		// On the frame, which the command reaches whether or not the item is still there to handle it.
		frame.Bind(EventType.MenuItemClick, mark.Id, (_, _) => marked++);
		MenuBar bar = new();
		bar.Append(menu, "&Edit");
		frame.MenuBar = bar;
		TextCtrl text = new(frame);
		Win32.PostKeyDown(text, F5);
		await Gui.WaitUntil(() => marked == 1);
		menu.Delete(mark);
		menu.Insert(0, StandardId.Any, "&Keep\tF6").Click += (_, _) => kept++;
		Win32.PostKeyDown(text, F5);
		Win32.PostKeyDown(text, F6);
		// Once the inserted item's key has arrived, the deleted one's, posted before it, has been handled.
		await Gui.WaitUntil(() => kept == 1);
		Assert.Equal(1, marked);
	});

	[Fact]
	public Task GivesTheMenuBarToItsFrame() => Gui.Run(async () => {
		Frame frame = new(null, "Menus");
		Menu menu = new();
		MenuBar bar = new();
		bar.Append(menu, "&File");
		frame.MenuBar = bar;
		Assert.Same(bar, frame.MenuBar);
		Assert.Same(frame, bar.Parent);
		frame.Destroy();
		await Gui.WaitUntil(() => frame.IsDisposed);
		Assert.True(bar.IsDisposed);
		Assert.True(menu.IsDisposed);
	});

	[Fact]
	public Task RaisesClickForItemsInTheApplicationMenuOnMacOS() => Gui.WithFrame(async frame => {
		Assert.SkipUnless(OperatingSystem.IsMacOS(), "Only macOS moves About, Preferences, and Exit to the application menu.");
		List<string> clicked = [];
		List<string> onFrame = [];
		Menu file = new();
		file.Append(StandardId.Preferences, "&Settings...\tCtrl+,").Click += (_, _) => clicked.Add("preferences");
		file.Append(StandardId.About, "&About WxKit Tests").Click += (_, _) => clicked.Add("about");
		file.Append(StandardId.Exit).Click += (_, _) => clicked.Add("exit");
		MenuBar bar = new();
		bar.Append(file, "&File");
		frame.MenuBar = bar;
		// Without the item's handler, wxOSX would end the main loop on Exit.
		frame.Bind(EventType.MenuItemClick, StandardId.Exit, (_, _) => onFrame.Add("exit"));
		frame.Show();
		frame.Raise();
		DateTime deadline = DateTime.UtcNow + TimeSpan.FromSeconds(2);
		while (!Cocoa.HasApplicationMenuItem("About WxKit Tests")) {
			Assert.SkipWhen(DateTime.UtcNow > deadline, "macOS installs a frame's menu bar only once the frame is active, which the runner's isn't.");
			await Task.Delay(10);
		}
		Assert.True(Cocoa.ChooseApplicationMenuItem("About WxKit Tests"));
		Assert.True(Cocoa.ChooseApplicationMenuItem("Settings"));
		Assert.True(Cocoa.ChooseApplicationMenuItem("Quit"));
		Assert.Equal(["about", "preferences", "exit"], clicked);
		Assert.Empty(onFrame);
	});

	[Fact]
	public Task KeepsAWindowMenusItemsWithoutTheAutomaticOneOnMacOS() => Gui.WithFrame(async frame => {
		Assert.SkipUnless(OperatingSystem.IsMacOS(), "Only macOS has a Window menu.");
		Assert.True(MenuBar.AutoWindowMenu);
		MenuBar.AutoWindowMenu = false;
		try {
			Assert.False(MenuBar.AutoWindowMenu);
			Menu window = new();
			window.Append(StandardId.Any, "&1 one.txt");
			window.Append(StandardId.Any, "&2 two.txt");
			MenuBar bar = new();
			bar.Append(window, "&Window");
			frame.MenuBar = bar;
			frame.Show();
			frame.Raise();
			DateTime deadline = DateTime.UtcNow + TimeSpan.FromSeconds(2);
			List<string>? titles;
			while ((titles = Cocoa.MenuItemTitles("Window")) is null) {
				Assert.SkipWhen(DateTime.UtcNow > deadline, "macOS installs a frame's menu bar only once the frame is active, which the runner's isn't.");
				await Task.Delay(10);
			}
			Assert.Equal(["1 one.txt", "2 two.txt"], titles);
		} finally {
			MenuBar.AutoWindowMenu = true;
		}
	});

	[Fact]
	public Task DeletesAnItemTheAutomaticWindowMenuRemovedOnMacOS() => Gui.WithFrame(async frame => {
		Assert.SkipUnless(OperatingSystem.IsMacOS(), "Only macOS has a Window menu.");
		Menu window = new();
		MenuItem first = window.Append(StandardId.Any, "&1 one.txt");
		window.Append(StandardId.Any, "&2 two.txt");
		MenuBar bar = new();
		bar.Append(window, "&Window");
		frame.MenuBar = bar;
		frame.Show();
		frame.Raise();
		DateTime deadline = DateTime.UtcNow + TimeSpan.FromSeconds(2);
		while (Cocoa.MenuItemTitles("Window") is not { } titles || !titles.Contains("Minimize")) {
			Assert.SkipWhen(DateTime.UtcNow > deadline, "macOS installs a frame's menu bar only once the frame is active, which the runner's isn't.");
			await Task.Delay(10);
		}
		window.Delete(first);
		Assert.Equal(1, window.ItemCount);
	});

	[Fact]
	public Task HasNoWindowMenuOffMacOS() => Gui.Run(() => {
		Assert.SkipWhen(OperatingSystem.IsMacOS(), "macOS has a Window menu.");
		Assert.False(MenuBar.AutoWindowMenu);
		MenuBar.AutoWindowMenu = true;
		Assert.False(MenuBar.AutoWindowMenu);
	});
}

public class TimerTests {
	[Fact]
	public Task TicksOnTheGuiThread() => Gui.Run(async () => {
		using Timer timer = new();
		TaskCompletionSource<bool> ticked = new();
		timer.Tick += (_, _) => ticked.TrySetResult(Application.IsGuiThread);
		Assert.True(timer.Start(TimeSpan.FromMilliseconds(10), oneShot: true));
		Assert.True(await ticked.Task.WaitAsync(Gui.Timeout));
	});

	[Fact]
	public Task TicksRepeatedlyUntilStopped() => Gui.Run(async () => {
		using Timer timer = new();
		int ticks = 0;
		timer.Tick += (_, _) => ticks++;
		timer.Start(TimeSpan.FromMilliseconds(10));
		Assert.True(timer.IsRunning);
		await Gui.WaitUntil(() => ticks >= 3);
		timer.Stop();
		Assert.False(timer.IsRunning);
	});

	[Fact]
	public Task IsDisposedOnceDisposed() => Gui.Run(() => {
		Timer timer = new();
		timer.Dispose();
		Assert.True(timer.IsDisposed);
		Assert.Throws<ObjectDisposedException>(() => timer.Start(TimeSpan.FromSeconds(1)));
		timer.Dispose();
	});

	[Fact]
	public Task RefusesAnIntervalOfZero() => Gui.Run(() => {
		using Timer timer = new();
		Assert.Throws<ArgumentOutOfRangeException>(() => timer.Start(TimeSpan.Zero));
	});
}

public class DialogTests {
	[Fact]
	public Task GivesADialogItsStringsOrWxWidgetsDefaults() => Gui.WithFrame(frame => {
		using FileDialog given = new(frame, "Open a note", wildcard: "Notes (*.txt)|*.txt", style: FileDialogStyle.Open | FileDialogStyle.FileMustExist);
		Assert.Equal("Open a note", given.Message);
		Assert.Equal("Notes (*.txt)|*.txt", given.Wildcard);
		using FileDialog defaults = new(frame);
		Assert.Equal("Select a file", defaults.Message);
		using FileDialog empty = new(frame, string.Empty);
		Assert.Equal(string.Empty, empty.Message);
		using TextEntryDialog entry = new(frame, "Line number:", "Go To Line", "12");
		Assert.Equal("Go To Line", entry.Title);
		Assert.Equal("12", entry.Value);
	});

	[Fact]
	public Task CreatesAndDisposesAMessageDialog() => Gui.WithFrame(async frame => {
		MessageDialog dialog = new(frame, "Never shown", "Caption", MessageDialogStyle.YesNo | MessageDialogStyle.IconQuestion);
		Assert.False(dialog.IsDisposed);
		dialog.Dispose();
		await Gui.WaitUntil(() => dialog.IsDisposed);
		dialog.Dispose();
	});
}
