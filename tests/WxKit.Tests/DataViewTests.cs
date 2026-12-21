using System.ComponentModel;
using System.Runtime.Versioning;

namespace WxKit.Tests;

public class DataViewTests {
	[Fact]
	public Task FillsAList() => Gui.WithFrame(frame => {
		DataViewListCtrl list = new(frame);
		list.AppendTextColumn("Task");
		list.AppendToggleColumn("Done");
		list.AppendItem(["Milk", false]);
		list.AppendItem(["Bread", true]);
		Assert.Equal(2, list.ItemCount);
		Assert.Equal("Bread", list.GetTextValue(1, 0));
		Assert.True(list.GetToggleValue(1, 1));
		list.SetValue("Eggs", 0, 0);
		list.SetToggleValue(true, 0, 1);
		Assert.Equal("Eggs", list.GetTextValue(0, 0));
		Assert.True(list.GetToggleValue(0, 1));
		DataViewItem second = list.RowToItem(1);
		Assert.True(second.IsOk);
		Assert.Equal(1, list.ItemToRow(second));
		list.DeleteItem(0);
		Assert.Equal(1, list.ItemCount);
	});

	[Fact]
	public Task ShowsEveryKindOfWholeNumber() => Gui.WithFrame(frame => {
		DataViewListCtrl list = new(frame);
		list.AppendTextColumn("Size");
		list.AppendItem([0]);
		// More than a 32-bit long, which wxWidgets' long is on Windows.
		list.SetValue(5_000_000_000L, 0, 0);
		Assert.Equal("5000000000", list.GetTextValue(0, 0));
		list.SetValue(ulong.MaxValue, 0, 0);
		Assert.Equal("18446744073709551615", list.GetTextValue(0, 0));
		list.SetValue((nint)(-7), 0, 0);
		Assert.Equal("-7", list.GetTextValue(0, 0));
		list.SetValue((nuint)8, 0, 0);
		Assert.Equal("8", list.GetTextValue(0, 0));
		list.SetValue(Huge.Top, 0, 0);
		Assert.Equal("9223372036854775808", list.GetTextValue(0, 0));
	});

	private enum Huge : ulong {
		Top = 1UL << 63,
	}

	[Fact]
	public Task GivesBackItsColumns() => Gui.WithFrame(frame => {
		DataViewListCtrl list = new(frame);
		DataViewColumn task = list.AppendTextColumn("Task", width: 120);
		DataViewColumn done = list.AppendToggleColumn("Done");
		Assert.NotNull(task);
		Assert.NotNull(done);
		Assert.Same(task, list.Columns[0]);
		Assert.Same(list, task.Owner);
		Assert.Equal("Task", task.Title);
		Assert.Equal(0, task.ModelColumn);
		Assert.Equal(1, done.ModelColumn);
		Assert.Equal(1, list.Columns.IndexOf(done));
		task.Title = "To do";
		task.Width = 150;
		task.IsSortable = true;
		Assert.Equal("To do", task.Title);
		// GTK gives the width a column is shown at, which is 0 until the control is on screen.
		if (!OperatingSystem.IsLinux()) Assert.Equal(150, task.Width);
		Assert.True(task.IsSortable);
		Assert.True(task.Flags.HasFlag(DataViewColumnFlags.Sortable));
	});

	[Fact]
	public Task ForgetsADeletedExpanderColumn() => Gui.WithFrame(frame => {
		Assert.SkipWhen(OperatingSystem.IsMacOS(), "AppKit doesn't remove the outline's column, which the expander column is.");
		DataViewCtrl view = new(frame);
		view.AppendTextColumn("Name", 0);
		DataViewColumn size = view.AppendTextColumn("Size", 1);
		view.ExpanderColumn = size;
		Assert.True(view.DeleteColumn(size));
		Assert.NotSame(size, view.ExpanderColumn);
		Assert.Single(view.Columns);
	});

