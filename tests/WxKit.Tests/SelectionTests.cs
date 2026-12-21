namespace WxKit.Tests;

public class SelectionTests {
	[Fact]
	public Task KeepsAPageWhenAHandlerCancels() => Gui.WithFrame(frame => {
		// wxGTK's Notebook only goes back to the page before a canceled change at the next user event.
		Choicebook book = new(frame);
		foreach (string title in (string[])["One", "Two", "Three"]) book.AddPage(new Panel(book), title);
		bool cancel = true;
		List<(int, int)> asked = [], changed = [];
		book.PageChanging += (_, e) => {
			asked.Add((e.OldSelectedIndex, e.SelectedIndex));
			Assert.False(e.Cancel);
			e.Cancel = true;
			Assert.True(e.Cancel);
			e.Cancel = cancel;
		};
		book.PageChanged += (_, e) => changed.Add((e.OldSelectedIndex, e.SelectedIndex));
		book.AdvanceSelection();
		Assert.Equal(0, book.SelectedIndex);
		Assert.Empty(changed);
		cancel = false;
		book.AdvanceSelection();
		book.AdvanceSelection();
		Assert.Equal(2, book.SelectedIndex);
		Assert.Equal([(0, 1), (0, 1), (1, 2)], asked);
		Assert.Equal([(0, 1), (1, 2)], changed);
	});

	[Fact]
	public Task GivesBackAListBoxsSelections() => Gui.WithFrame(frame => {
		ListBox list = new(frame, ["Milk", "Bread", "Eggs", "Tea"], style: ListBoxStyle.Multiple);
		// With Multiple, setting SelectedIndex adds to it.
		list.SelectedIndex = 1;
		list.SelectedIndex = 3;
		Assert.Equal([1, 3], list.SelectedIndices);
	});

	[Fact]
	public Task GivesBackACheckListBoxsCheckedItems() => Gui.WithFrame(frame => {
		CheckListBox list = new(frame, ["Milk", "Bread", "Eggs"]);
		list.Check(0);
		list.Check(2);
		Assert.Equal([0, 2], list.CheckedIndices);
	});

	[Fact]
	public Task GivesBackATreesSelections() => Gui.WithFrame(frame => {
		TreeCtrl tree = new(frame, style: TreeCtrlStyle.Multiple | TreeCtrlStyle.HasButtons);
		TreeItemId root = tree.AddRoot("Library");
		TreeItemId fiction = tree.AppendItem(root, "Fiction");
		TreeItemId poetry = tree.AppendItem(root, "Poetry");
		tree.UnselectAll();
		tree.SelectItem(fiction);
		tree.SelectItem(poetry);
		Assert.Equal(new HashSet<TreeItemId> { fiction, poetry }, tree.Selections.ToHashSet());
	});

	[Fact]
	public Task FocusesATreeItemAndClearsIt() => Gui.WithFrame(frame => {
		TreeCtrl tree = new(frame, style: TreeCtrlStyle.Multiple | TreeCtrlStyle.HasButtons);
		TreeItemId root = tree.AddRoot("Library");
		TreeItemId fiction = tree.AppendItem(root, "Fiction");
		tree.FocusedItem = fiction;
		Assert.Equal(fiction, tree.FocusedItem);
		tree.FocusedItem = null;
		Assert.Null(tree.FocusedItem);
	});

	[Fact]
	public Task SelectsDataViewRows() => Gui.WithFrame(frame => {
		DataViewListCtrl list = new(frame, style: DataViewCtrlStyle.Multiple);
		list.AppendTextColumn("Task");
		foreach (string task in (string[])["Milk", "Bread", "Eggs"]) list.AppendItem([task]);
		DataViewItem first = list.RowToItem(0);
		DataViewItem last = list.RowToItem(2);
		list.Selections = [first, last];
		Assert.Equal(new HashSet<DataViewItem> { first, last }, list.Selections.ToHashSet());
	});

	[Fact]
	public Task ChoosesSeveralInADialog() => Gui.WithFrame(frame => {
		using MultiChoiceDialog dialog = new(frame, "Which?", "Choose", ["Milk", "Bread", "Eggs"]);
		dialog.SelectedIndices = [0, 2];
		Assert.True(dialog.TransferDataFromWindow());
		Assert.Equal([0, 2], dialog.SelectedIndices);
	});

	[Fact]
	public Task ReordersListColumns() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Only the Windows list control can reorder its columns. wxWidgets's own, which Linux and macOS use, cannot.");
		ListView list = new(frame);
		list.InsertColumn(0, "Name");
		list.InsertColumn(1, "Size");
		list.InsertColumn(2, "Kind");
		list.ColumnOrder = [2, 0, 1];
		Assert.Equal([2, 0, 1], list.ColumnOrder);
		Assert.Equal(0, list.GetColumnPosition(2));
		Assert.Equal(2, list.GetColumnPosition(1));
		Assert.Equal(2, list.GetColumnAtPosition(0));
		Assert.Equal(1, list.GetColumnAtPosition(2));
	});

	[Fact]
	public Task FocusesAListItem() => Gui.WithFrame(frame => {
		ListView list = new(frame);
		list.InsertColumn(0, "Name");
		list.InsertItem(0, "One");
		list.InsertItem(1, "Two");
		list.FocusedItem = 1;
		Assert.Equal(1, list.FocusedItem);
	});
}
