namespace WxKit.Tests;

public class TextStyleTests {
	private static readonly Color Red = new(200, 0, 0);
	private static readonly Color Blue = new(0, 0, 200);

	// macOS gives a color back converted from the color space it was set in, so a little off.
	private static void AssertColor(Color expected, Color? actual) {
		Assert.NotNull(actual);
		Color color = actual.Value;
		int tolerance = OperatingSystem.IsMacOS() ? 20 : 0;
		Assert.True(Math.Abs(color.R - expected.R) <= tolerance && Math.Abs(color.G - expected.G) <= tolerance && Math.Abs(color.B - expected.B) <= tolerance, $"Expected {expected}, but the color is {color}.");
	}

	private static TextCtrl RichText(Frame frame, string value) =>
		new(frame, value, style: TextCtrlStyle.MultiLine | TextCtrlStyle.Rich2);

	[Fact]
	public Task MakesARangeBoldAndKeepsTheRestOfItsFont() => Gui.WithFrame(frame => {
		TextCtrl text = RichText(frame, "plain bold plain");
		Font font = text.Font!;
		Assert.True(text.SetStyle(6, 10, new TextStyle { FontWeight = FontWeight.Bold }));
		TextStyle bold = text.GetStyle(7)!;
		Assert.Equal(FontWeight.Bold, bold.FontWeight);
		Assert.Equal(font.PointSize, bold.FontSize);
		Assert.Equal(font.FaceName, bold.FaceName);
		Assert.NotEqual(FontWeight.Bold, text.GetStyle(1)!.FontWeight);
		Assert.NotEqual(FontWeight.Bold, text.GetStyle(12)!.FontWeight);
	});

	[Fact]
	public Task GivesBackColorsUnderlinesAndStrikethrough() => Gui.WithFrame(frame => {
		TextCtrl text = RichText(frame, "some styled text");
		Assert.True(text.SetStyle(5, 11, new TextStyle {
			ForegroundColor = Red,
			BackgroundColor = Blue,
			Underline = TextUnderline.Solid,
			IsStrikethrough = true,
			FontStyle = FontStyle.Italic,
		}));
		TextStyle styled = text.GetStyle(6)!;
		AssertColor(Red, styled.ForegroundColor);
		AssertColor(Blue, styled.BackgroundColor);
		Assert.Equal(TextUnderline.Solid, styled.Underline);
		// wxWidgets' Cocoa text control leaves strikethrough out.
		if (!OperatingSystem.IsMacOS()) Assert.True(styled.IsStrikethrough);
		Assert.Equal(FontStyle.Italic, styled.FontStyle);
		Assert.NotEqual(Red, text.GetStyle(1)!.ForegroundColor);
	});

	[Fact]
	public Task StylesTextAddedLaterWithTheDefaultStyle() => Gui.WithFrame(frame => {
		TextCtrl text = RichText(frame, "before ");
		Assert.Equal(new TextStyle(), text.DefaultStyle);
		Assert.True(text.SetDefaultStyle(new TextStyle { ForegroundColor = Red }));
		Assert.True(text.SetDefaultStyle(new TextStyle { IsStrikethrough = true }));
		Assert.Equal(Red, text.DefaultStyle.ForegroundColor);
		Assert.True(text.DefaultStyle.IsStrikethrough);
		int start = text.LastPosition;
		text.AppendText("after");
		AssertColor(Red, text.GetStyle(start + 1)!.ForegroundColor);
		// GTK reports the default style for text without one of its own.
		if (!OperatingSystem.IsLinux()) Assert.NotEqual(Red, text.GetStyle(1)!.ForegroundColor);
		Assert.True(text.SetDefaultStyle(new TextStyle()));
		Assert.Equal(new TextStyle(), text.DefaultStyle);
	});