	[Fact]
	public Task MarksItsColumnsDestroyed() => Gui.WithFrame(frame => {
		DataViewListCtrl list = new(frame);
		DataViewColumn task = list.AppendTextColumn("Task");
		DataViewColumn done = list.AppendToggleColumn("Done");
		DataViewColumn notes = list.AppendTextColumn("Notes");
		Assert.True(list.DeleteColumn(done));
		Assert.True(done.IsDisposed);
		Assert.Throws<ObjectDisposedException>(() => done.Title);
		Assert.Equal(2, list.Columns.Count);
		Assert.Same(notes, list.Columns[1]);
		DataViewListCtrl other = new(frame);
		DataViewColumn elsewhere = other.AppendTextColumn("Elsewhere");
		Assert.False(list.DeleteColumn(elsewhere));
		Assert.False(elsewhere.IsDisposed);
		Assert.True(list.ClearColumns());
		Assert.True(task.IsDisposed);
		Assert.True(notes.IsDisposed);
		Assert.Empty(list.Columns);
		other.Destroy();
		Assert.True(elsewhere.IsDisposed);
	});

	[Fact]
	public Task RefusesAValueItCannotPass() => Gui.WithFrame(frame => {
		DataViewListCtrl list = new(frame);
		list.AppendTextColumn("Task");
		Assert.Throws<ArgumentException>(() => list.AppendItem([new object()]));
		Assert.Equal(0, list.ItemCount);
	});

	[Fact]
	public unsafe Task RoundTripsValues() => Gui.Run(() => {
		using Bitmap bitmap = new(4, 4);
		using DataViewIconText iconText = new("Label");
		object?[] values = [null, "text", true, 42L, 2.5, bitmap, iconText];
		foreach (object? value in values) {
			using NativeVariant variant = new(value);
			object? back = NativeVariant.Get(variant.Handle);
			switch (value) {
				case Bitmap:
					Assert.Equal(new Size(4, 4), Assert.IsType<Bitmap>(back).Size);
					break;
				case DataViewIconText:
					Assert.Equal("Label", Assert.IsType<DataViewIconText>(back).Text);
					break;
				default:
					Assert.Equal(value, back);
					break;
			}
		}
		using NativeVariant number = new(7);
		Assert.Equal(7L, NativeVariant.Get(number.Handle));
	});

	[Fact]
	public Task ShowsAVirtualListModel() => Gui.WithFrame(frame => {
		DataViewCtrl view = new(frame);
		view.AppendTextColumn("Number", 0);
		view.AppendTextColumn("Square", 1);
		Squares model = new(1_000_000);
		view.Model = model;
		Assert.Same(model, view.Model);
		Assert.Equal(1_000_000, model.Count);
		DataViewItem item = model.GetItem(12345);
		Assert.Equal(12345, model.GetRow(item));
		model.NotifyRowValueChanged(12345, 1);
		model.Reset(10);
		Assert.Equal(10, model.Count);
	});

	private static List<string> Shown<T>(DataViewCtrl view, DataViewTreeModel<T> model, IEnumerable<T> items) where T : class => [.. items.OrderBy(item => view.GetItemRect(model.ItemOf(item)).Y).Select(static item => item.ToString() ?? "")];

	private static (DataViewCtrl View, DataViewColumn Column) SortableView(Frame frame, DataViewModel model) {
		DataViewCtrl view = new(frame);
		DataViewColumn column = view.AppendTextColumn("Name", 0, flags: DataViewColumnFlags.Resizable | DataViewColumnFlags.Sortable);
		view.Model = model;
		frame.Show();
		return (view, column);
	}

	[Fact]
	public Task SortsATreeModelAsItsCompareSays() => Gui.WithFrame(async frame => {
		List<string> names = ["Zebra", "", "apple", "Mango"];
		Names model = new(names, blanksLast: true);
		(DataViewCtrl view, DataViewColumn column) = SortableView(frame, model);
		column.SortDirection = ListSortDirection.Ascending;
		model.Resort();
		await Gui.WaitUntil(() => model.Compared > 0, Gui.Timeout);
		Assert.Equal(["apple", "Mango", "Zebra", ""], Shown(view, model, names));
		column.SortDirection = ListSortDirection.Descending;
		model.Resort();
		await Gui.WaitUntil(() => Shown(view, model, names)[0] == "Zebra", Gui.Timeout);
		Assert.Equal(["Zebra", "Mango", "apple", ""], Shown(view, model, names));
	});

