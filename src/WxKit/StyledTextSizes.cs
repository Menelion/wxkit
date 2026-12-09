using WxKit.Interop;

namespace WxKit;

public unsafe partial class StyledTextCtrl {
	// Scintilla takes a fractional size in hundredths of a point, its SC_FONT_SIZE_MULTIPLIER.
	private const int FontSizeMultiplier = 100;

	/// <summary>Get the size of characters of a style in points, with a fraction of a point, such as 10.5.</summary>
	public double StyleGetSizeFractional(int style) => (double)WxKitNative.StyledTextCtrlStyleGetSizeFractional(Native, style) / FontSizeMultiplier;

	/// <summary>Set the size of characters of a style in points, with a fraction of a point, such as 10.5, to the nearest hundredth.</summary>
	public void StyleSetSizeFractional(int style, double size) => WxKitNative.StyledTextCtrlStyleSetSizeFractional(Native, style, checked((int)Math.Round(size * FontSizeMultiplier)));
}