	[Fact]
	public Task GivesBackParagraphsOnWindows() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows reports a paragraph's tabs and indents.");
		TextCtrl text = RichText(frame, "a paragraph\twith a tab");
		Assert.True(text.SetStyle(0, text.LastPosition, new TextStyle { LeftIndent = 5, LeftSubIndent = 2.5, RightIndent = 3, Tabs = [10, 20.5], Alignment = TextAlignment.Center }));
		TextStyle styled = text.GetStyle(3)!;
		Assert.Equal(5, styled.LeftIndent);
		Assert.Equal(2.5, styled.LeftSubIndent);
		Assert.Equal(3, styled.RightIndent);
		Assert.Equal([10, 20.5], styled.Tabs!);
		Assert.Equal(TextAlignment.Center, styled.Alignment);
	});

	[Fact]
	public Task KeepsWhatAStyleDoesNotSetAcrossARange() => Gui.WithFrame(frame => {
		TextCtrl text = RichText(frame, "red blue");
		Assert.True(text.SetStyle(0, 3, new TextStyle { ForegroundColor = Red }));
		Assert.True(text.SetStyle(4, 8, new TextStyle { ForegroundColor = Blue }));
		Assert.True(text.SetStyle(0, 8, new TextStyle { FontStyle = FontStyle.Italic }));
		TextStyle red = text.GetStyle(1)!;
		TextStyle blue = text.GetStyle(5)!;
		AssertColor(Red, red.ForegroundColor);
		AssertColor(Blue, blue.ForegroundColor);
		Assert.Equal(FontStyle.Italic, red.FontStyle);
		Assert.Equal(FontStyle.Italic, blue.FontStyle);
	});

	[Fact]
	public Task ReadsTheCharacterAtTheInsertionPoint() => Gui.WithFrame(frame => {
		TextCtrl text = RichText(frame, "redplain");
		Assert.True(text.SetStyle(0, 3, new TextStyle { ForegroundColor = Red }));
		text.SetSelection(3, 3);
		Assert.Equal(text.GetStyle(5)!.ForegroundColor, text.GetStyle(3)!.ForegroundColor);
		AssertColor(Red, text.GetStyle(2)!.ForegroundColor);
		Assert.Equal(3, text.InsertionPoint);
	});

	[Fact]
	public Task LeavesTheSelectionAsItWas() => Gui.WithFrame(frame => {
		TextCtrl text = RichText(frame, "one two three four");
		frame.Show();
		text.SetSelection(4, 13);
		Assert.True(text.SetStyle(0, 3, new TextStyle { ForegroundColor = Red }));
		Assert.True(text.SetStyle(14, 18, new TextStyle { FontWeight = FontWeight.Bold, Alignment = TextAlignment.Center }));
		Assert.True(text.SetStyles([new(0, 3, new TextStyle { ForegroundColor = Blue }), new(14, 18, new TextStyle { Alignment = TextAlignment.Right })]));
		Assert.NotNull(text.GetStyle(16));
		Assert.Equal(4, text.SelectionStart);
		Assert.Equal(9, text.SelectionLength);
	});

	[Fact]
	public Task RaisesNoTextChangedForAStyle() => Gui.WithFrame(frame => {
		TextCtrl text = RichText(frame, "some styled text");
		int changes = 0;
		text.TextChanged += (_, _) => changes++;
		Assert.True(text.SetStyle(5, 11, new TextStyle { ForegroundColor = Red, FontWeight = FontWeight.Bold, Alignment = TextAlignment.Center }));
		Assert.Equal(0, changes);
		text.Value = "other text";
		Assert.NotEqual(0, changes);
	});

	[Fact]
	public Task LeavesTheModifiedFlagAsItWasForAStyle() => Gui.WithFrame(frame => {
		TextCtrl text = RichText(frame, "some styled text");
		text.DiscardEdits();
		Assert.True(text.SetStyle(0, 4, new TextStyle { ForegroundColor = Red, Alignment = TextAlignment.Center }));
		Assert.False(text.IsModified);
		text.MarkDirty();
		Assert.True(text.SetStyle(5, 11, new TextStyle { FontWeight = FontWeight.Bold }));
		Assert.True(text.IsModified);
	});

	[Fact]
	public Task UndoesAStyleInOneStepOnWindows() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows' rich text control keeps styles in its undo history.");
		TextCtrl text = RichText(frame, "plain bold plain");
		text.EmptyUndoBuffer();
		Assert.True(text.SetStyle(6, 10, new TextStyle { FontWeight = FontWeight.Bold, ForegroundColor = Red }));
		Assert.True(text.CanUndo);
		text.Undo();
		TextStyle undone = text.GetStyle(7)!;
		Assert.NotEqual(FontWeight.Bold, undone.FontWeight);
		Assert.NotEqual(Red, undone.ForegroundColor);
		Assert.False(text.CanUndo);
		Assert.Equal("plain bold plain", text.Value);
	});

	[Fact]
	public Task LeavesAFocusedControlScrolledAndSelectedAsItWasOnWindows() => Gui.WithFrame(async frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows styles through the selection, which this checks is left alone.");
		string value = string.Join("\n", Enumerable.Range(0, 60).Select(line => $"Line {line}"));
		TextCtrl text = new(frame, value, size: new Size(300, 120), style: TextCtrlStyle.MultiLine | TextCtrlStyle.Rich2);
		frame.Show();
		frame.Raise();
		text.SetFocus();
		// Windows gives the focus only to the window in front, which a CI runner's may not be.
		try {
			await Gui.WaitUntil(() => frame.IsActive && Window.FindFocus() == text, TimeSpan.FromSeconds(5));
		} catch (TimeoutException) {
			Assert.Skip("The system did not give the test window the focus.");
		}
		int lineTen = text.PositionFromColumnAndLine(0, 10);
		int lineTwelve = text.PositionFromColumnAndLine(0, 12);
		int lineFifty = text.PositionFromColumnAndLine(0, 50);
		int lineFiftyFive = text.PositionFromColumnAndLine(0, 55);
		// Backward, so the caret is on line 10, as after Shift+Up.
		Win32.Select(text, lineTwelve, lineTen);
		int top = Win32.FirstVisibleLine(text);
		Point caret = Win32.CaretPosition;
		Assert.Equal(text.PositionToCoords(lineTen).Y, caret.Y);
		Assert.True(text.SetStyle(lineFifty, lineFifty + 7, new TextStyle { ForegroundColor = Red, Alignment = TextAlignment.Right }));
		Assert.True(text.SetStyles([new(lineFiftyFive, lineFiftyFive + 4, new TextStyle { ForegroundColor = Blue }), new(lineFiftyFive + 5, lineFiftyFive + 7, new TextStyle { Alignment = TextAlignment.Center })]));
		Assert.True(text.SetDefaultTabInterval(8));
		AssertColor(Red, text.GetStyle(lineFifty + 1)!.ForegroundColor);
		AssertColor(Blue, text.GetStyle(lineFiftyFive + 1)!.ForegroundColor);
		Assert.Equal(top, Win32.FirstVisibleLine(text));
		Assert.Equal(caret, Win32.CaretPosition);
		Assert.Equal(lineTen, text.SelectionStart);
		Assert.Equal(lineTwelve - lineTen, text.SelectionLength);
	});

	[Fact]
	public Task LeavesATextScrolledPartWayIntoALineAsItWas() => Gui.WithFrame(frame => {
		string value = string.Join("\n", Enumerable.Range(0, 300).Select(line => $"Line\t{line}"));
		TextCtrl text = new(frame, value, size: new Size(300, 120), style: TextCtrlStyle.MultiLine | TextCtrlStyle.Rich2 | TextCtrlStyle.DontWrap);
		frame.ShowWithoutActivating();
		text.EmptyUndoBuffer();
		text.DiscardEdits();
		text.SetSelection(2, 5);
		int changes = 0;
		text.TextChanged += (_, _) => changes++;
		// Half a line below a line's top, as dragging the scroll box leaves it, at any resolution.
		Point scrolled = default;
		if (OperatingSystem.IsWindows()) {
			Win32.LayOutLines(text);
			int lineHeight = text.PositionToCoords(value.IndexOf('\n') + 1).Y - text.PositionToCoords(0).Y;
			Assert.True(lineHeight > 1, $"A line is {lineHeight} pixels high.");
			scrolled = new Point(0, (10 * lineHeight) + (lineHeight / 2));
			Win32.ScrollTo(text, scrolled);
			Assert.Equal(scrolled, Win32.ScrollPositionOf(text));
		}
		void AssertScrolledAsItWas() {
			// Drawn first, in case laying the lines out again while drawing moved it.
			text.Update();
			// GTK and Cocoa keep a scroll offset of their own, which styling the text doesn't change.
			if (OperatingSystem.IsWindows()) Assert.Equal(scrolled, Win32.ScrollPositionOf(text));
		}
		Assert.True(text.SetStyles([new(0, text.LastPosition, new TextStyle { ForegroundColor = Red })]));
		AssertScrolledAsItWas();
		Assert.False(text.CanUndo);
		Assert.True(text.SetStyles([new(0, text.LastPosition, new TextStyle { ForegroundColor = Blue, Alignment = TextAlignment.Left })]));
		AssertScrolledAsItWas();
		Assert.False(text.CanUndo);
		Assert.True(text.SetStyle(0, text.LastPosition, new TextStyle { FontWeight = FontWeight.Bold }));
		AssertScrolledAsItWas();
		Assert.Equal(!OperatingSystem.IsMacOS(), text.SetDefaultTabInterval(8));
		AssertScrolledAsItWas();
		TextStyle styled = text.GetStyle(value.Length - 1)!;
		AssertColor(Blue, styled.ForegroundColor);
		Assert.Equal(FontWeight.Bold, styled.FontWeight);
		Assert.False(text.IsModified);
		Assert.Equal(0, changes);
		Assert.Equal(2, text.SelectionStart);
		Assert.Equal(3, text.SelectionLength);
		Assert.Equal(value, text.Value);
	});

	// The lines above the view grow taller, as with a larger font: the view keeps the line it started
	// in, and how far into it, rather than the position in pixels, which would show other lines.
	[Fact]
	public Task KeepsTheFirstVisibleLineAsTheLinesAboveItGrowTallerOnWindows() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "GTK and Cocoa keep a scroll offset of their own, which styling the text doesn't change.");
		string value = string.Join("\n", Enumerable.Range(0, 300).Select(line => $"Line {line}"));
		TextCtrl text = new(frame, value, size: new Size(300, 120), style: TextCtrlStyle.MultiLine | TextCtrlStyle.Rich2 | TextCtrlStyle.DontWrap);
		frame.ShowWithoutActivating();
		Win32.LayOutLines(text);
		int lineTen = text.PositionFromColumnAndLine(0, 10);
		int lineHeight = text.PositionToCoords(value.IndexOf('\n') + 1).Y - text.PositionToCoords(0).Y;
		Assert.True(lineHeight > 1, $"A line is {lineHeight} pixels high.");
		Point scrolled = new(0, (10 * lineHeight) + (lineHeight / 2));
		Win32.ScrollTo(text, scrolled);
		Assert.Equal(10, Win32.FirstVisibleLine(text));
		// Above the view, by how far into the line it starts.
		int lineTenTop = text.PositionToCoords(lineTen).Y;
		Assert.True(lineTenTop < 0, $"Line 10 starts {lineTenTop} pixels from the top of the view.");
		void AssertLineTenWhereItWas(int previous) {
			text.Update();
			Assert.True(Win32.ScrollPositionOf(text).Y > previous, "The lines above the view didn't grow taller.");
			Assert.Equal(10, Win32.FirstVisibleLine(text));
			Assert.Equal(lineTenTop, text.PositionToCoords(lineTen).Y);
		}
		Assert.True(text.SetStyles([new(0, lineTen, new TextStyle { FontSize = 24 })]));
		AssertLineTenWhereItWas(scrolled.Y);
		int larger = Win32.ScrollPositionOf(text).Y;
		Assert.True(text.SetStyle(0, lineTen, new TextStyle { FontSize = 36 }));
		AssertLineTenWhereItWas(larger);
		Assert.False(text.IsModified);
		Assert.Equal(value, text.Value);
	});

	[Fact]
	public Task KeepsLinePositionsAfterAParagraphStyle() => Gui.WithFrame(frame => {
		string value = string.Join("\n", Enumerable.Range(0, 60).Select(line => $"Line {line}"));
		TextCtrl text = new(frame, value, size: new Size(300, 120), style: TextCtrlStyle.MultiLine | TextCtrlStyle.Rich2);
		frame.Show();
		int lineFiftyFive = text.PositionFromColumnAndLine(0, 55);
		int lineFifty = text.PositionFromColumnAndLine(0, 50);
		Assert.True(text.SetStyle(lineFifty, lineFifty + 7, new TextStyle { Alignment = TextAlignment.Right }));
		Assert.Equal(lineFiftyFive, text.PositionFromColumnAndLine(0, 55));
		Assert.True(text.SetStyles([new(lineFifty, lineFifty + 7, new TextStyle { Alignment = TextAlignment.Center })]));
		Assert.Equal(lineFiftyFive, text.PositionFromColumnAndLine(0, 55));
	});

	[Fact]
	public Task StylesManyRangesAtOnce() => Gui.WithFrame(frame => {
		TextCtrl text = RichText(frame, "one two three four");
		TextStyle red = new() { ForegroundColor = Red };
		Assert.True(text.SetStyles([
			new(0, 3, red),
			new(4, 7, new TextStyle { FontWeight = FontWeight.Bold, ForegroundColor = Blue }),
			new(8, 8, new TextStyle { ForegroundColor = Blue }),
			new(14, 18, red),
		]));
		AssertColor(Red, text.GetStyle(1)!.ForegroundColor);
		TextStyle bold = text.GetStyle(5)!;
		Assert.Equal(FontWeight.Bold, bold.FontWeight);
		AssertColor(Blue, bold.ForegroundColor);
		Assert.NotEqual(FontWeight.Bold, text.GetStyle(9)!.FontWeight);
		AssertColor(Red, text.GetStyle(16)!.ForegroundColor);
		Assert.True(text.SetStyles([]));
		Assert.False(text.IsFrozen);
	});

	[Fact]
	public Task KeepsStylesOutOfTheUndoHistoryAndTheModifiedFlag() => Gui.WithFrame(frame => {
		TextCtrl text = RichText(frame, "");
		text.ChangeValue("some styled text");
		text.EmptyUndoBuffer();
		text.DiscardEdits();
		TextStyleRange[] ranges = [new(0, 4, new TextStyle { ForegroundColor = Red }), new(5, 11, new TextStyle { FontWeight = FontWeight.Bold, Alignment = TextAlignment.Center })];
		Assert.True(text.SetStyles(ranges));
		Assert.False(text.CanUndo);
		Assert.False(text.IsModified);
		text.MarkDirty();
		Assert.True(text.SetStyles(ranges));
		Assert.True(text.IsModified);
	});

	[Fact]
	public Task UndoesOnlyAnEditMadeBeforeStylesOnWindows() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows' rich text control has an undo history beside the styles.");
		TextCtrl text = RichText(frame, "plain text");
		text.EmptyUndoBuffer();
		text.SetSelection(5, 5);
		text.WriteText("x");
		Assert.True(text.SetStyles([new(0, 5, new TextStyle { ForegroundColor = Red })]));
		text.Undo();
		Assert.Equal("plain text", text.Value);
		AssertColor(Red, text.GetStyle(1)!.ForegroundColor);
		Assert.False(text.CanUndo);
		text.WriteText("y");
		Assert.True(text.CanUndo);
	});

	[Fact]
	public Task RaisesNoTextChangedForManyStyles() => Gui.WithFrame(frame => {
		TextCtrl text = RichText(frame, "some styled text");
		int changes = 0;
		text.TextChanged += (_, _) => changes++;
		Assert.True(text.SetStyles([new(0, 4, new TextStyle { ForegroundColor = Red }), new(5, 11, new TextStyle { FontWeight = FontWeight.Bold, Alignment = TextAlignment.Center })]));
		Assert.Equal(0, changes);
		text.Value = "other text";
		Assert.NotEqual(0, changes);
	});

	[Fact]
	public Task StylesAReadOnlyControlAndLeavesItReadOnly() => Gui.WithFrame(frame => {
		TextCtrl text = new(frame, "one two three four", style: TextCtrlStyle.MultiLine | TextCtrlStyle.Rich2 | TextCtrlStyle.ReadOnly);
		text.EmptyUndoBuffer();
		text.DiscardEdits();
		text.SetSelection(2, 5);
		int changes = 0;
		text.TextChanged += (_, _) => changes++;
		Assert.True(text.SetStyles([new(4, 7, new TextStyle { FontWeight = FontWeight.Bold, ForegroundColor = Blue }), new(8, 13, new TextStyle { Alignment = TextAlignment.Center })]));
		Assert.False(text.CanUndo);
		Assert.True(text.SetStyle(0, 3, new TextStyle { ForegroundColor = Red }));
		AssertColor(Red, text.GetStyle(1)!.ForegroundColor);
		TextStyle bold = text.GetStyle(5)!;
		Assert.Equal(FontWeight.Bold, bold.FontWeight);
		AssertColor(Blue, bold.ForegroundColor);
		Assert.False(text.IsEditable);
		Assert.False(text.IsModified);
		Assert.Equal(0, changes);
		Assert.Equal(2, text.SelectionStart);
		Assert.Equal(3, text.SelectionLength);
		Assert.Equal("one two three four", text.Value);
		if (OperatingSystem.IsWindows()) {
			// What RichEdit itself takes for read-only, not only the style IsEditable reads.
			text.SetInsertionPointEnd();
			Win32.TypeCharacter(text, 'x');
			Assert.Equal("one two three four", text.Value);
		}
	});

	[Fact]
	public Task StylesAReadOnlySingleLineControlOnWindows() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows styles a single-line control.");
		TextCtrl text = new(frame, "one two", style: TextCtrlStyle.Rich2 | TextCtrlStyle.ReadOnly);
		text.DiscardEdits();
		Assert.True(text.SetStyle(0, 3, new TextStyle { ForegroundColor = Red }));
		Assert.True(text.SetStyles([new(4, 7, new TextStyle { ForegroundColor = Blue })]));
		AssertColor(Red, text.GetStyle(1)!.ForegroundColor);
		AssertColor(Blue, text.GetStyle(5)!.ForegroundColor);
		Assert.False(text.IsEditable);
		Assert.False(text.IsModified);
	});

	[Fact]
	public Task RefusesManyRangesBeforeStylingAny() => Gui.WithFrame(frame => {
		TextCtrl text = RichText(frame, "short");
		TextStyle red = new() { ForegroundColor = Red };
		Assert.Throws<ArgumentOutOfRangeException>(() => text.SetStyles([new(0, 2, red), new(0, 6, red)]));
		Assert.Throws<ArgumentOutOfRangeException>(() => text.SetStyles([new(0, 2, red), new(3, 2, red)]));
		Assert.Throws<ArgumentOutOfRangeException>(() => text.SetStyles([new(0, 2, red), new(-1, 2, red)]));
		Assert.Throws<ArgumentOutOfRangeException>(() => text.SetStyles([new(0, 2, red), new(3, 4, new TextStyle { FontSize = 0 })]));
		Assert.Throws<ArgumentNullException>(() => text.SetStyles([new(0, 2, red), new(3, 4, null!)]));
		Assert.Throws<ArgumentNullException>(() => text.SetStyles(null!));
		Assert.NotEqual(Red, text.GetStyle(1)!.ForegroundColor);
	});

	[Fact]
	public Task RefusesARangeOutsideTheText() => Gui.WithFrame(frame => {
		TextCtrl text = RichText(frame, "short");
		TextStyle bold = new() { FontWeight = FontWeight.Bold };
		Assert.Throws<ArgumentOutOfRangeException>(() => text.SetStyle(-1, 2, bold));
		Assert.Throws<ArgumentOutOfRangeException>(() => text.SetStyle(0, 6, bold));
		Assert.Throws<ArgumentOutOfRangeException>(() => text.SetStyle(3, 2, bold));
		Assert.Throws<ArgumentOutOfRangeException>(() => text.GetStyle(6));
		Assert.Throws<ArgumentOutOfRangeException>(() => text.SetStyle(0, 2, new TextStyle { FontSize = 0 }));
		Assert.Throws<ArgumentOutOfRangeException>(() => text.SetStyle(0, 2, new TextStyle { LeftIndent = double.NaN }));
	});

	[Fact]
	public Task PutsATabStopEveryIntervalAlongTheWholeLine() => Gui.WithFrame(frame => {
		Assert.SkipWhen(OperatingSystem.IsMacOS(), "macOS doesn't set a default tab interval yet.");
		// More tabs than the 32 stops Windows keeps for a paragraph.
		TextCtrl text = new(frame, $"\tx\n{new string('\t', 40)}y", size: new Size(400, 120), style: TextCtrlStyle.MultiLine | TextCtrlStyle.Rich2 | TextCtrlStyle.DontWrap);
		frame.Show();
		Assert.True(text.SetDefaultTabInterval(5));
		int lineOne = text.PositionFromColumnAndLine(0, 1);
		int one = text.PositionToCoords(1).X - text.PositionToCoords(0).X;
		int forty = text.PositionToCoords(lineOne + 40).X - text.PositionToCoords(lineOne).X;
		Assert.True(one > 0);
		Assert.InRange(forty, 39 * one, 41 * one);
		Assert.True(text.SetDefaultTabInterval(10));
		int two = text.PositionToCoords(1).X - text.PositionToCoords(0).X;
		Assert.InRange(two, 2 * one - 2, 2 * one + 2);
	});

	[Fact]
	public Task LinesATabUpWithSpacesOfItsWidth() => Gui.WithFrame(frame => {
		Assert.SkipWhen(OperatingSystem.IsMacOS(), "macOS doesn't set a default tab interval yet.");
		TextCtrl text = new(frame, size: new Size(400, 120), style: TextCtrlStyle.MultiLine | TextCtrlStyle.Rich2 | TextCtrlStyle.DontWrap);
		text.Font = new Font(10, FontFamily.Teletype, FontStyle.Normal, FontWeight.Normal);
		text.ChangeValue("\t\tx\n        x");
		frame.Show();
		double millimeters = text.GetTextExtent("    ").Width * 25.4 / text.Dpi.Width;
		Assert.True(text.SetDefaultTabInterval(millimeters));
		int lineOne = text.PositionFromColumnAndLine(0, 1);
		Assert.InRange(text.PositionToCoords(2).X, text.PositionToCoords(lineOne + 8).X - 1, text.PositionToCoords(lineOne + 8).X + 1);
	});

	[Fact]
	public Task KeepsATabIntervalOutOfTheUndoHistoryAndTheModifiedFlag() => Gui.WithFrame(frame => {
		Assert.SkipWhen(OperatingSystem.IsMacOS(), "macOS doesn't set a default tab interval yet.");
		TextCtrl text = RichText(frame, "");
		text.ChangeValue("some\ttabbed\ttext");
		frame.Show();
		text.EmptyUndoBuffer();
		text.DiscardEdits();
		text.SetSelection(5, 11);
		int changes = 0;
		text.TextChanged += (_, _) => changes++;
		Assert.True(text.SetDefaultTabInterval(20));
		Assert.False(text.CanUndo);
		Assert.False(text.IsModified);
		Assert.Equal(0, changes);
		Assert.Equal(5, text.SelectionStart);
		Assert.Equal(6, text.SelectionLength);
		Assert.Equal("some\ttabbed\ttext", text.Value);
		text.MarkDirty();
		Assert.True(text.SetDefaultTabInterval(10));
		Assert.True(text.IsModified);
	});

	[Fact]
	public Task RefusesATabIntervalThatIsNotMoreThanZero() => Gui.WithFrame(frame => {
		TextCtrl text = RichText(frame, "a\tb");
		Assert.Throws<ArgumentOutOfRangeException>(() => text.SetDefaultTabInterval(0));
		Assert.Throws<ArgumentOutOfRangeException>(() => text.SetDefaultTabInterval(-5));
		Assert.Throws<ArgumentOutOfRangeException>(() => text.SetDefaultTabInterval(double.NaN));
		Assert.Throws<ArgumentOutOfRangeException>(() => text.SetDefaultTabInterval(double.PositiveInfinity));
		Assert.Equal(!OperatingSystem.IsMacOS(), text.SetDefaultTabInterval(10));
		Assert.False(new TextCtrl(frame, "a\tb").SetDefaultTabInterval(10));
	});

	private static readonly DataFormat RichTextFormat = DataFormat.Named("Rich Text Format");
	private static readonly byte[] BoldRichText = System.Text.Encoding.ASCII.GetBytes(@"{\rtf1\ansi\b bold\b0}");

	// Flushed, so that a reader such as Windows' clipboard history gets every format at once, rather
	// than keeping the clipboard open while it asks this thread, busy with the test, to render one.
	private static void Copy(ClipboardContent content) {
		Assert.True(Clipboard.SetContent(content));
		Assert.True(Clipboard.Flush());
	}

	private static void CopyBoldText() {
		ClipboardContent content = new() { Text = "bold" };
		content.Add(RichTextFormat, BoldRichText);
		Copy(content);
	}

	private static async Task WaitForTheClipboard() {
		try {
			await Gui.WaitUntil(() => Win32.ClipboardIsFree, TimeSpan.FromSeconds(2));
		} catch (TimeoutException) {
			Assert.Skip("Another application kept the clipboard open.");
		}
	}

	private static TextCtrl PlainOnly(Frame frame) {
		TextCtrl text = RichText(frame, "");
		text.AcceptOnlyPlainText(true);
		return text;
	}

	private static async Task<TextCtrl> Paste(TextCtrl text) {
		await WaitForTheClipboard();
		text.Paste();
		return text;
	}

	private static async Task<int> Drop(TextCtrl text) {
		await WaitForTheClipboard();
		return Win32.DropClipboardOn(text);
	}

	[Fact]
	public Task PastesOnlyPlainTextWhenAskedOnWindows() => Gui.WithFrame(async frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows pastes rich text into a rich control here.");
		CopyBoldText();
		TextCtrl rich = await Paste(RichText(frame, ""));
		Assert.Equal("bold", rich.Value);
		Assert.Equal(FontWeight.Bold, rich.GetStyle(1)!.FontWeight);
		TextCtrl plain = await Paste(PlainOnly(frame));
		Assert.Equal("bold", plain.Value);
		Assert.NotEqual(FontWeight.Bold, plain.GetStyle(1)!.FontWeight);
	});

	[Fact]
	public Task DropsOnlyPlainTextWhenAskedOnWindows() => Gui.WithFrame(async frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Drops through RichEdit's OLE drop target.");
		frame.Show();
		CopyBoldText();
		TextCtrl rich = RichText(frame, "");
		Assert.NotEqual(0, await Drop(rich));
		Assert.Equal("bold", rich.Value);
		Assert.Equal(FontWeight.Bold, rich.GetStyle(1)!.FontWeight);
		TextCtrl plain = PlainOnly(frame);
		Assert.NotEqual(0, await Drop(plain));
		Assert.Equal("bold", plain.Value);
		Assert.NotEqual(FontWeight.Bold, plain.GetStyle(1)!.FontWeight);
		TextCtrl again = PlainOnly(frame);
		again.AcceptOnlyPlainText(false);
		Assert.NotEqual(0, await Drop(again));
		Assert.Equal("bold", again.Value);
		Assert.Equal(FontWeight.Bold, again.GetStyle(1)!.FontWeight);
	});

	[Fact]
	public Task RefusesADropWithNoPlainTextWhenAskedOnWindows() => Gui.WithFrame(async frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Drops through RichEdit's OLE drop target.");
		frame.Show();
		ClipboardContent content = new();
		content.Add(RichTextFormat, BoldRichText);
		Copy(content);
		TextCtrl rich = RichText(frame, "");
		Assert.NotEqual(0, await Drop(rich));
		Assert.Equal("bold", rich.Value);
		TextCtrl plain = PlainOnly(frame);
		Assert.Equal(0, await Drop(plain));
		Assert.Equal("", plain.Value);
	});

	[Fact]
	public void ComparesStylesByTheirTabs() {
		Assert.Equal(new TextStyle { Tabs = [10, 20] }, new TextStyle { Tabs = new List<double> { 10, 20 } });
		Assert.Equal(new TextStyle { Tabs = [10, 20] }.GetHashCode(), new TextStyle { Tabs = new List<double> { 10, 20 } }.GetHashCode());
		Assert.NotEqual(new TextStyle { Tabs = [10] }, new TextStyle { Tabs = [10, 20] });
		Assert.NotEqual(new TextStyle(), new TextStyle { Tabs = [] });
	}
}