	[Fact]
	public Task SortsATreeModelByItsTextByDefault() => Gui.WithFrame(async frame => {
		List<string> names = ["Zebra", "", "apple", "Mango"];
		Names model = new(names, blanksLast: false);
		(DataViewCtrl view, DataViewColumn column) = SortableView(frame, model);
		column.SortDirection = ListSortDirection.Ascending;
		model.Resort();
		await Gui.WaitUntil(() => model.Compared > 0, Gui.Timeout);
		Assert.Equal(["", "Mango", "Zebra", "apple"], Shown(view, model, names));
	});

	[Fact]
	public Task KeepsAVirtualListInTheModelsOrderWhenAColumnSortsIt() => Gui.WithFrame(async frame => {
		string[] rows = ["Zebra", "", "apple", "Mango"];
		Rows model = new(rows);
		(DataViewCtrl view, DataViewColumn column) = SortableView(frame, model);
		column.SortDirection = ListSortDirection.Descending;
		model.Resort();
		await Task.Delay(100);
		Assert.Same(column, view.SortingColumn);
		Assert.Equal([0, 1, 2, 3], Enumerable.Range(0, rows.Length).OrderBy(row => view.GetItemRect(model.GetItem(row)).Y));
	});

	[Fact]
	public Task ExpandsATreeModel() => Gui.WithFrame(frame => {
		DataViewCtrl view = new(frame);
		view.AppendTextColumn("Name", 0);
		Folder music = new("Music", [new Folder("Jazz", []), new Folder("Folk", [])]);
		List<Folder> top = [music, new Folder("Photos", [])];
		Folders model = new(top);
		view.Model = model;
		DataViewItem musicItem = model.ItemOf(music);
		Assert.Same(music, model.ObjectOf(musicItem));
		view.Expand(musicItem);
		Assert.True(view.IsExpanded(musicItem));
		Assert.Contains(music, model.Opened);
		Folder blues = new("Blues", []);
		music.Children.Add(blues);
		model.NotifyItemAdded(music, blues);
		model.NotifyItemChanged(blues);
		Assert.Same(music, model.ObjectOf(model.ItemOf(music)));
		Assert.Equal(DataViewItem.Root, model.ItemOf(null));
		DataViewItem bluesItem = model.ItemOf(blues);
		top.Remove(music);
		model.NotifyItemDeleted(null, music);
		Assert.Null(model.ObjectOf(musicItem));
		Assert.Null(model.ObjectOf(bluesItem));
	});

	[Fact]
	public Task KnowsACopiedItemByItsKey() => Gui.WithFrame(frame => {
		DataViewCtrl view = new(frame);
		view.AppendTextColumn("Name", 0);
		List<Track> tracks = [new Track(1, "Intro"), new Track(2, "Outro")];
		Tracks model = new(tracks);
		view.Model = model;
		DataViewItem first = model.ItemOf(tracks[0]);
		Track renamed = tracks[0] with { Name = "Overture" };
		tracks[0] = renamed;
		model.NotifyItemChanged(renamed);
		Assert.Equal(first, model.ItemOf(renamed));
		Assert.Same(renamed, model.ObjectOf(first));
		Assert.NotEqual(first, model.ItemOf(tracks[1]));
	});

	[Fact]
	public Task SelectsAModelsItem() => Gui.WithFrame(frame => {
		DataViewCtrl view = new(frame);
		view.AppendTextColumn("Name", 0);
		Folder photos = new("Photos", []);
		Folders model = new([new Folder("Music", []), photos]);
		view.Model = model;
		DataViewItem item = model.ItemOf(photos);
		view.Select(item);
		Assert.True(view.IsSelected(item));
		Assert.Equal(item, view.Selection);
	});

