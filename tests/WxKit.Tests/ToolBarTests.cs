namespace WxKit.Tests;

public class ToolBarTests {
	[Fact]
	public Task AddsToolsToAFramesToolBar() => Gui.WithFrame(frame => {
		ToolBar? toolBar = frame.CreateToolBar();
		Assert.NotNull(toolBar);
		Assert.Same(toolBar, frame.ToolBar);
		using Bitmap? open = ArtProvider.GetBitmap(ArtId.FileOpen, ArtClient.ToolBar);
		Assert.NotNull(open);
		toolBar.AddTool("Open", open, "Open a file", id: StandardId.Open);
		toolBar.AddSeparator();
		toolBar.AddTool("Save", open, id: StandardId.Save);
		Assert.True(toolBar.Realize());
		Assert.Equal(3, toolBar.Tools.Count);
	});

	[Fact]
	public Task GivesBackItsTools() => Gui.WithFrame(frame => {
		ToolBar toolBar = frame.CreateToolBar()!;
		using Bitmap? open = ArtProvider.GetBitmap(ArtId.FileOpen, ArtClient.ToolBar);
		Assert.NotNull(open);
		ToolBarTool tool = toolBar.AddTool("Open", open, "Open a file", id: StandardId.Open);
		ToolBarTool? separator = toolBar.AddSeparator();
		ToolBarTool bold = toolBar.AddTool("Bold", open, kind: MenuItemKind.Check);
		Assert.True(toolBar.Realize());
		Assert.NotNull(separator);
		Assert.Same(tool, toolBar.Tools[0]);
		Assert.Same(bold, toolBar.FindById(bold.Id));
		Assert.Same(toolBar, tool.ToolBar);
		Assert.Equal(StandardId.Open, tool.Id);
		Assert.Equal("Open", tool.Label);
		Assert.True(tool.IsButton);
		Assert.True(separator.IsSeparator);
		Assert.Equal(MenuItemKind.Check, bold.Kind);
		Assert.True(bold.CanBeToggled);
		Assert.Equal("Open a file", tool.ShortHelp);
		tool.ShortHelp = "Open a document";
		Assert.Equal("Open a document", tool.ShortHelp);
		tool.LongHelp = "Opens a document from a file";
		Assert.Equal("Opens a document from a file", tool.LongHelp);
		using (Bitmap other = new(open.Width, open.Height)) {
			tool.NormalBitmap = other;
			tool.DisabledBitmap = other;
		}
		using (Bitmap? normal = tool.NormalBitmap) Assert.NotNull(normal);
		using (Bitmap? disabled = tool.DisabledBitmap) Assert.NotNull(disabled);
		tool.DisabledBitmap = null;
		Assert.Null(tool.DisabledBitmap);
		Assert.Equal(2, toolBar.Tools.IndexOf(bold));
		ToolBarTool added = toolBar.InsertTool(1, "Added", open);
		Assert.Equal([tool, added, separator, bold], toolBar.Tools);
		tool.IsEnabled = false;
		Assert.False(tool.IsEnabled);
		bold.IsToggled = true;
		Assert.True(bold.IsToggled);
	});

	[Fact]
	public Task RaisesAToolsClick() => Gui.WithFrame(frame => {
		if (!OperatingSystem.IsWindows()) return;
		ToolBar toolBar = frame.CreateToolBar()!;
		using Bitmap picture = new(16, 16);
		ToolBarTool open = toolBar.AddTool("Open", picture);
		ToolBarTool bold = toolBar.AddTool("Bold", picture, kind: MenuItemKind.Check);
		Assert.NotEqual(open.Id, bold.Id);
		Assert.True(toolBar.Realize());
		List<string> clicked = [];
		EventHandler<CommandEventArgs> once = (sender, _) => {
			Assert.Same(open, sender);
			clicked.Add("open");
		};
		open.Click += once;
		bold.Click += (_, _) => clicked.Add("bold");
		toolBar.ToolClicked += (_, e) => clicked.Add($"bar {e.Id == bold.Id}");
		Win32.Click(open);
		open.Click -= once;
		Win32.Click(open);
		Win32.Click(bold);
		Assert.Equal(["open", "bar False", "bar False", "bold", "bar True"], clicked);
	});

	[Fact]
	public Task MarksItsToolsDestroyed() => Gui.WithFrame(frame => {
		ToolBar toolBar = frame.CreateToolBar()!;
		using Bitmap? open = ArtProvider.GetBitmap(ArtId.FileOpen, ArtClient.ToolBar);
		Assert.NotNull(open);
		ToolBarTool first = toolBar.AddTool("First", open, id: 6200);
		ToolBarTool second = toolBar.AddTool("Second", open, id: 6201);
		ToolBarTool third = toolBar.AddTool("Third", open, id: 6202);
		Assert.True(toolBar.Realize());
		Assert.True(toolBar.DeleteTool(6201));
		Assert.True(second.IsDisposed);
		Assert.Throws<ObjectDisposedException>(() => second.Label);
		Assert.False(toolBar.DeleteTool(6201));
		Assert.True(toolBar.DeleteToolByPosition(1));
		Assert.True(third.IsDisposed);
		Assert.False(first.IsDisposed);
		toolBar.ClearTools();
		Assert.True(first.IsDisposed);
		ToolBarTool last = toolBar.AddTool("Last", open, id: 6203);
		toolBar.Destroy();
		Assert.True(last.IsDisposed);
	});
}
