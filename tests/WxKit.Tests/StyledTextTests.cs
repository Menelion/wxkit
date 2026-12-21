namespace WxKit.Tests;

public class StyledTextTests {
	[Fact]
	public Task EditsText() => Gui.WithFrame(frame => {
		StyledTextCtrl editor = new(frame);
		editor.Value = "first line\nsecond line";
		Assert.Equal("first line\nsecond line", editor.Value);
		Assert.Equal(2, editor.LineCount);
		editor.AppendText("\nthird line");
		Assert.Equal(3, editor.LineCount);
		editor.GoToLine(2);
		Assert.Equal(2, editor.CurrentLine);
		Assert.Equal(editor.Value.Length, editor.LastPosition);
	});

	[Fact]
	public Task TakesRanges() => Gui.WithFrame(frame => {
		StyledTextCtrl editor = new(frame) { Value = "one two three" };
		editor.Select(4..7);
		Assert.Equal("two", editor.SelectedText);
		editor.DeleteRange(3..7);
		Assert.Equal("one three", editor.Value);
		Assert.Equal(9, editor.CountCharacters(..));
		Assert.True(editor.IsRangeWord(^5..));
		editor.IndicatorCurrent = 8;
		editor.IndicatorFillRange(4..9);
		Assert.Equal(4, editor.Indicators[8].GetStart(6));
		Assert.Equal(9, editor.Indicators[8].GetEnd(6));
		editor.SetTargetRange(0..3);
		Assert.Equal((0, 3), (editor.TargetStart, editor.TargetEnd));
	});

	[Fact]
	public Task MovesTheCaretByLineAndPage() => Gui.WithFrame(frame => {
		StyledTextCtrl editor = new(frame) { Value = "one\ntwo\nthree" };
		editor.LineDown();
		Assert.Equal(1, editor.CurrentLine);
		editor.LineUp();
		Assert.Equal(0, editor.CurrentLine);
		editor.PageDown();
		Assert.Equal(2, editor.CurrentLine);
		editor.PageUp();
		Assert.Equal(0, editor.CurrentLine);
	});

	[Fact]
	public Task StylesEachByteOfAnAnnotationAndAMarginText() => Gui.WithFrame(frame => {
		StyledTextCtrl editor = new(frame) { Value = "one\ntwo" };
		editor.AnnotationSetText(0, "caf\u00e9");
		byte[] styles = [40, 0, 200, 255, 255];
		editor.AnnotationSetStyles(0, styles);
		Assert.Equal(styles, editor.AnnotationGetStyles(0));
		Assert.Throws<ArgumentException>(() => editor.AnnotationSetStyles(0, [40, 41, 42, 43]));
		editor.MarginSetText(1, "ab");
		editor.MarginSetStyles(1, [130, 0]);
		Assert.Equal([130, 0], editor.MarginGetStyles(1));
		Assert.Empty(editor.MarginGetStyles(0));
	});

	[Fact]
	public Task ChangesAnInsertionToTextThatIsNotAscii() => Gui.WithFrame(frame => {
		StyledTextCtrl editor = new(frame);
		editor.Modified += (_, e) => {
			if (e.ModificationType.HasFlag(StyledTextModificationFlags.InsertCheck)) editor.ChangeInsertion("\u00e9t\u00e9 \U0001F600");
		};
		editor.InsertText(0, "summer");
		Assert.Equal("\u00e9t\u00e9 \U0001F600", editor.Value);
	});

	[Fact]
	public Task GivesTheCharacterTyped() => Gui.WithFrame(frame => {
		StyledTextCtrl editor = new(frame);
		List<string> typed = [];
		editor.CharAdded += (_, e) => typed.Add(e.Character.ToString());
		editor.AddText("ab");
		Assert.Empty(typed);
		editor.NewLine();
		Assert.Equal("\n", typed[^1]);
	});

