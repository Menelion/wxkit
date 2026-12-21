namespace WxKit.Tests;

public class ControlTests {
	[Fact]
	public Task FillsAChoiceFromAList() => Gui.WithFrame(frame => {
		Choice choice = new(frame, ["Red", "Green", "Blue"]);
		Assert.Equal(3, choice.Items.Count);
		choice.SelectedIndex = 1;
		Assert.Equal(1, choice.SelectedIndex);
		Assert.Equal("Green", choice.Items[1]);
		Assert.Equal(3, choice.Append("Cyan"));
		Assert.Equal(["Red", "Green", "Blue", "Cyan"], choice.Items);
	});

	[Fact]
	public Task ReplacesAListBoxesItems() => Gui.WithFrame(frame => {
		ListBox list = new(frame);
		list.Set(["One", "Two"]);
		Assert.Equal(2, list.Items.Count);
		list.Append(["Three", "Four"]);
		Assert.Equal("Four", list.Items[3]);
	});

	[Fact]
	public Task ChangesItemsThroughTheirList() => Gui.WithFrame(frame => {
		IItemContainer[] containers = [new ListBox(frame), new Choice(frame), new ComboBox(frame)];
		foreach (IItemContainer container in containers) {
			IList<string> items = container.Items;
			items.Add("One");
			items.Add("Three");
			items.Insert(1, "Two");
			items[0] = "Zero";
			Assert.Equal(["Zero", "Two", "Three"], items);
			Assert.Equal(2, items.IndexOf("Three"));
			Assert.Equal(-1, items.IndexOf("three"));
			Assert.True(items.Remove("Two"));
			Assert.False(items.Remove("Two"));
			Assert.Throws<ArgumentOutOfRangeException>(() => items[2]);
			Assert.Throws<ArgumentOutOfRangeException>(() => items.RemoveAt(-1));
			items.Clear();
			Assert.Empty(items);
		}
		ComboBox combo = new(frame, "Typed", ["One"]);
		combo.Items.Clear();
		Assert.Equal("Typed", combo.Value);
		ListBox sorted = new(frame, ["b", "a"], style: ListBoxStyle.Sort);
		sorted.Items.Add("c");
		Assert.Equal(["a", "b", "c"], sorted.Items);
		Assert.Throws<InvalidOperationException>(() => sorted.Items.Insert(0, "d"));
		RadioBox radio = new(frame, "Size", ["Small", "Large"]);
		radio.SetString(1, "Big");
		Assert.Equal(["Small", "Big"], radio.Items);
	});

	[Fact]
	public Task RoundTripsTextOutsideTheBasicPlane() => Gui.WithFrame(frame => {
		foreach (string text in new[] { "", "plain", "caf\u00e9", "\U0001F600", "a\U0001F600b\U0010FFFFc\uFFFF" }) {
			frame.Name = text;
			Assert.Equal(text, frame.Name);
		}
	});

	[Fact]
	public Task RoundTripsValues() => Gui.WithFrame(frame => {
		CheckBox check = new(frame, "&Check");
		check.IsChecked = true;
		Assert.True(check.IsChecked);
		SpinCtrl spin = new(frame, max: 50);
		spin.Value = 42;
		Assert.Equal(42, spin.Value);
		Slider slider = new(frame, 10, 0, 100);
		Assert.Equal(10, slider.Value);
		Gauge gauge = new(frame, 200);
		gauge.Value = 150;
		Assert.Equal(150, gauge.Value);
		Assert.Equal(200, gauge.Range);
	});

	[Fact]
	public Task SetsASpinControlsValueAndRange() => Gui.WithFrame(frame => {
		SpinCtrl spin = new(frame, 7, min: 5, max: 10);
		Assert.Equal((7, 5, 10), (spin.Value, spin.Min, spin.Max));
		spin.Max = 20;
		spin.Min = 1;
		Assert.Equal((1, 20), (spin.Min, spin.Max));
		spin.TextValue = "12";
		Assert.Equal(12, spin.Value);
		SpinCtrlDouble real = new(frame, 2.5, min: 0, max: 5, increment: 0.5);
		Assert.Equal((2.5, 0.5), (real.Value, real.Increment));
		real.Max = 10;
		Assert.Equal(10, real.Max);
		SpinButton button = new(frame);
		button.Max = 30;
		Assert.Equal(30, button.Max);
		Slider slider = new(frame, 3, min: 1, max: 9);
		Assert.Equal((1, 9), (slider.Min, slider.Max));
	});

