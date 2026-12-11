namespace WxKit.Tests;

[Xrc("Resources/Dialogs.xrc", "main_frame")]
internal sealed partial class XrcMainFrame;

[Xrc("Resources/Dialogs.xrc", "settings_panel")]
internal sealed partial class XrcSettingsPanel;

[Xrc("Resources/Dialogs.xrc", "context_menu")]
internal sealed partial class XrcContextMenu;

// Windows and menus made from XRC, by name and through the classes the source generator writes.
public class XrcTests {
	private const string Document = """
		<?xml version="1.0" encoding="ISO-8859-1"?>
		<resource xmlns="http://www.wxwidgets.org/wxxrc">
			<object class="wxDialog" name="greeting">
				<title>Gruß</title>
				<object class="wxStaticText" name="message">
					<label>Hello</label>
				</object>
			</object>
		</resource>
		""";

	[Fact]
	public Task MakesAResourceByName() => Gui.Run(() => {
		XmlResource.Load("greeting.xrc", Document);
		using Dialog dialog = XmlResource.Create<Dialog>("greeting");
		Assert.Equal("Gruß", dialog.Title);
		Assert.Equal("Hello", Assert.IsType<StaticText>(dialog.FindWindow("message")).Label);
		Assert.Contains("nothing", Assert.Throws<InvalidOperationException>(() => XmlResource.Create<Dialog>("nothing")).Message);
		Assert.Throws<InvalidCastException>(() => XmlResource.Create<Frame>("greeting"));
		Assert.Equal(XmlResource.Id("message"), XmlResource.Id("message"));
		Assert.True(XmlResource.Unload("greeting.xrc"));
		Assert.Throws<InvalidOperationException>(() => XmlResource.Create<Dialog>("greeting"));
		Assert.Throws<FormatException>(() => XmlResource.Load("broken.xrc", "<resource>"));
	});

	[Fact]
	public Task MakesAFrameWithTypedChildren() => Gui.Run(() => {
		XrcMainFrame main = XrcMainFrame.Create();
		try {
			Assert.Equal("From XRC", main.Frame.Title);
			Assert.Equal("Ada", main.NameText.Value);
			Assert.Equal("OK", main.OkButton.Label);
			Assert.True(main.Remember.IsChecked);
			Assert.Equal("&Name:", main.NameLabel.Label);
			Assert.IsType<Panel>(main.Panel);
			Assert.Equal(XmlResource.Id("open_item"), XrcMainFrame.OpenItemId);
			Assert.NotNull(main.Frame.MenuBar?.FindItem(XrcMainFrame.OpenItemId));
		} finally {
			main.Frame.Destroy();
		}
	});

	[Fact]
	public Task MakesAPanelAndAMenu() => Gui.WithFrame(frame => {
		XrcSettingsPanel settings = XrcSettingsPanel.Create(frame);
		Assert.Same(frame, settings.Panel.Parent);
		Assert.Equal(1, settings.ThemeChoice.Selection);
		XrcContextMenu context = XrcContextMenu.Create();
		Assert.NotNull(context.Menu.FindItem(XrcContextMenu.CopyItemId));
		context.Menu.Dispose();
	});
}