	[Fact]
	public Task KeepsItsModelAlive() => Gui.WithFrame(async frame => {
		DataViewCtrl view = new(frame);
		view.AppendTextColumn("Number", 0);
		view.Model = new Squares(5);
		for (int i = 0; i < 3; i++) {
			GC.Collect();
			GC.WaitForPendingFinalizers();
			await Task.Yield();
		}
		Squares model = Assert.IsType<Squares>(view.Model);
		Assert.Equal(5, model.Count);
	});

	[Fact]
	[SupportedOSPlatform("windows")]
	public Task DescribesItsRowsToScreenReaders() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "These read the rows through Microsoft Active Accessibility, which is Windows's.");
		DataViewCtrl view = new(frame);
		view.AppendTextColumn("Number", 0);
		view.AppendTextColumn("Square", 1);
		view.Model = new Squares(3);
		IAccessible msaa = Msaa.Of(view);
		Assert.Equal(3, msaa.GetChildCount());
		Assert.Equal("2", msaa.GetName(3));
		Assert.Equal("Square: 4", msaa.GetDescription(3));
	});

	[Fact]
	[SupportedOSPlatform("windows")]
	public Task ReportsAnExceptionInAModel() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "These read the rows through Microsoft Active Accessibility, which is Windows's.");
		DataViewCtrl view = new(frame);
		view.AppendTextColumn("Number", 0);
		view.Model = new Throwing();
		_ = Msaa.Of(view).GetName(1);
		Assert.IsType<InvalidOperationException>(Assert.Single(Gui.TakeUnhandled()));
	});

	[Fact]
	public Task AsksAVirtualListForEachCellsStyle() => Gui.WithFrame(async frame => {
		StyledRows model = new(3);
		DataViewCtrl view = new(frame, size: new Size(300, 200));
		view.AppendTextColumn("Name", 0);
		view.AppendTextColumn("Size", 1);
		view.Model = model;
		frame.Show();
		view.Refresh();
		view.Update();
		await Gui.WaitUntil(() => model.Asked.Count >= 6);
		Assert.Superset(new HashSet<(int, int)> { (0, 0), (0, 1), (1, 0), (1, 1), (2, 0), (2, 1) }, model.Asked);
	});

	[Fact]
	public Task AsksATreeModelForEachCellsStyle() => Gui.WithFrame(async frame => {
		StyledNames model = new(["Zebra", "apple", "Mango"]);
		DataViewCtrl view = new(frame, size: new Size(300, 200));
		view.AppendTextColumn("Name", 0);
		view.AppendTextColumn("Length", 1);
		view.Model = model;
		frame.Show();
		view.Refresh();
		view.Update();
		await Gui.WaitUntil(() => model.Asked.Count >= 6);
		Assert.Superset(new HashSet<(string, int)> { ("Zebra", 0), ("Zebra", 1), ("apple", 0), ("apple", 1), ("Mango", 0), ("Mango", 1) }, model.Asked);
	});

	[Fact]
	public Task ReportsAnExceptionInGetCellStyle() => Gui.WithFrame(async frame => {
		StyledRows model = new(1) { Throws = true };
		DataViewCtrl view = new(frame, size: new Size(300, 200));
		view.AppendTextColumn("Name", 0);
		view.Model = model;
		frame.Show();
		view.Refresh();
		view.Update();
		await Gui.WaitUntil(() => model.Asked.Count > 0);
		Exception[] reported = Gui.TakeUnhandled();
		Assert.NotEmpty(reported);
		Assert.All(reported, static error => Assert.IsType<InvalidOperationException>(error));
	});

	private static readonly DataViewCellStyle Highlighted = new() { ForegroundColor = new Color(200, 0, 0), BackgroundColor = new Color(255, 255, 160), IsBold = true, IsItalic = true, IsStrikethrough = true };

	private sealed class StyledRows(int count) : DataViewVirtualListModel(count) {
		public HashSet<(int Row, int Column)> Asked { get; } = [];

		public bool Throws { get; init; }

		protected override object? GetValue(int row, int column) => $"{row}:{column}";

		protected override DataViewCellStyle? GetCellStyle(int row, int column) {
			Asked.Add((row, column));
			if (Throws) throw new InvalidOperationException("No style.");
			return row == 1 ? Highlighted : null;
		}
	}

	private sealed class StyledNames(List<string> names) : DataViewTreeModel<string> {
		public HashSet<(string Item, int Column)> Asked { get; } = [];

		protected override object? GetValue(string item, int column) => column == 0 ? item : item.Length.ToString(System.Globalization.CultureInfo.InvariantCulture);

		protected override string? GetParent(string item) => null;

		protected override bool IsContainer(string item) => false;

		protected override IEnumerable<string> GetChildren(string? item) => item is null ? names : [];

		protected override DataViewCellStyle? GetCellStyle(string item, int column) {
			Asked.Add((item, column));
			return item == "apple" ? Highlighted with { IsStrikethrough = false } : null;
		}
	}

	private sealed class Throwing : DataViewVirtualListModel {
		public Throwing() : base(1) {
		}

		protected override object? GetValue(int row, int column) => throw new InvalidOperationException("No value.");
	}

	private sealed class Squares : DataViewVirtualListModel {
		public Squares(int count) : base(count) {
		}

		protected override object? GetValue(int row, int column) => column == 0 ? row.ToString(System.Globalization.CultureInfo.InvariantCulture) : (row * (long)row).ToString(System.Globalization.CultureInfo.InvariantCulture);
	}

	private sealed class Rows(string[] rows) : DataViewVirtualListModel(rows.Length) {
		protected override object? GetValue(int row, int column) => rows[row];
	}

	private sealed class Names(List<string> names, bool blanksLast) : DataViewTreeModel<string> {
		public int Compared { get; private set; }

		protected override object? GetValue(string item, int column) => item;

		protected override string? GetParent(string item) => null;

		protected override bool IsContainer(string item) => false;

		protected override IEnumerable<string> GetChildren(string? item) => item is null ? names : [];

		protected override int Compare(string item1, string item2, int column, bool ascending) {
			Compared++;
			if (!blanksLast) return base.Compare(item1, item2, column, ascending);
			if ((item1.Length == 0) != (item2.Length == 0)) return item1.Length == 0 ? 1 : -1;
			int order = StringComparer.OrdinalIgnoreCase.Compare(item1, item2);
			return ascending ? order : -order;
		}
	}

	private sealed record Folder(string Name, List<Folder> Children);

	private sealed record Track(int Id, string Name);

	private sealed class Tracks(List<Track> tracks) : DataViewTreeModel<Track>(EqualityComparer<Track>.Create((a, b) => a?.Id == b?.Id, track => track.Id)) {
		protected override object? GetValue(Track item, int column) => item.Name;

		protected override Track? GetParent(Track item) => null;

		protected override bool IsContainer(Track item) => false;

		protected override IEnumerable<Track> GetChildren(Track? item) => item is null ? tracks : [];
	}

	private sealed class Folders : DataViewTreeModel<Folder> {
		private readonly List<Folder> _top;

		public Folders(List<Folder> top) => _top = top;

		public List<Folder> Opened { get; } = [];

		protected override object? GetValue(Folder item, int column) => item.Name;

		protected override Folder? GetParent(Folder item) => Find(_top, null, item);

		protected override bool IsContainer(Folder item) => item.Children.Count > 0 || item.Name == "Music";

		protected override IEnumerable<Folder> GetChildren(Folder? item) {
			if (item is null) return _top;
			Opened.Add(item);
			return item.Children;
		}

		private static Folder? Find(List<Folder> folders, Folder? parent, Folder item) {
			foreach (Folder folder in folders) {
				if (ReferenceEquals(folder, item)) return parent;
				if (Find(folder.Children, folder, item) is Folder found) return found;
			}
			return null;
		}
	}
}