	[Fact]
	public Task AddsNotebookPages() => Gui.WithFrame(frame => {
		Notebook notebook = new(frame);
		notebook.AddPage(new Panel(notebook), "&First");
		notebook.AddPage(new Panel(notebook), "&Second", select: true);
		Assert.Equal(2, notebook.Pages.Count);
		Assert.Equal(1, notebook.SelectedIndex);
		int changes = 0;
		notebook.PageChanged += (_, _) => changes++;
		notebook.SelectedIndex = 0;
		Assert.Equal(0, notebook.SelectedIndex);
		Assert.Equal(0, changes);
	});

	[Fact]
	public Task SetsWhatWxWidgetsSetsWithAnotherMember() => Gui.WithFrame(frame => {
		Button button = new(frame, "&Save");
		Assert.Equal(string.Empty, button.ToolTipText);
		button.ToolTipText = "Saves the file";
		Assert.Equal("Saves the file", button.ToolTipText);
		button.ToolTipText = string.Empty;
		Assert.Equal(string.Empty, button.ToolTipText);
		CalendarCtrl calendar = new(frame);
		// A platform's own calendar, such as Windows', keeps no colors, and gives none back.
		Color? background = calendar.HeaderBackgroundColor;
		calendar.HeaderForegroundColor = new Color(10, 20, 30);
		if (calendar.HeaderForegroundColor is Color kept) Assert.Equal(new Color(10, 20, 30), kept);
		Assert.Equal(background, calendar.HeaderBackgroundColor);
		using Image image = new(4, 4);
		Assert.Null(image.MaskColor);
		image.MaskColor = new Color(255, 0, 255);
		Assert.True(image.HasMask);
		Assert.Equal(new Color(255, 0, 255), image.MaskColor);
		image.MaskColor = null;
		Assert.False(image.HasMask);
		image.SetRgb(new Rect(0, 0, 4, 4), new Color(1, 2, 3));
		image.SetRgb(new Point(1, 1), new Color(9, 8, 7));
		Assert.Equal(new Color(9, 8, 7), image.GetRgb(new Point(1, 1)));
		image.Replace(new Color(1, 2, 3), new Color(4, 5, 6));
		Assert.Equal(new Color(4, 5, 6), image.GetRgb(new Point(0, 0)));
		using Image? wider = image.Resized(new Size(6, 4), new Point(0, 0), new Color(50, 60, 70));
		Assert.NotNull(wider);
		Assert.Equal(new Color(50, 60, 70), wider.GetRgb(new Point(5, 0)));
		Assert.False(image.IsTransparent(new Point(0, 0)));
	});

	[Fact]
	public Task GivesNotebookPagesImages() => Gui.WithFrame(frame => {
		Notebook notebook = new(frame);
		using Bitmap first = new(16, 16);
		using Bitmap second = new(16, 16);
		notebook.SetImages([first, second]);
		Assert.Equal(2, notebook.ImageCount);
		notebook.AddPage(new Panel(notebook), "&First", image: 1);
		Assert.Equal(1, notebook.GetPageImage(0));
	});

	[Fact]
	public Task LaysOutWithAFlexGridSizer() => Gui.WithFrame(frame => {
		Panel panel = new(frame);
		FlexGridSizer grid = new(2, new Size(5, 5));
		grid.AddGrowableColumn(1, 1);
		grid.Add(new StaticText(panel, "&Name:"));
		grid.Add(new TextCtrl(panel), SizerFlags.Default.Expand());
		panel.Sizer = grid;
		panel.Layout();
	});

	[Fact]
	public Task CutsAnArraysCountWithIt() => Gui.WithFrame(frame => {
		Choice empty = new(frame);
		Assert.Empty(empty.Items);
		ListBox several = new(frame, style: ListBoxStyle.Multiple);
		Assert.True(several.HasMultipleSelection);
		several.Append(["One", "Two"]);
		Assert.Equal(2, several.Items.Count);
		ComboBox combo = new(frame, style: ComboBoxStyle.ReadOnly);
		Assert.Equal(string.Empty, combo.Value);
		ComboBox filled = new(frame, "Two", ["One", "Two"]);
		Assert.Equal(2, filled.Items.Count);
	});

	// Windows checks spelling in a rich text control and macOS in a multi-line one; Linux would need gspell.
	[Fact]
	public Task ChecksSpellingWhereThePlatformCan() => Gui.WithFrame(frame => {
		TextCtrl text = new(frame, style: TextCtrlStyle.MultiLine | TextCtrlStyle.Rich2);
		if (!OperatingSystem.IsMacOS()) Assert.Null(text.ProofCheck);
		TextProofOptions spelling = new() { SpellCheck = true };
		text.ProofCheck = spelling;
		Assert.Equal(OperatingSystem.IsLinux() ? null : spelling, text.ProofCheck);
		text.ProofCheck = null;
		Assert.Null(text.ProofCheck);
	});

