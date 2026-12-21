using WxKit.Interop;

namespace WxKit;

public unsafe partial class StyledTextCtrl {
	/// <summary>Takes every marker off every line. <see cref="StyledTextMarker.DeleteAll"/> takes one off. Wraps MarkerDeleteAll.</summary>
	public void MarkerDeleteAll() => WxKitNative.StyledTextCtrlMarkerDeleteAll(Native, -1);
}

public sealed unsafe partial class StyledTextStyle {
	// SC_FONT_SIZE_MULTIPLIER.
	private const int FontSizeMultiplier = 100;

	/// <summary>The size of the characters in points, with a fraction of a point, such as 10.5, to the nearest hundredth. Wraps StyleGetSizeFractional and StyleSetSizeFractional.</summary>
	public double SizeFractional {
		get => (double)WxKitNative.StyledTextCtrlStyleGetSizeFractional(_control.Native, Index) / FontSizeMultiplier;
		set => WxKitNative.StyledTextCtrlStyleSetSizeFractional(_control.Native, Index, checked((int)Math.Round(value * FontSizeMultiplier)));
	}

	/// <summary>The name the lexer gives the style, or empty when it gives none. Wraps NameOfStyle.</summary>
	public string Name => NativeString.Take(WxKitNative.StyledTextCtrlNameOfStyle(_control.Native, Index));

	/// <summary>What the lexer says the style is for, or empty when it says nothing. Wraps DescriptionOfStyle.</summary>
	public string Description => NativeString.Take(WxKitNative.StyledTextCtrlDescriptionOfStyle(_control.Native, Index));

	/// <summary>The lexer's words for the kind of text the style is for, with spaces between them, such as literal string, or empty when it has none. Wraps TagsOfStyle.</summary>
	public string Tags => NativeString.Take(WxKitNative.StyledTextCtrlTagsOfStyle(_control.Native, Index));
}

public sealed unsafe partial class StyledTextIndicator {
	/// <summary>Where the run of text that has the indicator, or lacks it, around a position starts. Wraps IndicatorStart.</summary>
	public int GetStart(int position) => WxKitNative.StyledTextCtrlIndicatorStart(_control.Native, Index, position);

	/// <summary>Where the run of text that has the indicator, or lacks it, around a position ends. Wraps IndicatorEnd.</summary>
	public int GetEnd(int position) => WxKitNative.StyledTextCtrlIndicatorEnd(_control.Native, Index, position);

	/// <summary>The indicator's value at a position, which is 0 where the text doesn't have it. Wraps IndicatorValueAt.</summary>
	public int GetValueAt(int position) => WxKitNative.StyledTextCtrlIndicatorValueAt(_control.Native, Index, position);
}

public sealed unsafe partial class StyledTextMarker {
	/// <summary>The symbol it shows. Wraps GetMarkerSymbolDefined and MarkerDefine.</summary>
	public StyledTextMarkerSymbol Symbol {
		get => (StyledTextMarkerSymbol)WxKitNative.StyledTextCtrlGetMarkerSymbolDefined(_control.Native, Index);
		set => Define(value);
	}

	/// <summary>Sets the symbol it shows, and its colors, which stay as they are where they are null. Wraps MarkerDefine.</summary>
	public void Define(StyledTextMarkerSymbol symbol, Color? foreground = null, Color? background = null) => WxKitNative.StyledTextCtrlMarkerDefine(_control.Native, Index, (int)symbol, Color.ToNative(foreground), Color.ToNative(background));

	/// <summary>Has it show a bitmap. Wraps MarkerDefineBitmap.</summary>
	public void Define(Bitmap bitmap) {
		ArgumentNullException.ThrowIfNull(bitmap);
		WxKitNative.StyledTextCtrlMarkerDefineBitmap(_control.Native, Index, bitmap.Native);
	}

	/// <summary>Takes it off every line. Wraps MarkerDeleteAll.</summary>
	public void DeleteAll() => WxKitNative.StyledTextCtrlMarkerDeleteAll(_control.Native, Index);
}

public sealed unsafe partial class StyledTextSelection {
	/// <summary>Removes the selection, and leaves the others. The control always keeps one. Wraps DropSelectionN.</summary>
	public void Remove() => WxKitNative.StyledTextCtrlDropSelectionN(_control.Native, Index);
}
