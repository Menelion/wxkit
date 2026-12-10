using WxKit.Interop;

namespace WxKit;

/// <summary>A width and a height in fractions of a pixel, as a <see cref="GraphicsContext"/> measures them.</summary>
public readonly record struct Size2D(double Width, double Height);

// The parts of GraphicsContext the generator cannot write: making one, and what takes arrays or
// fills pointers.
/// <remarks>
/// A graphics context draws anti-aliased, with fractional coordinates, transparency, gradients, and
/// transforms, which a <see cref="DC"/> doesn't. It uses Direct2D or GDI+ on Windows, Core Graphics
/// on macOS, and Cairo on Linux. Make one for the DC a <see cref="Window.Paint"/> handler paints
/// on, as in <c>using GraphicsContext gc = GraphicsContext.Create(e.DC);</c>, and dispose of it
/// before the handler returns, since it draws on the DC, which goes with the handler.
/// </remarks>
public unsafe partial class GraphicsContext {
	/// <summary>
	/// A context that draws on a DC, such as the <see cref="PaintDC"/> of a paint handler, or a
	/// <see cref="MemoryDC"/>'s bitmap. Dispose of it before the DC.
	/// </summary>
	/// <exception cref="InvalidOperationException">wxWidgets can't make a context for the DC.</exception>
	public static GraphicsContext Create(DC dc) {
		ArgumentNullException.ThrowIfNull(dc);
		return Made(WxKitNative.GraphicsContextCreateForDC(dc.Native));
	}

	/// <summary>
	/// A context that draws straight on a window, outside of its paint handler, which the window's
	/// next paint draws over. Paint in a <see cref="Window.Paint"/> handler with
	/// <see cref="Create(DC)"/> instead, to keep what is drawn.
	/// </summary>
	/// <exception cref="InvalidOperationException">wxWidgets can't make a context for the window.</exception>
	public static GraphicsContext Create(Window window) {
		ArgumentNullException.ThrowIfNull(window);
		return Made(WxKitNative.GraphicsContextCreateForWindow(window.Native));
	}

	/// <summary>
	/// A context that draws into an image, which has what was drawn once the context is disposed.
	/// Keep the image until then.
	/// </summary>
	/// <exception cref="InvalidOperationException">wxWidgets can't make a context for the image.</exception>
	public static GraphicsContext Create(Image image) {
		ArgumentNullException.ThrowIfNull(image);
		return Made(WxKitNative.GraphicsContextCreateForImage(image.Native));
	}

	/// <summary>A context that draws nowhere, for measuring text with <see cref="GetTextExtent(string)"/>.</summary>
	/// <exception cref="InvalidOperationException">wxWidgets can't make a context.</exception>
	public static GraphicsContext CreateForMeasuring() {
		Application.VerifyAccess();
		return Made(WxKitNative.GraphicsContextCreateForMeasuring());
	}

	private static GraphicsContext Made(WxkObject* native) =>
		native is null ? throw new InvalidOperationException("wxWidgets could not make a graphics context.") : new GraphicsContext(native);

	/// <summary>
	/// The platform's own context, for drawing with its APIs: an ID2D1RenderTarget* with Direct2D or
	/// a Graphics* with GDI+ on Windows, a CGContextRef on macOS, and a cairo_t* on Linux. It is only
	/// valid until the context is disposed.
	/// </summary>
	public nint NativeHandle => (nint)WxKitNative.GraphicsContextGetNativeContext(Native);

	/// <summary>The size of what the context draws on, in pixels.</summary>
	public Size2D Size {
		get {
			double width;
			double height;
			WxKitNative.GraphicsContextGetSize(Native, &width, &height);
			return new Size2D(width, height);
		}
	}

	/// <summary>The resolution of what the context draws on, in dots per inch across and down.</summary>
	public Size2D Dpi {
		get {
			double x;
			double y;
			WxKitNative.GraphicsContextGetDPI(Native, &x, &y);
			return new Size2D(x, y);
		}
	}

