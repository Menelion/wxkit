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
		// The parts of the font the style didn't set stay the control's, not the standard font's.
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
		// The second style was merged into the first.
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
		// Windows keeps indents and tabs in twips, and wxWidgets truncates them to tenths of a
		// millimeter on the way back, so they come back up to a tenth less.
		Assert.Equal(5, styled.LeftIndent!.Value, 0.11);
		Assert.Equal(2.5, styled.LeftSubIndent!.Value, 0.11);
		Assert.Equal(3, styled.RightIndent!.Value, 0.11);
		Assert.Equal(2, styled.Tabs!.Count);
		Assert.Equal(10, styled.Tabs[0], 0.11);
		Assert.Equal(20.5, styled.Tabs[1], 0.11);
		Assert.Equal(TextAlignment.Center, styled.Alignment);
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
	public void ComparesStylesByTheirTabs() {
		Assert.Equal(new TextStyle { Tabs = [10, 20] }, new TextStyle { Tabs = new List<double> { 10, 20 } });
		Assert.Equal(new TextStyle { Tabs = [10, 20] }.GetHashCode(), new TextStyle { Tabs = new List<double> { 10, 20 } }.GetHashCode());
		Assert.NotEqual(new TextStyle { Tabs = [10] }, new TextStyle { Tabs = [10, 20] });
		Assert.NotEqual(new TextStyle(), new TextStyle { Tabs = [] });
	}
}
