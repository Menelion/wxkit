using System.Diagnostics;

namespace WxKit.Tests;

public class SideEffectTests {
	private static string Lines(int count) => string.Join("\n", Enumerable.Range(0, count).Select(line => $"Line {line}"));

	// A frame lays out a child it has alone to fill it, so this keeps a control the size it was made.
	private static void KeepSizes(Frame frame) => _ = new Panel(frame, position: new Point(320, 0), size: new Size(10, 10));

	private static TextCtrl LongText(Frame frame, TextCtrlStyle style) {
		KeepSizes(frame);
		return new(frame, Lines(60), size: new Size(300, 120), style: TextCtrlStyle.MultiLine | style);
	}

	private static async Task Focus(Frame frame, Window window) {
		frame.Show();
		frame.Raise();
		window.SetFocus();
		try {
			await Gui.WaitUntil(() => frame.IsActive && Window.FindFocus() == window, TimeSpan.FromSeconds(5));
		} catch (TimeoutException) {
			Assert.Skip("The system did not give the test window the focus.");
		}
	}

	[Fact]
	public Task ChangeValueWithTheSameShortValueKeepsTheInsertionPoint() => Gui.WithFrame(frame => {
		TextCtrl text = new(frame, Lines(10), style: TextCtrlStyle.MultiLine);
		text.SetSelection(20, 20);
		text.ChangeValue(text.Value);
		Assert.Equal(20, text.InsertionPoint);
	});

