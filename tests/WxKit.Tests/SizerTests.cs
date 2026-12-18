namespace WxKit.Tests;

public class SizerTests {
	[Fact]
	public Task GivesASizerToItsWindow() => Gui.WithFrame(frame => {
		Panel panel = new(frame);
		BoxSizer sizer = new(Orientation.Vertical);
		sizer.Add(new Button(panel, "&One"), new SizerFlags(1).Expand().Border());
		sizer.AddSpacer(5);
		sizer.AddStretchSpacer();
		panel.Sizer = sizer;
		Assert.Same(sizer, panel.Sizer);
		panel.Layout();
	});

	[Fact]
	public Task RefusesASecondOwner() => Gui.WithFrame(frame => {
		Panel panel = new(frame);
		BoxSizer sizer = new(Orientation.Vertical);
		panel.Sizer = sizer;
		Assert.Throws<InvalidOperationException>(() => frame.Sizer = sizer);
		BoxSizer outer = new(Orientation.Vertical);
		Assert.Throws<InvalidOperationException>(() => outer.Add(sizer));
		Assert.Throws<ArgumentException>(() => outer.Add(outer));
	});

	[Fact]
	public Task DestroysTheSizerItReplaces() => Gui.WithFrame(frame => {
		BoxSizer first = new(Orientation.Vertical);
		BoxSizer second = new(Orientation.Horizontal);
		frame.Sizer = first;
		frame.Sizer = second;
		Assert.True(first.IsDisposed);
		Assert.False(second.IsDisposed);
		frame.Sizer = null;
		Assert.True(second.IsDisposed);
		Assert.Throws<ObjectDisposedException>(() => second.AddSpacer(1));
	});

	[Fact]
	public Task DestroysNestedSizersWithTheirWindow() => Gui.Run(async () => {
		Frame frame = new(null, "Sizers");
		BoxSizer outer = new(Orientation.Vertical);
		BoxSizer inner = new(Orientation.Horizontal);
		inner.Add(new Button(frame, "&Go"));
		outer.Add(inner, SizerFlags.Default.Right());
		frame.Sizer = outer;
		frame.Destroy();
		await Gui.WaitUntil(() => frame.IsDisposed);
		Assert.True(outer.IsDisposed);
		Assert.True(inner.IsDisposed);
	});

	[Fact]
	public Task FreesASizerNothingOwns() => Gui.Run(async () => {
		Abandon();
		GC.Collect();
		GC.WaitForPendingFinalizers();
		// The finalizer posts the free to the GUI thread, which runs it once this yields.
		await Task.Delay(20);
		static void Abandon() => _ = new BoxSizer(Orientation.Vertical);
	});

	[Fact]
	public Task HidesAndShowsAWindowAndMovesTheItemsAfterIt() => Gui.WithFrame(frame => {
		(Panel panel, BoxSizer sizer, _, Button second, _, Button left, Button third) = MakeRows(frame);
		int secondTop = second.Rect.Y;
		int rowTop = left.Rect.Y;
		Assert.True(sizer.IsShown(second));
		Assert.True(sizer.Hide(second));
		panel.Layout();
		Assert.False(second.IsShown);
		Assert.False(sizer.IsShown(second));
		Assert.False(sizer.IsShown(1));
		Assert.Equal(secondTop, left.Rect.Y);
		Assert.True(sizer.Show(second));
		panel.Layout();
		Assert.True(second.IsShown);
		Assert.True(sizer.IsShown(1));
		Assert.Equal(rowTop, left.Rect.Y);
		sizer.Hide(1);
		panel.Layout();
		Assert.False(second.IsShown);
		Assert.Equal(secondTop, left.Rect.Y);
		sizer.Show(1);
		panel.Layout();
		Assert.True(second.IsShown);
		Assert.Equal(rowTop, left.Rect.Y);
		Assert.True(third.IsShown);
	});

