namespace WxKit.Tests;

// The styled text control, Scintilla, with its constants in StyledText.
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
	public Task HighlightsWithALexer() => Gui.WithFrame(frame => {
		StyledTextCtrl editor = new(frame);
		editor.Lexer = StyledTextLexer.Python;
		Assert.Equal(StyledTextLexer.Python, editor.Lexer);
		editor.SetKeyWords(0, "def class return");
		editor.StyleSetForeground(StyledText.PythonWord, new Color(0, 0, 255));
		editor.SetMarginType(0, StyledTextMarginType.Number);
		editor.SetMarginWidth(0, 40);
		editor.Value = "def f():\n    return 1\n";
		Assert.Equal(StyledTextMarginType.Number, editor.GetMarginType(0));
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

	// The control's choices and flags are enums, where Scintilla has ints.
	[Fact]
	public Task TakesItsConstantsAsEnums() => Gui.WithFrame(frame => {
		StyledTextCtrl editor = new(frame) { Value = "one two one" };
		editor.WrapMode = StyledTextWrapMode.Word;
		Assert.Equal(StyledTextWrapMode.Word, editor.WrapMode);
		editor.SearchFlags = StyledTextFindFlags.WholeWord | StyledTextFindFlags.MatchCase;
		Assert.Equal(StyledTextFindFlags.WholeWord | StyledTextFindFlags.MatchCase, editor.SearchFlags);
		Assert.Equal(8, editor.FindText(1, editor.LastPosition, "one", StyledTextFindFlags.WholeWord));
		editor.MarkerDefine(1, StyledTextMarkerSymbol.Arrow);
		Assert.Equal(StyledTextMarkerSymbol.Arrow, editor.GetMarkerSymbolDefined(1));
		editor.CmdKeyAssign((StyledTextKey)'Q', StyledTextKeyModifiers.Control, StyledTextCommand.LineDelete);
		editor.CmdKeyClear(StyledTextKey.Down, StyledTextKeyModifiers.Shift);
		editor.CmdKeyExecute(StyledTextCommand.DocumentEnd);
		Assert.Equal(editor.LastPosition, editor.InsertionPoint);
		Assert.True(editor.IsSelectionEmpty);
		Assert.Equal(1, editor.SelectionCount);
		editor.AnnotationVisible = StyledTextAnnotationVisible.Boxed;
		Assert.Equal(StyledTextAnnotationVisible.Boxed, editor.AnnotationVisible);
	});

	// A command is assigned to a key by Scintilla's own codes, which differ from KeyCode's, so
	// passing a KeyCode assigned none.
	[Fact]
	public void NumbersKeysAsScintillaDoes() {
		Assert.Equal(300, (int)StyledTextKey.Down);
		Assert.Equal(308, (int)StyledTextKey.Delete);
		Assert.Equal(7, (int)StyledTextKey.Escape);
		Assert.Equal(306, (int)StyledTextKey.PageUp);
		Assert.NotEqual((int)KeyCode.Down, (int)StyledTextKey.Down);
		Assert.Equal('A', (int)(StyledTextKey)'A');
	}

	// A color that isn't used is null, and a time that never comes is Timeout.InfiniteTimeSpan.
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
		editor.StyleSetWeight(StyledText.StyleDefault, FontWeight.SemiBold);
		Assert.Equal(FontWeight.SemiBold, editor.StyleGetWeight(StyledText.StyleDefault));
		editor.StyleSetSizeFractional(StyledText.StyleDefault, 10.5);
		Assert.Equal(10.5, editor.StyleGetSizeFractional(StyledText.StyleDefault));
		editor.PrintWrapMode = StyledTextWrapMode.Word;
		Assert.Equal(StyledTextWrapMode.Word, editor.PrintWrapMode);
		editor.SetMarginCursor(0, StyledTextCursor.Arrow);
		Assert.Equal(StyledTextCursor.Arrow, editor.GetMarginCursor(0));
	});

	// Scintilla numbers the modifier keys its own way, which an event gives as KeyModifiers.
	[Fact]
	public void ConvertsScintillasModifiers() {
		Assert.Equal(KeyModifiers.None, StyledTextEventArgs.FromScintilla(0));
		Assert.Equal(KeyModifiers.Shift, StyledTextEventArgs.FromScintilla(1));
		Assert.Equal(KeyModifiers.Control | KeyModifiers.Alt, StyledTextEventArgs.FromScintilla(2 | 4));
		Assert.Equal(KeyModifiers.Meta, StyledTextEventArgs.FromScintilla(8));
		Assert.Equal(KeyModifiers.RawControl | KeyModifiers.Shift, StyledTextEventArgs.FromScintilla(16 | 1));
	}
}
