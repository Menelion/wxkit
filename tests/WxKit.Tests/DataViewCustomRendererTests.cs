using System.Runtime.Versioning;

namespace WxKit.Tests;

public class DataViewCustomRendererTests {
	[Fact]
	public Task DrawsEachCellWithItsValue() => Gui.WithFrame(async frame => {
		Stars stars = new();
		DataViewCtrl view = new(frame, size: new Size(300, 200));
		view.AppendTextColumn("Name", 0);
		Assert.NotNull(view.AppendColumn("Rating", stars, 1, width: 120));
		Assert.True(stars.IsInColumn);
		view.Model = new Ratings();
		frame.Show();
		view.Refresh();
		view.Update();
		await Gui.WaitUntil(() => stars.Drawn.Count >= 3);
		Assert.Superset(new HashSet<object> { 1L, 3L, 5L }, stars.Drawn.OfType<object>().ToHashSet());
		Assert.True(stars.Measured > 0);
	});

	[Fact]
	public Task PrependsAColumn() => Gui.WithFrame(frame => {
		DataViewCtrl view = new(frame);
		view.AppendTextColumn("Name", 0);
		DataViewColumn? column = view.PrependColumn("Rating", new Stars(), 1);
		Assert.NotNull(column);
		Assert.Equal(0, view.GetColumnPosition(column));
	});

	[Fact]
	public Task LetsTheRendererGoWithItsColumn() => Gui.WithFrame(frame => {
		Stars stars = new();
		DataViewCtrl view = new(frame);
		// AppKit doesn't remove the first column, its outline's.
		view.AppendTextColumn("Name", 0);
		DataViewColumn column = view.AppendColumn("Rating", stars, 1)!;
		Assert.Throws<InvalidOperationException>(() => view.AppendColumn("Again", stars, 1));
		Assert.True(view.DeleteColumn(column));
		Assert.False(stars.IsInColumn);
		Assert.NotNull(view.AppendColumn("Again", stars, 1));
		Assert.True(stars.IsInColumn);
	});

	[Fact]
	public Task RefusesANegativeModelColumn() => Gui.WithFrame(frame => {
		DataViewCtrl view = new(frame);
		Stars stars = new();
		Assert.Throws<ArgumentOutOfRangeException>(() => view.AppendColumn("Rating", stars, -1));
		Assert.False(stars.IsInColumn);
	});

	[Fact]
	[SupportedOSPlatform("windows")]
	public Task DescribesItsCellsToScreenReaders() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "These read the rows through Microsoft Active Accessibility, which is Windows's.");
		DataViewCtrl view = new(frame);
		view.AppendTextColumn("Name", 0);
		view.AppendColumn("Rating", new Stars(), 1);
		view.Model = new Ratings();
		IAccessible msaa = Msaa.Of(view);
		Assert.Equal("Rating: 3 stars", msaa.GetDescription(2));
	});

	[Fact]
	public Task DescribesItsCellsToVoiceOver() => Gui.WithFrame(async frame => {
		Assert.SkipUnless(OperatingSystem.IsMacOS(), "This reads the cell as VoiceOver does, which is macOS's.");
		Stars stars = new();
		DataViewCtrl view = new(frame, size: new Size(300, 200));
		view.AppendTextColumn("Name", 0);
		view.AppendColumn("Rating", stars, 1);
		view.Model = new Ratings();
		frame.Show();
		await Gui.WaitUntil(() => stars.Drawn.Count > 0);
		Assert.Equal("3 stars", Cocoa.CellDescriptionOf(view.NativeHandle, 1, 1));
	});

	[Fact]
	public Task EditsACellWithTheRenderersEditor() => Gui.WithFrame(async frame => {
		Assert.SkipWhen(OperatingSystem.IsMacOS(), "wxOSX edits only its own renderers' cells.");
		Stars stars = new();
		Ratings model = new();
		DataViewCtrl view = new(frame, size: new Size(300, 200));
		view.AppendTextColumn("Name", 0);
		DataViewColumn column = view.AppendColumn("Rating", stars, 1, DataViewCellMode.Editable, width: 120)!;
		view.Model = model;
		frame.Show();
		await Gui.WaitUntil(() => stars.Drawn.Count > 0);
		view.EditItem(model.ItemOf(1), column);
		await Gui.WaitUntil(() => stars.Editor is not null);
		Assert.Equal(3L, stars.EditedValue);
		Assert.Equal("3", stars.Editor!.Value);
	});

	private sealed class Stars : DataViewCustomRenderer {
		public List<object?> Drawn { get; } = [];

		public int Measured { get; private set; }

		public TextCtrl? Editor { get; private set; }

		public object? EditedValue { get; private set; }

		protected override void Render(DC dc, Rect cell, DataViewCellRenderState state) {
			Drawn.Add(Value);
			RenderText(dc, new string('*', Convert.ToInt32(Value, System.Globalization.CultureInfo.InvariantCulture)), cell, state);
		}

		protected override Size GetSize() {
			Measured++;
			return new Size(80, 20);
		}

		protected override string GetAccessibleDescription() => $"{Value} stars";

		protected override bool HasEditor => true;

		protected override Control? CreateEditor(Window parent, Rect cell, object? value) {
			EditedValue = value;
			Editor = new TextCtrl(parent, value: Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? "", position: cell.Position, size: cell.Size, style: TextCtrlStyle.ProcessEnter);
			return Editor;
		}

		protected override bool TryGetEditorValue(Control editor, out object? value) {
			bool parsed = long.TryParse(((TextCtrl)editor).Value, out long stars);
			value = stars;
			return parsed;
		}
	}

	private sealed class Ratings : DataViewTreeModel<string> {
		private readonly Dictionary<string, long> _ratings = new() { ["Tea"] = 1, ["Coffee"] = 3, ["Cocoa"] = 5 };

		public DataViewItem ItemOf(int row) => ItemOf(_ratings.Keys.ElementAt(row));

		protected override object? GetValue(string item, int column) => column == 0 ? item : _ratings[item];

		protected override bool SetValue(object? value, string item, int column) {
			if (column != 1 || value is not long rating) return false;
			_ratings[item] = rating;
			return true;
		}

		protected override string? GetParent(string item) => null;

		protected override bool IsContainer(string item) => false;

		protected override IEnumerable<string> GetChildren(string? item) => item is null ? _ratings.Keys : [];
	}
}