	[Fact]
	public Task HidesAndShowsASizerWithItsItems() => Gui.WithFrame(frame => {
		(Panel panel, BoxSizer sizer, _, Button second, BoxSizer row, Button left, Button third) = MakeRows(frame);
		int rowTop = left.Rect.Y;
		int lastTop = third.Rect.Y;
		Assert.True(sizer.Hide(row));
		panel.Layout();
		Assert.False(sizer.IsShown(row));
		Assert.False(sizer.IsShown(2));
		Assert.False(left.IsShown);
		Assert.Equal(rowTop, third.Rect.Y);
		Assert.True(sizer.Show(row));
		panel.Layout();
		Assert.True(sizer.IsShown(row));
		Assert.True(left.IsShown);
		Assert.Equal(lastTop, third.Rect.Y);
		Assert.True(second.IsShown);
	});

	[Fact]
	public Task HidesASizersSpacersWithIt() => Gui.WithFrame(frame => {
		Panel panel = new(frame);
		panel.Rect = new Rect(0, 0, 400, 400);
		BoxSizer sizer = new(Orientation.Vertical);
		BoxSizer optional = new(Orientation.Vertical);
		optional.AddSpacer(20);
		Button field = new(panel, "Replace");
		optional.Add(field);
		Button last = new(panel, "Last");
		sizer.Add(new Button(panel, "First"));
		sizer.Add(optional);
		sizer.Add(last);
		panel.Sizer = sizer;
		panel.Layout();
		int shown = last.Rect.Y;
		Assert.True(sizer.Hide(field, recursive: true));
		panel.Layout();
		int fieldHidden = last.Rect.Y;
		Assert.True(fieldHidden < shown);
		Assert.True(sizer.IsShown(optional));
		Assert.True(sizer.Show(field, recursive: true));
		Assert.True(sizer.Hide(optional));
		panel.Layout();
		Assert.False(field.IsShown);
		Assert.False(sizer.IsShown(optional));
		Assert.False(optional.IsShown(0));
		Assert.Equal(fieldHidden - 20, last.Rect.Y);
		Assert.True(sizer.Show(optional));
		optional.Hide(0);
		panel.Layout();
		Assert.True(field.IsShown);
		Assert.Equal(shown - 20, last.Rect.Y);
		optional.Show(0);
		panel.Layout();
		Assert.Equal(shown, last.Rect.Y);
	});

	[Fact]
	public Task FindsAWindowInsideASizerOnlyWhenAskedTo() => Gui.WithFrame(frame => {
		(_, BoxSizer sizer, _, _, BoxSizer row, Button left, _) = MakeRows(frame);
		Assert.False(sizer.Hide(left));
		Assert.True(left.IsShown);
		Assert.True(sizer.Hide(left, recursive: true));
		Assert.False(left.IsShown);
		Assert.False(row.IsShown(left));
		BoxSizer inner = new(Orientation.Vertical);
		row.Add(inner);
		Assert.False(sizer.Show(inner));
		Assert.True(sizer.Show(inner, recursive: true));
	});

	[Fact]
	public Task RefusesItemsThatAreNotTheSizers() => Gui.WithFrame(frame => {
		(Panel panel, BoxSizer sizer, _, _, _, Button left, _) = MakeRows(frame);
		Button outside = new(panel, "Outside");
		Assert.Equal(4, sizer.ItemCount);
		Assert.Throws<ArgumentException>(() => sizer.IsShown(outside));
		Assert.Throws<ArgumentException>(() => sizer.IsShown(left));
		Assert.Throws<ArgumentException>(() => sizer.IsShown(new BoxSizer(Orientation.Vertical)));
		Assert.False(sizer.Show(outside));
		Assert.False(sizer.Detach(outside));
		Assert.False(sizer.Detach(left));
		Assert.False(sizer.Detach(new BoxSizer(Orientation.Vertical)));
		Assert.False(sizer.Remove(new BoxSizer(Orientation.Vertical)));
		foreach (int index in (int[])[-1, 4]) {
			Assert.Throws<ArgumentOutOfRangeException>(() => sizer.Show(index));
			Assert.Throws<ArgumentOutOfRangeException>(() => sizer.Hide(index));
			Assert.Throws<ArgumentOutOfRangeException>(() => sizer.IsShown(index));
			Assert.Throws<ArgumentOutOfRangeException>(() => sizer.Detach(index));
			Assert.Throws<ArgumentOutOfRangeException>(() => sizer.Remove(index));
		}
		Assert.Throws<InvalidOperationException>(() => sizer.Add(left));
		BoxSizer first = new(Orientation.Vertical);
		BoxSizer second = new(Orientation.Vertical);
		first.Add(second);
		Assert.Throws<ArgumentException>(() => second.Add(first));
		Assert.Empty(Gui.TakeAssertions());
	});

