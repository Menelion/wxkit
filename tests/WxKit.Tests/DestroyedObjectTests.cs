using System.Runtime.Versioning;

namespace WxKit.Tests;

// Objects one side destroys while the other still uses them, most of which crashed the process.
public class DestroyedObjectTests {
	// wxITEM_DROPDOWN, which only XRC makes.
	private const MenuItemKind DropDown = (MenuItemKind)3;

	[Fact]
	public Task AHandlerCanDestroyItsWindowAndSkip() => Gui.WithFrame(frame => {
		Panel panel = new(frame);
		EvtHandler? before = null;
		EvtHandler? after = frame;
		panel.Bind(EventType.Closing, (_, e) => {
			before = e.EventObject;
			panel.Destroy();
			ReuseMemory(frame);
			after = e.EventObject;
			e.Skip();
		});
		panel.Close();
		Assert.True(panel.IsDisposed);
		Assert.Same(panel, before);
		Assert.Null(after);
	});

	[Fact]
	[SupportedOSPlatform("windows")]
	public Task AButtonsClickCanDestroyItAndSkip() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Clicks the button with a window message.");
		Button button = new(frame, "Close");
		button.Click += (_, e) => {
			button.Destroy();
			ReuseMemory(frame);
			e.Skip();
		};
		Win32.Click(button);
		Assert.True(button.IsDisposed);
	});

	[Fact]
	public Task AFileHistoryForgetsADestroyedMenu() => Gui.WithFrame(frame => {
		using FileHistory history = new(3);
		Menu recent = new();
		history.UseMenu(recent);
		history.AddFileToHistory("/a/one.txt");
		recent.Dispose();
		ReuseMemory(frame);
		history.AddFileToHistory("/a/two.txt");
		history.RemoveFileFromHistory(0);
		Menu later = new();
		history.UseMenu(later);
		history.AddFilesToMenu(later);
		history.AddFileToHistory("/a/three.txt");
		Assert.Equal(2, later.ItemCount);
		Assert.Equal(2, history.Count);
		later.Dispose();
	});

	[Fact]
	public Task AnItemAFileHistoryRemovesIsDestroyed() => Gui.WithFrame(frame => {
		using FileHistory history = new(1);
		Menu recent = new();
		recent.Append(StandardId.Open);
		history.UseMenu(recent);
		for (int count = 0; count < 50; count++) {
			history.AddFileToHistory($"/a/{count}.txt");
			MenuItem[] items = [.. recent.Items];
			Assert.Equal([StandardId.Open, StandardId.Separator, StandardId.File1], items.Select(item => item.Id));
			history.RemoveFileFromHistory(0);
			ReuseMemory(frame, 2);
			Assert.Throws<ObjectDisposedException>(() => items[1].IsSeparator);
			Assert.Throws<ObjectDisposedException>(() => items[2].Label);
		}
		recent.Dispose();
	});

	[Fact]
	public Task AMenuHasOneOwner() => Gui.WithFrame(frame => {
		Menu menu = new();
		menu.Append(StandardId.Any, "Item");
		MenuBar bar = new();
		MenuBar other = new();
		Menu parent = new();
		Assert.True(bar.Append(menu, "Menu"));
		Assert.Throws<InvalidOperationException>(() => other.Append(menu, "Menu"));
		Assert.Throws<InvalidOperationException>(() => other.Insert(0, menu, "Menu"));
		Assert.Throws<InvalidOperationException>(() => parent.AppendSubMenu(menu, "Menu"));
		Assert.Same(menu, bar.Remove(0));
		parent.AppendSubMenu(menu, "Menu");
		Assert.Throws<InvalidOperationException>(() => bar.Append(menu, "Menu"));
		Assert.Throws<ArgumentException>(() => menu.AppendSubMenu(parent, "Cycle"));
		Assert.Throws<ArgumentException>(() => parent.AppendSubMenu(parent, "Itself"));
		parent.Dispose();
		Assert.True(menu.IsDisposed);
		bar.Destroy();
		other.Destroy();
	});

	[Fact]
	public Task AMenuBarHasOneFrame() => Gui.WithFrame(async frame => {
		Frame second = new(null, "Second");
		MenuBar bar = new();
		bar.Append(new Menu(), "Menu");
		frame.MenuBar = bar;
		Assert.Throws<InvalidOperationException>(() => second.MenuBar = bar);
		second.Destroy();
		await Gui.WaitUntil(() => second.IsDisposed);
		Assert.False(bar.IsDisposed);
		Assert.Same(bar, frame.MenuBar);
	});

	[Fact]
	public Task AToolBarOwnsADropDownMenu() => Gui.WithFrame(frame => {
		using Bitmap picture = new(16, 16);
		ToolBar toolBar = new(frame);
		toolBar.AddTool(StandardId.Open, "Open", picture, kind: DropDown);
		Menu menu = new();
		menu.Append(StandardId.Any, "Item");
		Assert.True(toolBar.SetDropdownMenu(StandardId.Open, menu));
		menu.Dispose();
		Assert.False(menu.IsDisposed);
		Assert.Throws<InvalidOperationException>(() => toolBar.SetDropdownMenu(StandardId.Open, menu));
		toolBar.Destroy();
		Assert.True(menu.IsDisposed);
	});

	[Fact]
	public Task AWindowOwnsItsSystemMenu() => Gui.Run(async () => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows has system menus.");
		Frame frame = new(null, "System menu");
		Menu menu = frame.SystemMenu!;
		menu.Dispose();
		Assert.False(menu.IsDisposed);
		frame.Destroy();
		await Gui.WaitUntil(() => frame.IsDisposed);
		Assert.True(menu.IsDisposed);
	});

	[Fact]
	[SupportedOSPlatform("windows")]
	public Task AMenuDisposedWhileItPopsUpIsFreedAfterwards() => Gui.WithFrame(async frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Closes the menu with a Windows function.");
		frame.Show();
		Menu menu = new();
		menu.Append(StandardId.Any, "Item");
		bool disposedWhileOpen = true;
		Application.Post(() => {
			menu.Dispose();
			disposedWhileOpen = menu.IsDisposed;
			ReuseMemory(frame);
			Win32.CloseMenu();
		});
		frame.PopupMenu(menu, new Point(1, 1));
		Assert.False(disposedWhileOpen);
		await Gui.WaitUntil(() => menu.IsDisposed);
	});

	[Fact]
	public Task ATaskBarIconForgetsADestroyedMenu() => Gui.WithFrame(frame => {
		using TaskBarIcon icon = new();
		Menu menu = new();
		icon.Menu = menu;
		menu.Dispose();
		Assert.Null(icon.Menu);
	});

	[Fact]
	public Task ADialogDestroyedWhileModalCloses() => Gui.WithFrame(async frame => {
		Dialog dialog = new(frame, "Modal");
		bool destroyedWhileOpen = true;
		Application.Post(() => {
			dialog.Destroy();
			dialog.Dispose();
			destroyedWhileOpen = dialog.IsDisposed;
		});
		Assert.Equal(StandardId.Cancel, dialog.ShowModal());
		Assert.False(destroyedWhileOpen);
		await Gui.WaitUntil(() => dialog.IsDisposed);
	});

	[Fact]
	public Task AWindowModalDialogDestroyedWhileOpenCloses() => Gui.WithFrame(async frame => {
		Assert.SkipWhen(OperatingSystem.IsMacOS(), "Only macOS shows a window modal dialog without waiting for it.");
		Dialog dialog = new(frame, "Window modal");
		Application.Post(() => dialog.Destroy());
		Assert.Equal(StandardId.Cancel, await dialog.ShowWindowModalAsync());
		await Gui.WaitUntil(() => dialog.IsDisposed);
	});

	[Fact]
	public Task ABusyInfoOutlivesItsParent() => Gui.WithFrame(frame => {
		Panel panel = new(frame);
		BusyInfo busy = new("Loading", panel);
		panel.Destroy();
		ReuseMemory(frame);
		busy.Update("Still loading");
		busy.Dispose();
		Assert.Throws<ObjectDisposedException>(() => busy.Update("Done"));
	});

	[Fact]
	public Task ABookLetsGoOfADestroyedPage() => Gui.WithFrame(frame => {
		Notebook book = new(frame);
		Panel first = new(book);
		Panel second = new(book);
		book.AddPage(first, "First", true);
		book.AddPage(second, "Second");
		first.Destroy();
		ReuseMemory(frame);
		Assert.Equal(1, book.PageCount);
		Assert.Same(second, book.GetPage(0));
		book.SelectedIndex = 0;
		second.Destroy();
		Assert.Equal(0, book.PageCount);
	});

	[Fact]
	public Task ASplitterLetsGoOfADestroyedPane() => Gui.WithFrame(frame => {
		SplitterWindow splitter = new(frame);
		Panel first = new(splitter);
		Panel second = new(splitter);
		splitter.SplitVertically(first, second);
		first.Destroy();
		ReuseMemory(frame);
		Assert.Same(second, splitter.Window1);
		Assert.Null(splitter.Window2);
		second.Destroy();
		ReuseMemory(frame);
		Assert.Null(splitter.Window1);
		splitter.Size = new Size(300, 200);
	});

	[Fact]
	public Task AFrameLetsGoOfADestroyedMenuBar() => Gui.WithFrame(frame => {
		MenuBar bar = new();
		bar.Append(new Menu(), "Menu");
		frame.MenuBar = bar;
		bar.Destroy();
		ReuseMemory(frame);
		Assert.Null(frame.MenuBar);
		frame.Size = new Size(300, 200);
	});

	[Fact]
	public Task AStaticBoxSizerOutlivesItsBox() => Gui.WithFrame(frame => {
		BoxSizer column = new(Orientation.Vertical);
		StaticBoxSizer group = new(Orientation.Vertical, frame, "Group");
		Button inside = new(group.StaticBox, "Inside");
		Button below = new(frame, "Below");
		group.Add(inside);
		column.Add(group);
		column.Add(below);
		frame.Sizer = column;
		StaticBox box = group.StaticBox;
		box.Destroy();
		ReuseMemory(frame);
		Assert.True(box.IsDisposed);
		Assert.True(inside.IsDisposed);
		Assert.False(group.IsDisposed);
		frame.Layout();
		Assert.Equal(0, below.Position.Y);
		Button added = new(frame, "Added");
		group.Add(added);
		frame.Layout();
		Assert.Equal(added.Size.Height, below.Position.Y);

		StaticBoxSizer whole = new(Orientation.Vertical, frame, "Whole");
		frame.Sizer = whole;
		whole.StaticBox.Destroy();
		Assert.Same(whole, frame.Sizer);
		frame.Layout();
	});

	// What was freed is then something else, so using it shows.
	private static void ReuseMemory(Window parent, int count = 200) {
		for (int index = 0; index < count; index++) {
			Panel panel = new(parent);
			Menu menu = new();
			menu.Append(StandardId.Any, new string('x', index + 1));
			menu.Dispose();
			panel.Destroy();
		}
	}
}
