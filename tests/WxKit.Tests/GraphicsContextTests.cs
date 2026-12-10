namespace WxKit.Tests;

public class GraphicsContextTests {
	private static readonly Color White = new(255, 255, 255);
	private static readonly Color Red = new(255, 0, 0);

	private static Color Pixel(Image image, int x, int y) {
		byte[] rgb = image.GetRgbData();
		int at = (y * image.Width + x) * 3;
		return new Color(rgb[at], rgb[at + 1], rgb[at + 2]);
	}

	private static Image Blank(int size) {
		Image image = new(size, size);
		image.SetRgb(new Rect(0, 0, size, size), White);
		return image;
	}

	[Fact]
	public Task DrawsIntoAnImageSmoothly() => Gui.Run(() => {
		using Image image = Blank(40);
		using (GraphicsContext gc = GraphicsContext.Create(image)) {
			using Brush brush = new(Red);
			gc.SetBrush(brush);
			gc.SetPen(new Pen(null, 0, PenStyle.Transparent));
			using GraphicsPath circle = gc.CreatePath();
			circle.AddCircle(20, 20, 15);
			gc.FillPath(circle);
		}
		Assert.Equal(Red, Pixel(image, 20, 20));
		Assert.Equal(White, Pixel(image, 1, 1));
		// A pixel the circle's edge crosses is a blend of the two, which drawing without
		// anti-aliasing never makes.
		bool blended = false;
		for (int x = 0; x < 40 && !blended; x++) {
			Color pixel = Pixel(image, x, 20);
			blended = pixel.R == 255 && pixel.G is > 0 and < 255;
		}
		Assert.True(blended);
	});

	[Fact]
	public Task DrawsOnAMemoryDCsBitmap() => Gui.Run(() => {
		using Bitmap bitmap = new(30, 30, 24);
		using (MemoryDC dc = new(bitmap)) {
			dc.Background = new Brush(White);
			dc.Clear();
			using GraphicsContext gc = GraphicsContext.Create(dc);
			gc.SetBrush(new Brush(Red));
			gc.DrawRectangle(new Rect2D(5, 5, 20, 20));
			gc.StrokeLines([new Point2D(0, 0), new Point2D(29, 0)]);
			gc.DrawLines([new Point2D(0, 29), new Point2D(2, 29), new Point2D(1, 27)]);
			Assert.Throws<ArgumentException>(() => gc.StrokeLines([new Point2D(0, 0)], []));
		}
		using Image image = bitmap.ConvertToImage()!;
		Assert.Equal(Red, Pixel(image, 15, 15));
		Assert.Equal(White, Pixel(image, 27, 15));
	});

	[Fact]
	public Task TransformsPointsWithAMatrix() => Gui.Run(() => {
		using GraphicsContext gc = GraphicsContext.CreateForMeasuring();
		using GraphicsMatrix matrix = gc.CreateMatrix();
		Assert.True(matrix.IsIdentity);
		matrix.Translate(10, 20);
		matrix.Scale(2, 3);
		Assert.Equal(new Point2D(12, 23), matrix.TransformPoint(new Point2D(1, 1)));
		Assert.Equal(new Point2D(2, 3), matrix.TransformDistance(new Point2D(1, 1)));
		matrix.Invert();
		// GDI+ inverts in single precision.
		Point2D back = matrix.TransformPoint(new Point2D(12, 23));
		Assert.Equal(1, back.X, 1e-5);
		Assert.Equal(1, back.Y, 1e-5);
		using GraphicsPath path = gc.CreatePath();
		path.AddRectangle(new Rect2D(1, 2, 3, 4));
		Assert.Equal(new Rect2D(1, 2, 3, 4), path.Box);
		Assert.True(path.Contains(new Point2D(2, 3)));
		Assert.False(path.Contains(10, 10));
	});

	[Fact]
	public Task MeasuresText() => Gui.Run(() => {
		using GraphicsContext gc = GraphicsContext.CreateForMeasuring();
		using Font font = new(12, FontFamily.Default, FontStyle.Normal, FontWeight.Normal);
		gc.SetFont(font, Red);
		Size2D size = gc.GetTextExtent("Hello", out double descent, out _);
		Assert.True(size.Width > 0 && size.Height > 0);
		Assert.True(descent >= 0 && descent < size.Height);
		double[] widths = gc.GetPartialTextExtents("Hello");
		Assert.Equal(5, widths.Length);
		Assert.True(widths[0] > 0 && widths[4] > widths[0]);
		Assert.Equal(size.Width, widths[4], 0.5);
		Assert.True(gc.GetTextExtent("Hello world").Width > size.Width);
	});
}