	[Fact]
	public Task DetachesAWindowThatKeepsWorkingAndCanBeAddedAgain() => Gui.WithFrame(frame => {
		(Panel panel, BoxSizer sizer, _, Button second, BoxSizer row, Button left, Button third) = MakeRows(frame);
		int secondTop = second.Rect.Y;
		Assert.True(sizer.Detach(second));
		Assert.Equal(3, sizer.ItemCount);
		Assert.False(sizer.Detach(second));
		Assert.False(second.IsDisposed);
		Assert.Same(panel, second.Parent);
		second.Label = "Still here";
		Assert.Equal("Still here", second.Label);
		panel.Layout();
		Assert.Equal(secondTop, left.Rect.Y);
		row.Add(second);
		Assert.Equal(3, row.ItemCount);
		Assert.True(row.IsShown(second));
		Assert.True(row.Detach(second));
		sizer.Add(second);
		Assert.True(sizer.IsShown(second));
		sizer.Detach(0);
		Assert.Equal(3, sizer.ItemCount);
		Assert.True(sizer.Detach(third));
		sizer.Add(third);
		panel.Layout();
		Assert.Empty(Gui.TakeAssertions());
	});

	[Fact]
	public Task DetachesASizerThatThenBelongsToNoOne() => Gui.WithFrame(frame => {
		(Panel panel, BoxSizer sizer, _, _, BoxSizer row, Button left, _) = MakeRows(frame);
		Assert.True(sizer.Detach(row));
		Assert.False(sizer.Detach(row));
		Assert.False(row.IsDisposed);
		Assert.Equal(2, row.ItemCount);
		Assert.True(row.IsShown(left));
		sizer.Add(row);
		Assert.True(sizer.IsShown(row));
		Assert.Throws<InvalidOperationException>(() => new BoxSizer(Orientation.Vertical).Add(row));
		sizer.Detach(sizer.ItemCount - 1);
		BoxSizer other = new(Orientation.Vertical);
		other.Add(row);
		panel.Sizer = other;
		Assert.True(sizer.IsDisposed);
		Assert.False(row.IsDisposed);
		panel.Layout();
		Assert.Empty(Gui.TakeAssertions());
	});

	[Fact]
	public Task RemovesAndDestroysASizerButNotItsWindows() => Gui.WithFrame(frame => {
		(Panel panel, BoxSizer sizer, _, _, BoxSizer row, Button left, _) = MakeRows(frame);
		BoxSizer inner = new(Orientation.Vertical);
		row.Add(inner);
		Assert.True(sizer.Remove(row));
		Assert.True(row.IsDisposed);
		Assert.True(inner.IsDisposed);
		Assert.Throws<ObjectDisposedException>(() => row.AddSpacer(1));
		Assert.Throws<ObjectDisposedException>(() => sizer.Remove(row));
		Assert.Equal(3, sizer.ItemCount);
		Assert.False(left.IsDisposed);
		sizer.Add(left);
		Assert.True(sizer.IsShown(left));
		BoxSizer last = new(Orientation.Horizontal);
		sizer.Add(last);
		sizer.Remove(sizer.ItemCount - 1);
		Assert.True(last.IsDisposed);
		sizer.AddSpacer(5);
		sizer.Remove(sizer.ItemCount - 1);
		sizer.Remove(sizer.ItemCount - 1);
		Assert.False(left.IsDisposed);
		sizer.Add(left);
		panel.Layout();
		Assert.Empty(Gui.TakeAssertions());
	});