	[Fact]
	public Task ConvertsPositionsAndIndexes() => Gui.WithFrame(frame => {
		string text = "né 😀 end";
		StyledTextCtrl editor = new(frame) { Value = text };
		Assert.Equal(12, editor.Length);
		int end = editor.PositionFromIndex(text.IndexOf("end", StringComparison.Ordinal));
		editor.Select(end..(end + 3));
		Assert.Equal("end", editor.SelectedText);
		Assert.Equal("é 😀", editor.GetRange(1..8));
		Assert.Equal("end", editor.GetRange(^3..));
		Assert.Equal(6, editor.IndexFromPosition(end));
		Assert.Equal((0, 1, 3, 4, 4, 8, 12), (editor.PositionFromIndex(0), editor.PositionFromIndex(1), editor.PositionFromIndex(2), editor.PositionFromIndex(3), editor.PositionFromIndex(4), editor.PositionFromIndex(5), editor.PositionFromIndex(text.Length)));
		Assert.Throws<ArgumentOutOfRangeException>(() => editor.PositionFromIndex(text.Length + 1));
		Assert.Throws<ArgumentOutOfRangeException>(() => editor.IndexFromPosition(13));
	});

	[Fact]
	public Task GivesItsPartsByNumber() => Gui.WithFrame(frame => {
		StyledTextCtrl editor = new(frame) { Value = "one two three", MultipleSelection = true };
		Assert.Throws<ArgumentOutOfRangeException>(() => editor.Styles[-1]);
		editor.Styles[4].FaceName = "Arial";
		editor.Styles[4].Bold = true;
		Assert.Equal(("Arial", true, 4), (editor.Styles[4].FaceName, editor.Styles[4].Bold, editor.Styles[4].Index));
		editor.Select(0..3);
		editor.AddSelection(7, 4);
		Assert.Equal(2, editor.SelectionCount);
		Assert.Equal((4, 7), (editor.Selections[1].Anchor, editor.Selections[1].Caret));
		editor.Selections[1].Caret = 6;
		Assert.Equal((4, 6), (editor.Selections[1].Start, editor.Selections[1].End));
		editor.Selections[1].Remove();
		Assert.Equal(1, editor.SelectionCount);
		editor.Indicators[8].Style = StyledTextIndicatorStyle.Box;
		Assert.Equal(StyledTextIndicatorStyle.Box, editor.Indicators[8].Style);
		editor.MarkerAdd(0, 1);
		editor.MarkerAdd(0, 2);
		editor.Markers[1].DeleteAll();
		Assert.Equal(1 << 2, editor.MarkerGet(0));
		editor.MarkerDeleteAll();
		Assert.Equal(0, editor.MarkerGet(0));
	});

	[Fact]
	public Task HighlightsWithALexer() => Gui.WithFrame(frame => {
		StyledTextCtrl editor = new(frame);
		editor.Lexer = StyledTextLexer.Python;
		Assert.Equal(StyledTextLexer.Python, editor.Lexer);
		editor.SetKeyWords(0, "def class return");
		editor.Styles[StyledText.PythonWord].Foreground = new Color(0, 0, 255);
		Assert.Equal(new Color(0, 0, 255), editor.Styles[StyledText.PythonWord].Foreground);
		editor.Margins[0].Type = StyledTextMarginType.Number;
		editor.Margins[0].Width = 40;
		editor.Value = "def f():\n    return 1\n";
		Assert.Equal(StyledTextMarginType.Number, editor.Margins[0].Type);
	});

	[Fact]
	public Task RaisesModifiedAndTracksTheSavePoint() => Gui.WithFrame(frame => {
		StyledTextCtrl editor = new(frame);
		int modified = 0;
		editor.Modified += (_, e) => {
			if ((e.ModificationType & StyledTextModificationFlags.InsertText) != 0) modified++;
		};
		editor.Value = "hello";
		Assert.True(modified > 0);
		editor.SetSavePoint();
		Assert.False(editor.IsModified);
		editor.AppendText(" world");
		Assert.True(editor.IsModified);
	});