	/// <summary>Draws a polygon through the points, outlined with the pen and filled with the brush.</summary>
	public void DrawLines(ReadOnlySpan<Point2D> points, PolygonFillMode fillStyle = PolygonFillMode.OddEven) {
		WxkObject* native = Native;
		fixed (Point2D* first = points) WxKitNative.GraphicsContextDrawLines(native, first, (nuint)points.Length, (int)fillStyle);
	}

	/// <summary>Strokes a line from each point to the next with the pen.</summary>
	public void StrokeLines(ReadOnlySpan<Point2D> points) {
		WxkObject* native = Native;
		fixed (Point2D* first = points) WxKitNative.GraphicsContextStrokeLines(native, first, (nuint)points.Length);
	}

	/// <summary>Strokes a line from each of the begin points to the end point of the same index with the pen.</summary>
	/// <exception cref="ArgumentException">There aren't as many end points as begin points.</exception>
	public void StrokeLines(ReadOnlySpan<Point2D> beginPoints, ReadOnlySpan<Point2D> endPoints) {
		if (beginPoints.Length != endPoints.Length) throw new ArgumentException("Each line needs an end point as well as a begin point.", nameof(endPoints));
		WxkObject* native = Native;
		fixed (Point2D* begins = beginPoints)
		fixed (Point2D* ends = endPoints) {
			WxKitNative.GraphicsContextStrokeLineSegments(native, begins, ends, (nuint)beginPoints.Length);
		}
	}

	/// <summary>How wide and high text is in the context's font, set with <see cref="SetFont(GraphicsFont)"/>.</summary>
	public Size2D GetTextExtent(string text) => GetTextExtent(text, out _, out _);

	/// <summary>
	/// How wide and high text is in the context's font, with how far its descenders, as of a g, go
	/// below its baseline, and the space the font puts above its lines.
	/// </summary>
	public Size2D GetTextExtent(string text, out double descent, out double externalLeading) {
		ArgumentNullException.ThrowIfNull(text);
		WxkObject* native = Native;
		double width;
		double height;
		double below;
		double leading;
		fixed (char* chars = text) WxKitNative.GraphicsContextGetTextExtent(native, chars, NativeString.Length(text), &width, &height, &below, &leading);
		descent = below;
		externalLeading = leading;
		return new Size2D(width, height);
	}

	/// <summary>The width of the text from its start to the end of each of its characters, in the context's font.</summary>
	public double[] GetPartialTextExtents(string text) {
		ArgumentNullException.ThrowIfNull(text);
		WxkObject* native = Native;
		double[] widths = new double[text.Length];
		nuint count;
		fixed (char* chars = text)
		fixed (double* filled = widths) {
			count = WxKitNative.GraphicsContextGetPartialTextExtents(native, chars, NativeString.Length(text), filled, (nuint)widths.Length);
		}
		// wxWidgets gives one width for each character, which is each UTF-16 unit, so there are as
		// many as were asked for.
		return count == (nuint)widths.Length ? widths : widths[..(int)Math.Min(count, (nuint)widths.Length)];
	}
}

public unsafe partial class GraphicsMatrix {
	/// <summary>Whether the matrix leaves every point where it is.</summary>
	public bool IsIdentity {
		get {
			double* elements = stackalloc double[6];
			WxKitNative.GraphicsMatrixGet(Native, elements);
			return elements[0] == 1 && elements[1] == 0 && elements[2] == 0 && elements[3] == 1 && elements[4] == 0 && elements[5] == 0;
		}
	}

	/// <summary>Where the matrix moves a point.</summary>
	public Point2D TransformPoint(Point2D point) => WxKitNative.GraphicsMatrixTransformPoint(Native, point, 0);

	/// <summary>A distance, as from one point to another, as the matrix scales and turns it, without moving it.</summary>
	public Point2D TransformDistance(Point2D distance) => WxKitNative.GraphicsMatrixTransformPoint(Native, distance, 1);
}