	[Fact]
	public Task ReplacesAWindowOrASizer() => Gui.WithFrame(frame => {
		(Panel panel, BoxSizer sizer, _, Button second, BoxSizer row, Button left, _) = MakeRows(frame);
		Button replacement = new(panel, "Replacement");
		Assert.True(sizer.Replace(second, replacement));
		Assert.True(sizer.IsShown(replacement));
		Assert.Throws<ArgumentException>(() => sizer.IsShown(second));
		Assert.False(sizer.Replace(second, new Button(panel, "Unused")));
		Assert.Throws<InvalidOperationException>(() => sizer.Replace(replacement, left));
		row.Add(second);
		BoxSizer inner = new(Orientation.Vertical);
		row.Add(inner);
		BoxSizer deeper = new(Orientation.Vertical);
		Assert.False(sizer.Replace(inner, deeper));
		Assert.False(deeper.IsDisposed);
		Assert.True(sizer.Replace(inner, deeper, recursive: true));
		Assert.True(inner.IsDisposed);
		Assert.True(row.Show(deeper));
		Assert.Throws<InvalidOperationException>(() => new BoxSizer(Orientation.Vertical).Add(deeper));
		BoxSizer newRow = new(Orientation.Horizontal);
		Assert.Throws<InvalidOperationException>(() => sizer.Replace(row, deeper));
		Assert.Throws<ArgumentException>(() => row.Replace(deeper, sizer, recursive: true));
		Assert.True(sizer.Replace(row, newRow));
		Assert.True(row.IsDisposed);
		Assert.True(deeper.IsDisposed);
		Assert.False(second.IsDisposed);
		// An empty sizer is hidden, since none of its items is shown.
		Assert.False(sizer.IsShown(newRow));
		newRow.Add(second);
		Assert.True(sizer.IsShown(newRow));
		panel.Layout();
		Assert.Empty(Gui.TakeAssertions());
	});

	[Fact]
	public Task ClearsItemsAndDestroysWindowsOnlyWhenAskedTo() => Gui.WithFrame(async frame => {
		(Panel panel, BoxSizer sizer, Button first, Button second, BoxSizer row, Button left, Button third) = MakeRows(frame);
		sizer.Clear();
		Assert.Equal(0, sizer.ItemCount);
		Assert.True(row.IsDisposed);
		Assert.False(first.IsDisposed);
		Assert.False(left.IsDisposed);
		BoxSizer kept = new(Orientation.Horizontal);
		kept.Add(left);
		sizer.Add(first);
		sizer.Add(kept);
		sizer.Clear(destroyWindows: true);
		Assert.True(kept.IsDisposed);
		await Gui.WaitUntil(() => first.IsDisposed && left.IsDisposed);
		Assert.False(second.IsDisposed);
		Assert.False(third.IsDisposed);
		sizer.Add(second);
		panel.Layout();
		Assert.Empty(Gui.TakeAssertions());
	});

	// A panel laid out by a column of a button, a second one, a row of two more, and a third, each
	// button with the same border, so an item hidden or taken out leaves the next where it was.
	private static (Panel Panel, BoxSizer Sizer, Button First, Button Second, BoxSizer Row, Button Left, Button Third) MakeRows(Frame frame) {
		Panel panel = new(frame);
		panel.Rect = new Rect(0, 0, 400, 400);
		BoxSizer sizer = new(Orientation.Vertical);
		Button first = new(panel, "First");
		Button second = new(panel, "Second");
		BoxSizer row = new(Orientation.Horizontal);
		Button left = new(panel, "Left");
		row.Add(left, SizerFlags.Default.Border());
		row.Add(new Button(panel, "Right"), SizerFlags.Default.Border());
		Button third = new(panel, "Third");
		sizer.Add(first, SizerFlags.Default.Border());
		sizer.Add(second, SizerFlags.Default.Border());
		sizer.Add(row);
		sizer.Add(third, SizerFlags.Default.Border());
		panel.Sizer = sizer;
		panel.Layout();
		return (panel, sizer, first, second, row, left, third);
	}

	[Fact]
	public void BuildsFlagsWithoutChangingTheOriginal() {
		SizerFlags plain = SizerFlags.Default;
		SizerFlags expanded = plain.Expand().Border(Direction.Left, 4).Proportion(2);
		Assert.Equal(0, plain.FlagsValue);
		Assert.Equal(0x2000 | (int)Direction.Left, expanded.FlagsValue);
		Assert.Equal(4, expanded.BorderValue);
		Assert.Equal(2, expanded.ProportionValue);
		Assert.Equal(-1, plain.Border().BorderValue);
		Assert.Equal(0x0900, plain.Right().Center().FlagsValue);
		Assert.Throws<ArgumentOutOfRangeException>(() => plain.Border(Direction.All, -1));
	}
}