	[Fact]
	public Task TakesItsConstantsAsEnums() => Gui.WithFrame(frame => {
		StyledTextCtrl editor = new(frame) { Value = "one two one" };
		editor.WrapMode = StyledTextWrapMode.Word;
		Assert.Equal(StyledTextWrapMode.Word, editor.WrapMode);
		editor.SearchFlags = StyledTextFindFlags.WholeWord | StyledTextFindFlags.MatchCase;
		Assert.Equal(StyledTextFindFlags.WholeWord | StyledTextFindFlags.MatchCase, editor.SearchFlags);
		Assert.Equal(8..11, editor.FindText(1, editor.LastPosition, "one", StyledTextFindFlags.WholeWord));
		Assert.Equal(4..7, editor.FindText(0, editor.LastPosition, "t[a-z]+", StyledTextFindFlags.Regex));
		Assert.Null(editor.FindText(0, editor.LastPosition, "four"));
		editor.AutoCompleteSeparator = ',';
		Assert.Equal(',', editor.AutoCompleteSeparator);
		editor.Markers[1].Symbol = StyledTextMarkerSymbol.Arrow;
		Assert.Equal(StyledTextMarkerSymbol.Arrow, editor.Markers[1].Symbol);
		editor.AssignCommandKey((StyledTextKey)'Q', StyledTextKeyModifiers.Control, StyledTextCommand.LineDelete);
		editor.ClearCommandKey(StyledTextKey.Down, StyledTextKeyModifiers.Shift);
		editor.ExecuteCommand(StyledTextCommand.DocumentEnd);
		Assert.Equal(editor.LastPosition, editor.InsertionPoint);
		Assert.True(editor.IsSelectionEmpty);
		Assert.Equal(1, editor.SelectionCount);
		editor.AnnotationVisible = StyledTextAnnotationVisible.Boxed;
		Assert.Equal(StyledTextAnnotationVisible.Boxed, editor.AnnotationVisible);
	});

	[Fact]
	public void NumbersKeysAsScintillaDoes() {
		Assert.Equal(300, (int)StyledTextKey.Down);
		Assert.Equal(308, (int)StyledTextKey.Delete);
		Assert.Equal(7, (int)StyledTextKey.Escape);
		Assert.Equal(306, (int)StyledTextKey.PageUp);
		Assert.NotEqual((int)KeyCode.Down, (int)StyledTextKey.Down);
		Assert.Equal('A', (int)(StyledTextKey)'A');
	}

	[Fact]
	public Task TakesColorsTimesAndSizesAsTheirTypes() => Gui.WithFrame(frame => {
		StyledTextCtrl editor = new(frame) { Value = "text" };
		editor.SetSelectionBackground(new Color(255, 255, 0));
		editor.SetSelectionBackground(null);
		editor.HotSpotActiveForeground = new Color(0, 0, 255);
		Assert.Equal(new Color(0, 0, 255), editor.HotSpotActiveForeground);
		editor.HotSpotActiveForeground = null;
		editor.BraceHighlightIndicator(8);
		editor.BraceHighlightIndicator(null);
		editor.MouseDwellTime = TimeSpan.FromMilliseconds(500);
		Assert.Equal(TimeSpan.FromMilliseconds(500), editor.MouseDwellTime);
		editor.MouseDwellTime = Timeout.InfiniteTimeSpan;
		Assert.Equal(Timeout.InfiniteTimeSpan, editor.MouseDwellTime);
		editor.CaretPeriod = TimeSpan.FromMilliseconds(250);
		Assert.Equal(TimeSpan.FromMilliseconds(250), editor.CaretPeriod);
		editor.Styles[StyledText.StyleDefault].Weight = FontWeight.SemiBold;
		Assert.Equal(FontWeight.SemiBold, editor.Styles[StyledText.StyleDefault].Weight);
		editor.Styles[StyledText.StyleDefault].SizeFractional = 10.5;
		Assert.Equal(10.5, editor.Styles[StyledText.StyleDefault].SizeFractional);
		editor.PrintWrapMode = StyledTextWrapMode.Word;
		Assert.Equal(StyledTextWrapMode.Word, editor.PrintWrapMode);
		editor.Margins[0].Cursor = StyledTextCursor.Arrow;
		Assert.Equal(StyledTextCursor.Arrow, editor.Margins[0].Cursor);
	});

	[Fact]
	public void ConvertsScintillasModifiers() {
		Assert.Equal(KeyModifiers.None, StyledTextEventArgs.FromScintilla(0));
		Assert.Equal(KeyModifiers.Shift, StyledTextEventArgs.FromScintilla(1));
		Assert.Equal(KeyModifiers.Control | KeyModifiers.Alt, StyledTextEventArgs.FromScintilla(2 | 4));
		Assert.Equal(KeyModifiers.Meta, StyledTextEventArgs.FromScintilla(8));
		Assert.Equal(KeyModifiers.RawControl | KeyModifiers.Shift, StyledTextEventArgs.FromScintilla(16 | 1));
	}
}