	[Fact]
	public Task RaisesUrlClickedOnlyForAClick() => Gui.WithFrame(frame => {
		if (!OperatingSystem.IsWindows()) return;
		TextCtrl text = new(frame, "See https://example.com/a now", style: TextCtrlStyle.MultiLine | TextCtrlStyle.Rich2 | TextCtrlStyle.AutoUrl);
		List<(string, int, int)> clicked = [];
		List<bool> seen = [];
		text.UrlClicked += (sender, e) => {
			Assert.Same(text, sender);
			clicked.Add((e.Url, e.UrlStart, e.UrlEnd));
		};
		text.Bind(EventType.TextCtrlUrl, (_, e) => {
			seen.Add(e.IsClick);
			e.Skip();
		});
		Win32.UseLink(text, Win32.LinkMessage.MouseMove, 4, 25);
		Win32.UseLink(text, Win32.LinkMessage.LeftDown, 4, 25);
		Win32.UseLink(text, Win32.LinkMessage.LeftUp, 4, 25);
		Assert.Equal([("https://example.com/a", 4, 25)], clicked);
		Assert.Equal([false, false, true], seen);
	});

	[Fact]
	public Task AcceptsDroppedFiles() => Gui.WithFrame(frame => {
		TextCtrl text = new(frame);
		text.AcceptsDroppedFiles = true;
		text.FilesDropped += (_, _) => { };
		text.AcceptsDroppedFiles = false;
	});

	[Fact]
	public Task GivesAWindowsStylesAsItsOwnEnum() => Gui.WithFrame(frame => {
		ListBox list = new(frame, style: ListBoxStyle.Multiple);
		Assert.True(list.Style.HasFlag(ListBoxStyle.Multiple));
		Assert.False(list.Style.HasFlag(ListBoxStyle.Sort));
		Panel panel = new(frame, style: WindowStyle.WantsChars);
		Assert.True(panel.Style.HasFlag(WindowStyle.WantsChars));
		panel.Style &= ~WindowStyle.WantsChars;
		Assert.False(panel.Style.HasFlag(WindowStyle.WantsChars));
		Window seen = list;
		Assert.Equal((long)list.Style, (long)seen.Style);
		ListBox plain = new(frame, style: ListBoxStyle.Single | ListBoxStyle.BorderNone);
		Assert.True(plain.Style.HasFlag(ListBoxStyle.BorderNone));
		Assert.Equal((long)WindowStyle.WantsChars, (long)TextCtrlStyle.WantsChars);
		Assert.Equal((long)WindowStyle.BorderSimple, (long)ButtonStyle.BorderSimple);
		Assert.Equal(TextEntryDialogStyle.Ok | TextEntryDialogStyle.Cancel | TextEntryDialogStyle.Center, TextEntryDialogStyle.Default);
		Assert.True(MultiChoiceDialogStyle.Default.HasFlag(MultiChoiceDialogStyle.ResizeBorder | MultiChoiceDialogStyle.Ok));
	});

	[Fact]
	public Task SelectsTextByStartAndLength() => Gui.WithFrame(frame => {
		TextCtrl text = new(frame, "hello world");
		text.Select(6..11);
		Assert.Equal(6, text.SelectionStart);
		Assert.Equal(5, text.SelectionLength);
		text.SelectionStart = 0;
		Assert.Equal("hello", text.SelectedText);
		text.SelectionLength = 4;
		Assert.Equal("hell", text.SelectedText);
	});

	[Fact]
	public Task TakesRangesThatCountFromTheEnd() => Gui.WithFrame(frame => {
		TextCtrl text = new(frame, "hello world");
		text.Select(..);
		Assert.Equal("hello world", text.SelectedText);
		text.Select(^5..);
		Assert.Equal("world", text.SelectedText);
		Assert.Equal("hell", text.GetRange(..^7));
		text.Remove(5..^0);
		text.Replace(..1, "J");
		Assert.Equal("Jello", text.Value);
		ComboBox combo = new(frame, "one two");
		combo.Replace(^3.., "three");
		Assert.Equal("one three", combo.Value);
		SearchCtrl search = new(frame, "one two");
		Assert.Equal("two", search.GetRange(4..));
		SpinCtrl spin = new(frame, 42);
		spin.Select(..);
		text.Value = "";
		text.Select(^1..);
		Assert.Equal(0, text.SelectionLength);
	});
}
