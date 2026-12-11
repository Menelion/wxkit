namespace WxKit.Tests;

// A top-level window's geometry, kept as text and given back to another window.
public class WindowGeometryTests {
	[Fact]
	public Task RestoresWhereAWindowWas() => Gui.Run(() => {
		Frame first = new(null, "First", position: new Point(140, 160), size: new Size(420, 300));
		Frame second = new(null, "Second", size: new Size(200, 150));
		try {
			WindowGeometry saved = Assert.IsType<WindowGeometry>(first.SaveGeometry());
			Assert.Equal(first.Rect.Width.ToString(System.Globalization.CultureInfo.InvariantCulture), saved.Values["w"]);
			Assert.Equal("0", saved.Values["Maximized"]);
			WindowGeometry read = WindowGeometry.Parse(saved.ToString());
			Assert.Equal(saved, read);
			Assert.Equal(saved.GetHashCode(), read.GetHashCode());
			Assert.True(second.RestoreGeometry(read));
			Assert.Equal(first.Rect, second.Rect);
			Assert.False(second.IsMaximized);
		} finally {
			first.Destroy();
			second.Destroy();
		}
	});

	[Fact]
	public void ReadsOnlyGeometry() {
		WindowGeometry geometry = WindowGeometry.Parse("x=1&y=2&xdg_session_id=a%26b%3Dc");
		Assert.Equal("a&b=c", geometry.Values["xdg_session_id"]);
		Assert.Equal("x=1&xdg_session_id=a%26b%3Dc&y=2", geometry.ToString());
		Assert.False(WindowGeometry.TryParse("", out _));
		Assert.False(WindowGeometry.TryParse(null, out _));
		Assert.False(WindowGeometry.TryParse("x", out _));
		Assert.False(WindowGeometry.TryParse("x=1&x=2", out _));
		Assert.False(WindowGeometry.TryParse("x=1%0A2", out _));
		Assert.Throws<FormatException>(() => WindowGeometry.Parse("=1"));
	}
}
