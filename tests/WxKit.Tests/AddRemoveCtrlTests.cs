namespace WxKit.Tests;

public class AddRemoveCtrlTests {
	private static (AddRemoveCtrl Control, ListBox List, List<string> Calls) Make(Frame frame) {
		AddRemoveCtrl control = new(frame);
		ListBox list = new(control);
		List<string> calls = [];
		control.SetItemsControl(list, () => {
			calls.Add("add");
			list.Append($"Item {list.Items.Count}");
		}, () => {
			calls.Add("remove");
			list.Delete(list.SelectedIndex);
		}, canRemove: () => list.SelectedIndex >= 0);
		return (control, list, calls);
	}

	[Fact]
	public Task TakesTheControlThatShowsTheItemsOnce() => Gui.WithFrame(frame => {
		AddRemoveCtrl control = new(frame);
		Assert.Throws<InvalidOperationException>(() => control.SetButtonsToolTips("Add account", "Remove account"));
		Assert.Throws<ArgumentException>(() => control.SetItemsControl(new ListBox(frame), () => { }, () => { }));
		ListBox list = new(control);
		control.SetItemsControl(list, () => { }, () => { });
		Assert.Throws<InvalidOperationException>(() => control.SetItemsControl(list, () => { }, () => { }));
		control.SetButtonsToolTips("Add account", "Remove account");
	});

	[Fact]
	public Task NamesItsButtonsAndCallsWhatTheyDoOnWindows() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "wxGTK's buttons are tools, and wxOSX's a segmented control, rather than windows.");
		(AddRemoveCtrl control, ListBox list, List<string> calls) = Make(frame);
		frame.Show();
		Button add = Assert.IsType<Button>(control.FindWindow(StandardId.Add));
		Button remove = Assert.IsType<Button>(control.FindWindow(StandardId.Remove));
		Assert.Equal(("Add", "Remove"), (AccessibilityInfo.Of(add).Name, AccessibilityInfo.Of(remove).Name));
		Assert.Equal(("Add", "Remove"), (add.ToolTipText, remove.ToolTipText));
		Win32.Click(add);
		Assert.Equal(["add"], calls);
		Assert.Single(list.Items);
		list.SelectedIndex = 0;
		Win32.Click(remove);
		Assert.Equal(["add", "remove"], calls);
		Assert.Empty(list.Items);
		control.SetButtonsToolTips("Add account", "Remove account");
		Assert.Equal(("Add account", "Remove account"), (AccessibilityInfo.Of(add).Name, AccessibilityInfo.Of(remove).Name));
	});
}