	[Fact]
	public Task ChangeValueWithTheSameLongValueKeepsTheInsertionPointOnWindows() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Checks wxMSW's DoSetValue.");
		TextCtrl text = LongText(frame, TextCtrlStyle.None);
		text.ChangeValue(Lines(200));
		Assert.True(text.LastPosition > 0x400);
		text.SetSelection(500, 500);
		text.ChangeValue(text.Value);
		Assert.Equal(500, text.InsertionPoint);
	});

	[Fact]
	public Task SetValueWithTheSameLongValueKeepsTheInsertionPointAndScrollOnWindows() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Checks wxMSW's DoSetValue.");
		TextCtrl text = LongText(frame, TextCtrlStyle.Rich2);
		frame.Show();
		text.ChangeValue(Lines(200));
		int changes = 0;
		text.TextChanged += (_, _) => changes++;
		Win32.ScrollLinesOf(text, 100);
		text.SetSelection(500, 500);
		int top = Win32.FirstVisibleLine(text);
		Assert.NotEqual(0, top);
		text.Value = text.Value;
		Assert.Equal(1, changes);
		Assert.Equal((500, top), (text.InsertionPoint, Win32.FirstVisibleLine(text)));
	});

	[Fact]
	public Task SettingTheFontKeepsABackwardSelectionOnWindows() => Gui.WithFrame(async frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Checks wxMSW's SetFont, which styles through the selection.");
		TextCtrl text = LongText(frame, TextCtrlStyle.Rich2);
		await Focus(frame, text);
		int lineTen = text.PositionFromColumnAndLine(0, 10);
		int lineTwelve = text.PositionFromColumnAndLine(0, 12);
		Win32.Select(text, lineTwelve, lineTen);
		int top = Win32.FirstVisibleLine(text);
		Assert.Equal(text.PositionToCoords(lineTen).Y, Win32.CaretPosition.Y);
		text.Font = text.Font!.WithBold();
		Assert.Equal((lineTen, lineTwelve - lineTen, text.PositionToCoords(lineTen).Y, top), (text.SelectionStart, text.SelectionLength, Win32.CaretPosition.Y, Win32.FirstVisibleLine(text)));
	});

	[Fact]
	public Task ChangingTheAlignmentOfARichTextCtrlKeepsItsFocusAndSelectionOnWindows() => Gui.WithFrame(async frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Checks wxMSW's SetWindowStyleFlag, which recreates a rich control to align it.");
		TextCtrl text = LongText(frame, TextCtrlStyle.Rich2);
		await Focus(frame, text);
		text.SetSelection(4, 13);
		nint handle = text.NativeHandle;
		text.Style |= TextCtrlStyle.Center;
		Assert.Equal(Lines(60), text.Value);
		Assert.Equal((true, 4, 9, handle), (Window.FindFocus() == text, text.SelectionStart, text.SelectionLength, text.NativeHandle));
	});

	[Fact]
	public Task ChangingTheAlignmentOfARichTextCtrlKeepsItsUndoAndStylesOnWindows() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Checks wxMSW's SetWindowStyleFlag, which recreates a rich control to align it.");
		TextCtrl text = LongText(frame, TextCtrlStyle.Rich2);
		Assert.True(text.SetStyle(0, 4, new TextStyle { FontWeight = FontWeight.Bold }));
		text.Style |= TextCtrlStyle.Right;
		Assert.Equal((FontWeight.Bold, true), (text.GetStyle(1)!.FontWeight, text.CanUndo));
	});

	[Fact]
	public Task ShowPositionAndLineQueriesLeaveTheSelection() => Gui.WithFrame(async frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Checks wxMSW's line functions.");
		TextCtrl text = LongText(frame, TextCtrlStyle.Rich2);
		await Focus(frame, text);
		int lineTen = text.PositionFromColumnAndLine(0, 10);
		int lineTwelve = text.PositionFromColumnAndLine(0, 12);
		Win32.Select(text, lineTwelve, lineTen);
		Point caret = Win32.CaretPosition;
		int top = Win32.FirstVisibleLine(text);
		Assert.Equal("Line 40", text.GetLineText(40));
		Assert.Equal(7, text.GetLineLength(40));
		Assert.True(text.TryGetColumnAndLine(text.PositionFromColumnAndLine(3, 45), out int column, out int line));
		Assert.Equal((3, 45), (column, line));
		Assert.Equal("Line 50", text.GetRange(text.PositionFromColumnAndLine(0, 50), text.PositionFromColumnAndLine(7, 50)));
		Assert.Equal(top, Win32.FirstVisibleLine(text));
		Assert.Equal(caret, Win32.CaretPosition);
		text.ShowPosition(text.PositionFromColumnAndLine(0, 50));
		Assert.NotEqual(top, Win32.FirstVisibleLine(text));
		Assert.Equal(lineTen, text.SelectionStart);
		Assert.Equal(lineTwelve - lineTen, text.SelectionLength);
	});

	[Fact]
	public Task GetRangeReadsTheStartTheMiddleAndTheEndAcrossLineBreaks() => Gui.WithFrame(frame => {
		foreach (TextCtrlStyle style in new[] { TextCtrlStyle.None, TextCtrlStyle.Rich, TextCtrlStyle.Rich2 }) {
			TextCtrl text = new(frame, "first line\nsecond line\nthird", style: TextCtrlStyle.MultiLine | TextCtrlStyle.DontWrap | style);
			int second = text.PositionFromColumnAndLine(0, 1);
			int third = text.PositionFromColumnAndLine(0, 2);
			int last = text.LastPosition;
			Assert.Equal("first", text.GetRange(0, 5));
			Assert.Equal("line\nsecond", text.GetRange(6, second + 6));
			Assert.Equal("second", text.GetRange(second, second + 6));
			Assert.Equal("line\n", text.GetRange(second + 7, third));
			Assert.Equal("third", text.GetRange(third, last));
			Assert.Equal("first line\nsecond line\nthird", text.GetRange(0, last));
			Assert.Equal("", text.GetRange(last, last));
			text.Destroy();
		}
	});

	[Fact]
	public Task GetRangeReadsOnlyTheRangeOfALongRichTextOnWindows() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Checks wxMSW's GetRange, which read the whole of a rich text.");
		// Two million characters on short lines, which Windows lays out faster than long ones.
		string value = string.Concat(Enumerable.Repeat("abcdefghij klmnopqrst uvwxyz0123 456789\n", 50_000));
		foreach (TextCtrlStyle style in new[] { TextCtrlStyle.Rich, TextCtrlStyle.Rich2 }) {
			TextCtrl text = new(frame, value, style: TextCtrlStyle.MultiLine | TextCtrlStyle.DontWrap | style);
			int middle = text.LastPosition / 2;
			TimeSpan range = Fastest(() => Assert.Equal(value.Substring(middle, 100), text.GetRange(middle, middle + 100)));
			TimeSpan whole = Fastest(() => Assert.Equal(value.Length, text.Value.Length));
			// It took a sixth of the time reading the whole text takes, and now takes a few hundredths of a millisecond.
			Assert.True(range * 50 < whole, $"{style}: 100 characters took {range.TotalMilliseconds} ms, the whole text {whole.TotalMilliseconds} ms.");
			text.Destroy();
		}
	});

	private static TimeSpan Fastest(Action action) {
		TimeSpan fastest = TimeSpan.MaxValue;
		for (int run = 0; run < 10; run++) {
			long start = Stopwatch.GetTimestamp();
			action();
			TimeSpan elapsed = Stopwatch.GetElapsedTime(start);
			if (elapsed < fastest) fastest = elapsed;
		}
		return fastest;
	}

	[Fact]
	public Task ResizingAComboBoxKeepsABackwardSelectionInItsTextOnWindows() => Gui.WithFrame(async frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Checks wxMSW's ComboBox WM_SIZE handling.");
		ComboBox combo = new(frame, "one two three four", ["alpha", "beta"], size: new Size(200, -1));
		await Focus(frame, combo);
		nint edit = Win32.EditOf(combo);
		Assert.NotEqual(0, edit);
		Win32.SelectIn(edit, 13, 4);
		Point caret = Win32.CaretPosition;
		combo.Size = new Size(260, combo.Size.Height);
		Assert.Equal(4, combo.SelectionStart);
		Assert.Equal(9, combo.SelectionLength);
		Assert.Equal(caret, Win32.CaretPosition);
	});

	[Fact]
	public Task AppendingToAComboBoxKeepsABackwardSelectionInItsTextOnWindows() => Gui.WithFrame(async frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Checks wxMSW's ComboBox.");
		ComboBox combo = new(frame, "one two three four", ["alpha", "beta"], size: new Size(200, -1));
		await Focus(frame, combo);
		nint edit = Win32.EditOf(combo);
		Win32.SelectIn(edit, 13, 4);
		Point caret = Win32.CaretPosition;
		combo.Append("gamma");
		combo.Insert("first", 0);
		combo.Delete(1);
		combo.Items[1] = "BETA";
		Assert.Equal("one two three four", combo.Value);
		Assert.Equal(4, combo.SelectionStart);
		Assert.Equal(9, combo.SelectionLength);
		Assert.Equal(caret, Win32.CaretPosition);
	});

	[Fact]
	public Task DismissingAClosedComboBoxLeavesTheFocusOnWindows() => Gui.WithFrame(async frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Checks wxMSW's Dismiss.");
		TextCtrl text = new(frame, "focus", position: new Point(0, 0));
		ComboBox combo = new(frame, "", ["alpha", "beta"], position: new Point(0, 40), style: ComboBoxStyle.ReadOnly);
		await Focus(frame, text);
		combo.Dismiss();
		Assert.Equal(text, Window.FindFocus());
	});

	[Fact]
	public Task RenamingTheSelectedItemOfAListBoxLeavesItsScrollOnWindows() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Checks wxMSW's ListBox.SetString.");
		KeepSizes(frame);
		ListBox list = new(frame, Enumerable.Range(0, 50).Select(item => $"Item {item}"), size: new Size(200, 120));
		frame.Show();
		list.SelectedIndex = 5;
		list.SetFirstItem(30);
		Assert.Equal(30, list.TopItem);
		list.Items[5] = "Renamed";
		Assert.Equal("Renamed", list.Items[5]);
		Assert.Equal((5, 30), (list.SelectedIndex, list.TopItem));
	});

	[Fact]
	public Task RenamingAnItemOfAListBoxScrolledToItsEndLeavesItsScrollOnWindows() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Checks wxMSW's ListBox.SetString.");
		KeepSizes(frame);
		ListBox list = new(frame, Enumerable.Range(0, 50).Select(item => $"Item {item}"), size: new Size(200, 120));
		frame.Show();
		list.EnsureVisible(49);
		int top = list.TopItem;
		Assert.NotEqual(0, top);
		list.Items[top + 1] = "Renamed";
		Assert.Equal(top, list.TopItem);
	});

	[Fact]
	public Task RenamingAnItemOfAListBoxLeavesItsScrollOnWindows() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Checks wxMSW's ListBox.SetString.");
		KeepSizes(frame);
		ListBox list = new(frame, Enumerable.Range(0, 50).Select(item => $"Item {item}"), size: new Size(200, 120));
		frame.Show();
		list.SetFirstItem(20);
		Assert.Equal(20, list.TopItem);
		list.Items[25] = "Renamed";
		Assert.Equal(20, list.TopItem);
	});

	[Fact]
	public Task RenamingAnotherItemOfAListBoxKeepsItsSelectionAndScrollOnWindows() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Checks wxMSW's ListBox.SetString.");
		KeepSizes(frame);
		ListBox list = new(frame, Enumerable.Range(0, 50).Select(item => $"Item {item}"), size: new Size(200, 120));
		frame.Show();
		list.SelectedIndex = 22;
		list.SetFirstItem(20);
		list.Items[25] = "Renamed";
		Assert.Equal((22, 22, 20), (list.SelectedIndex, Win32.CaretIndexOf(list), list.TopItem));
	});

	[Fact]
	public Task InsertingAndDeletingListBoxItemsLeavesItsScrollOnWindows() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Checks wxMSW's ListBox.");
		KeepSizes(frame);
		ListBox list = new(frame, Enumerable.Range(0, 50).Select(item => $"Item {item}"), size: new Size(200, 120));
		frame.Show();
		list.SetFirstItem(20);
		list.Insert("Inserted", 45);
		int afterInsert = list.TopItem;
		list.Delete(45);
		Assert.Equal((20, 20), (afterInsert, list.TopItem));
	});

	[Fact]
	public Task SettingTheTextColorKeepsABackwardSelectionOnWindows() => Gui.WithFrame(async frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Checks wxMSW's SetForegroundColour and SetBackgroundColour.");
		TextCtrl text = LongText(frame, TextCtrlStyle.Rich2);
		await Focus(frame, text);
		int lineTen = text.PositionFromColumnAndLine(0, 10);
		int lineTwelve = text.PositionFromColumnAndLine(0, 12);
		Win32.Select(text, lineTwelve, lineTen);
		int top = Win32.FirstVisibleLine(text);
		text.ForegroundColor = new Color(0, 0, 200);
		text.BackgroundColor = new Color(255, 255, 220);
		Assert.Equal((lineTen, lineTwelve - lineTen, text.PositionToCoords(lineTen).Y, top), (text.SelectionStart, text.SelectionLength, Win32.CaretPosition.Y, Win32.FirstVisibleLine(text)));
	});

	[Theory]
	[InlineData(TextCtrlStyle.None, "")]
	[InlineData(TextCtrlStyle.MultiLine, "some text")]
	[InlineData(TextCtrlStyle.Rich, "")]
	[InlineData(TextCtrlStyle.Rich2, "some text")]
	[InlineData(TextCtrlStyle.MultiLine | TextCtrlStyle.Rich, "")]
	[InlineData(TextCtrlStyle.MultiLine | TextCtrlStyle.Rich2, "")]
	[InlineData(TextCtrlStyle.MultiLine | TextCtrlStyle.Rich2, "some text")]
	public Task ANewTextCtrlIsUnmodifiedAndStaysSoWhenItsFontOrColorsChange(TextCtrlStyle style, string value) => Gui.WithFrame(frame => {
		TextCtrl text = new(frame, value, style: style);
		Assert.False(text.IsModified);
		text.Font = text.Font!.WithBold();
		text.ForegroundColor = new Color(0, 0, 200);
		text.BackgroundColor = new Color(255, 255, 220);
		Assert.False(text.IsModified);
		text.MarkDirty();
		text.Font = text.Font!.WithLargerSize();
		text.ForegroundColor = new Color(200, 0, 0);
		Assert.True(text.IsModified);
	});

	[Fact]
	public Task RenamingTheFocusedItemOfAMultipleSelectionListBoxKeepsItsFocusOnWindows() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Checks wxMSW's ListBox.SetString.");
		KeepSizes(frame);
		ListBox list = new(frame, Enumerable.Range(0, 20).Select(item => $"Item {item}"), size: new Size(200, 120), style: ListBoxStyle.Extended);
		frame.Show();
		list.SelectedIndex = 2;
		Win32.SetCaretIndexOf(list, 5);
		Assert.Equal(5, Win32.CaretIndexOf(list));
		list.Items[5] = "Renamed";
		Assert.Equal((5, "2"), (Win32.CaretIndexOf(list), string.Join(",", list.SelectedIndices)));
	});

	[Fact]
	public Task ChangingTheItemsOfAListViewKeepsItsFocusedItemAndScroll() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Checks wxMSW's ListCtrl.");
		KeepSizes(frame);
		ListView list = new(frame, size: new Size(200, 150));
		list.InsertColumn(0, "Name");
		for (int item = 0; item < 50; item++) list.InsertItem(item, $"Item {item}");
		frame.Show();
		list.Select(30);
		list.FocusedItem = 30;
		list.EnsureVisible(30);
		int top = list.TopItem;
		list.SetItemText(30, "Renamed");
		list.SetItemText(31, "Other");
		list.InsertItem(45, "Later");
		list.DeleteItem(46);
		Assert.Equal((30, true, top), (list.FocusedItem, list.IsSelected(30), list.TopItem));
	});

	[Fact]
	public Task ChangingTheItemsOfATreeKeepsItsSelectionAndScroll() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Checks wxMSW's TreeCtrl.");
		KeepSizes(frame);
		TreeCtrl tree = new(frame, size: new Size(200, 150));
		TreeItemId root = tree.AddRoot("Root");
		List<TreeItemId> items = [.. Enumerable.Range(0, 50).Select(item => tree.AppendItem(root, $"Item {item}"))];
		tree.Expand(root);
		frame.Show();
		tree.SelectItem(items[30]);
		tree.ScrollTo(items[25]);
		TreeItemId? top = tree.FirstVisibleItem;
		tree.SetItemText(items[30], "Renamed");
		tree.InsertItem(root, items[44], "Later");
		tree.DeleteItem(items[45]);
		Assert.Equal(items[30], tree.Selection);
		Assert.Equal(items[30], tree.FocusedItem);
		Assert.Equal(top, tree.FirstVisibleItem);
	});

	private static (Notebook Book, TextCtrl Outside) NotebookBeside(Frame frame) {
		TextCtrl outside = new(frame, "outside", position: new Point(0, 0), size: new Size(200, -1));
		Notebook book = new(frame, position: new Point(0, 40), size: new Size(300, 200));
		return (book, outside);
	}

	private static Panel PageWithButton(Notebook book, string label) {
		Panel page = new(book);
		_ = new Button(page, label: label);
		return page;
	}

	[Fact]
	public Task ChangingTheNotebookPageLeavesTheFocusOutsideIt() => Gui.WithFrame(async frame => {
		Assert.SkipWhen(OperatingSystem.IsMacOS(), "wxOSX still moves the focus into the new page, by a path not found yet.");
		(Notebook book, TextCtrl outside) = NotebookBeside(frame);
		book.AddPage(PageWithButton(book, "One"), "One");
		book.AddPage(PageWithButton(book, "Two"), "Two");
		await Focus(frame, outside);
		book.SelectedIndex = 1;
		Assert.Equal(1, book.SelectedIndex);
		Assert.Equal(outside, Window.FindFocus());
	});

	[Fact]
	public Task AddingTheFirstNotebookPageLeavesTheFocusOutsideIt() => Gui.WithFrame(async frame => {
		Assert.SkipWhen(OperatingSystem.IsMacOS(), "wxOSX still moves the focus into the new page, by a path not found yet.");
		(Notebook book, TextCtrl outside) = NotebookBeside(frame);
		await Focus(frame, outside);
		book.AddPage(PageWithButton(book, "One"), "One");
		Assert.Equal(0, book.SelectedIndex);
		Assert.Equal(outside, Window.FindFocus());
	});

	[Fact]
	public Task DeletingTheSelectedNotebookPageLeavesTheFocusOutsideIt() => Gui.WithFrame(async frame => {
		(Notebook book, TextCtrl outside) = NotebookBeside(frame);
		book.AddPage(PageWithButton(book, "One"), "One");
		book.AddPage(PageWithButton(book, "Two"), "Two");
		await Focus(frame, outside);
		Assert.True(book.DeletePage(0));
		Assert.Equal(0, book.SelectedIndex);
		Assert.Equal(outside, Window.FindFocus());
	});

	[Fact]
	public Task InsertingAPageAfterTheSelectedOneLeavesTheFocus() => Gui.WithFrame(async frame => {
		(Notebook book, TextCtrl outside) = NotebookBeside(frame);
		book.AddPage(PageWithButton(book, "One"), "One");
		await Focus(frame, outside);
		book.InsertPage(1, PageWithButton(book, "Two"), "Two");
		book.InsertPage(0, PageWithButton(book, "Zero"), "Zero");
		Assert.Equal(1, book.SelectedIndex);
		Assert.Equal(outside, Window.FindFocus());
	});

	[Fact]
	public Task ChangingTheListbookPageLeavesTheFocusOutsideIt() => Gui.WithFrame(async frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Compares wxMSW's Notebook with the generic book controls.");
		TextCtrl outside = new(frame, "outside", position: new Point(0, 0), size: new Size(200, -1));
		Listbook book = new(frame, position: new Point(0, 40), size: new Size(300, 200));
		Panel one = new(book);
		_ = new Button(one, label: "One");
		Panel two = new(book);
		_ = new Button(two, label: "Two");
		book.AddPage(one, "One");
		book.AddPage(two, "Two");
		await Focus(frame, outside);
		book.SelectedIndex = 1;
		Assert.Equal(1, book.SelectedIndex);
		Assert.Equal(outside, Window.FindFocus());
	});

	[Fact]
	public Task TakesEveryCharacterTypedPastTheDefaultLimitOnWindows() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows' text controls take 32,767 typed characters by default.");
		foreach (TextCtrlStyle style in new[] { TextCtrlStyle.MultiLine, TextCtrlStyle.MultiLine | TextCtrlStyle.Rich, TextCtrlStyle.MultiLine | TextCtrlStyle.Rich2 }) {
			// Words rather than one long one, which Windows takes seconds to wrap.
			TextCtrl text = new(frame, string.Concat(Enumerable.Repeat("word ", 6554))[..32767], style: style);
			int limits = 0;
			text.MaxLengthReached += (_, _) => limits++;
			text.SetInsertionPointEnd();
			Win32.TypeCharacter(text, 'x');
			Win32.TypeCharacter(text, 'y');
			Assert.Equal(32769, text.LastPosition);
			Assert.Equal("xy", text.GetRange(32767, 32769));
			Assert.Equal(0, limits);
			text.Destroy();
		}
	});

	[Fact]
	public Task TurningWordWrapOnAndOffKeepsARichTextCtrlOnWindows() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows counts the lines wrapping makes.");
		string line = string.Concat(Enumerable.Repeat("word ", 20));
		string value = string.Join("\n", Enumerable.Range(0, 50).Select(number => $"{number} {line}"));
		TextCtrl text = new(frame, value, size: new Size(200, 100), style: TextCtrlStyle.MultiLine | TextCtrlStyle.Rich2 | TextCtrlStyle.DontWrap);
		text.EmptyUndoBuffer();
		text.DiscardEdits();
		text.SetSelection(10, 20);
		int changes = 0;
		text.TextChanged += (_, _) => changes++;
		nint handle = text.NativeHandle;
		Assert.Equal(50, text.LineCount);
		text.Style &= ~TextCtrlStyle.DontWrap;
		Assert.True(text.LineCount > 50, $"{text.LineCount} lines");
		Assert.Equal((value, 10, 10, false, false, 0, handle), (text.Value, text.SelectionStart, text.SelectionLength, text.IsModified, text.CanUndo, changes, text.NativeHandle));
		text.MarkDirty();
		text.Style |= TextCtrlStyle.DontWrap;
		Assert.Equal(50, text.LineCount);
		Assert.Equal((value, 10, 10, true, false, 0, handle), (text.Value, text.SelectionStart, text.SelectionLength, text.IsModified, text.CanUndo, changes, text.NativeHandle));
	});
}
