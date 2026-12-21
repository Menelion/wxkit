namespace WxKit.Tests;

public class GridBagSizerTests {
	[Fact]
	public Task PlacesItemsInCells() => Gui.WithFrame(frame => {
		Panel panel = new(frame);
		GridBagSizer grid = new(new Size(5, 5));
		StaticText label = new(panel, "&Name:");
		TextCtrl name = new(panel);
		Button ok = new(panel, "OK");
		grid.Add(label, new GridPosition(0, 0));
		grid.Add(name, new GridPosition(0, 1), flags: SizerFlags.Default.Expand());
		grid.Add(ok, new GridPosition(1, 0), new GridSpan(1, 2));
		Assert.Equal(new GridPosition(0, 1), grid.GetItemPosition(name));
		Assert.Equal(new GridSpan(1, 2), grid.GetItemSpan(ok));
		Assert.True(grid.CheckForIntersection(new GridPosition(1, 1), GridSpan.Default));
		grid.AddSpacer(new Size(10, 10), new GridPosition(2, 0));
		panel.Sizer = grid;
		panel.Layout();
	});

	[Fact]
	public Task RefusesATakenCellAndKeepsTheSizer() => Gui.WithFrame(frame => {
		Panel panel = new(frame);
		GridBagSizer grid = new();
		grid.Add(new StaticText(panel, "Taken"), new GridPosition(0, 0));
		BoxSizer row = new(Orientation.Horizontal);
		Assert.Throws<InvalidOperationException>(() => grid.Add(row, new GridPosition(0, 0)));
		Assert.False(row.IsDisposed);
		grid.Add(row, new GridPosition(1, 0));
		Assert.Throws<InvalidOperationException>(() => grid.Add(row, new GridPosition(2, 0)));
		panel.Sizer = grid;
	});

	[Fact]
	public Task MovesAnItemToAFreeCell() => Gui.WithFrame(frame => {
		Panel panel = new(frame);
		GridBagSizer grid = new();
		Button first = new(panel, "First");
		Button second = new(panel, "Second");
		grid.Add(first, new GridPosition(0, 0));
		grid.Add(second, new GridPosition(1, 1));
		Assert.Throws<InvalidOperationException>(() => grid.SetItemPosition(first, new GridPosition(1, 1)));
		Assert.Throws<InvalidOperationException>(() => grid.SetItemSpan(0, new GridSpan(2, 2)));
		grid.SetItemSpan(first, new GridSpan(1, 2));
		grid.SetItemPosition(first, new GridPosition(0, 1));
		Assert.Equal(new GridPosition(0, 1), grid.GetItemPosition(first));
		Assert.Equal(new GridSpan(1, 2), grid.GetItemSpan(0));
		panel.Sizer = grid;
	});

	[Fact]
	public Task WrapsItems() => Gui.WithFrame(frame => {
		Panel panel = new(frame);
		WrapSizer wrap = new(flags: WrapSizerFlags.ExtendLastOnEachLine);
		for (int index = 0; index < 8; index++) wrap.Add(new Button(panel, $"Tag {index}"));
		panel.Sizer = wrap;
		panel.Layout();
	});
}
