using System.Runtime.InteropServices;
using System.Text;
using WxKit.Interop;

namespace WxKit;

/// <summary>How a text style underlines its text. Wraps wxTextAttrUnderlineType.</summary>
public enum TextUnderline {
	/// <summary>No underline, which takes one away. Wraps wxTEXT_ATTR_UNDERLINE_NONE.</summary>
	None = 0,
	/// <summary>A single line. Wraps wxTEXT_ATTR_UNDERLINE_SOLID.</summary>
	Solid = 1,
	/// <summary>Two lines. Wraps wxTEXT_ATTR_UNDERLINE_DOUBLE.</summary>
	Double = 2,
	/// <summary>A wavy line on Windows and Linux, as under a misspelled word, and a dotted one on macOS. Wraps wxTEXT_ATTR_UNDERLINE_SPECIAL.</summary>
	Special = 3,
}

/// <summary>How a paragraph's lines line up. Wraps wxTextAttrAlignment.</summary>
public enum TextAlignment {
	/// <summary>Against the left edge. Wraps wxTEXT_ALIGNMENT_LEFT.</summary>
	Left = 1,
	/// <summary>In the middle. Wraps wxTEXT_ALIGNMENT_CENTRE.</summary>
	Center = 2,
	/// <summary>Against the right edge. Wraps wxTEXT_ALIGNMENT_RIGHT.</summary>
	Right = 3,
	/// <summary>Against both edges, the space between words stretched to fit. Wraps wxTEXT_ALIGNMENT_JUSTIFIED.</summary>
	Justified = 4,
}

/// <summary>
/// The look of a range of a <see cref="TextCtrl"/>'s text: its colors, its font, and its paragraphs'
/// alignment, indents, and tabs. A property that is null is left as the text has it, so
/// <c>new TextStyle { FontWeight = FontWeight.Bold }</c> makes text bold and changes nothing else.
/// Wraps wxTextAttr.
/// </summary>
/// <remarks>
/// Every platform shows the colors, the font, and the underline. Windows and Linux show the
/// strikethrough, the alignment, the left indent, and the tabs too, and Windows the right indent,
/// but macOS shows only the alignment of those. Indents and tabs are in millimeters, to a tenth of
/// one. On macOS, <see cref="TextCtrl.GetStyle"/> gives colors back a little off, converted from the
/// color space they were set in.
/// </remarks>
public sealed record TextStyle {
	/// <summary>The text's color.</summary>
	public Color? ForegroundColor { get; init; }

	/// <summary>The color behind the text.</summary>
	public Color? BackgroundColor { get; init; }

	/// <summary>The name of the font's face, such as "Consolas".</summary>
	public string? FaceName { get; init; }

	/// <summary>The font's size, in points.</summary>
	public int? FontSize { get; init; }

	/// <summary>The font's weight, such as <see cref="WxKit.FontWeight.Bold"/>.</summary>
	public FontWeight? FontWeight { get; init; }

	/// <summary>Whether the font is italic, as <see cref="WxKit.FontStyle.Italic"/>, or upright.</summary>
	public FontStyle? FontStyle { get; init; }

	/// <summary>How the text is underlined, where <see cref="TextUnderline.None"/> takes an underline away.</summary>
	public TextUnderline? Underline { get; init; }

	/// <summary>The underline's color, which goes with <see cref="Underline"/> and is left out without it. Null is the text's color.</summary>
	public Color? UnderlineColor { get; init; }

	/// <summary>Whether a line is drawn through the text, which macOS doesn't draw.</summary>
	public bool? IsStrikethrough { get; init; }

	/// <summary>How the paragraph's lines line up.</summary>
	public TextAlignment? Alignment { get; init; }

	/// <summary>How far the paragraph's first line is from the left edge, in millimeters.</summary>
	public double? LeftIndent { get; init; }

	/// <summary>
	/// How much further from the left edge the paragraph's other lines are than its first, in
	/// millimeters, negative for a hanging indent. It goes with <see cref="LeftIndent"/>, which is 0
	/// when only this is set.
	/// </summary>
	public double? LeftSubIndent { get; init; }

	/// <summary>How far the paragraph's lines end from the right edge, in millimeters.</summary>
	public double? RightIndent { get; init; }

	/// <summary>Where the tab stops are, each in millimeters from the left edge, in order.</summary>
	public IReadOnlyList<double>? Tabs { get; init; }

	/// <summary>Whether the other style is the same, with the same tab stops.</summary>
	public bool Equals(TextStyle? other) =>
		other is not null && ForegroundColor == other.ForegroundColor && BackgroundColor == other.BackgroundColor
		&& FaceName == other.FaceName && FontSize == other.FontSize && FontWeight == other.FontWeight && FontStyle == other.FontStyle
		&& Underline == other.Underline && UnderlineColor == other.UnderlineColor && IsStrikethrough == other.IsStrikethrough
		&& Alignment == other.Alignment && LeftIndent == other.LeftIndent && LeftSubIndent == other.LeftSubIndent && RightIndent == other.RightIndent
		&& (Tabs is null ? other.Tabs is null : other.Tabs is not null && Tabs.SequenceEqual(other.Tabs));

	/// <inheritdoc/>
	public override int GetHashCode() {
		HashCode hash = new();
		hash.Add(ForegroundColor);
		hash.Add(BackgroundColor);
		hash.Add(FaceName);
		hash.Add(FontSize);
		hash.Add(FontWeight);
		hash.Add(FontStyle);
		hash.Add(Underline);
		hash.Add(UnderlineColor);
		hash.Add(IsStrikethrough);
		hash.Add(Alignment);
		hash.Add(LeftIndent);
		hash.Add(LeftSubIndent);
		hash.Add(RightIndent);
		if (Tabs is not null) {
			foreach (double tab in Tabs) hash.Add(tab);
		}
		return hash.ToHashCode();
	}

	// Must match the shim's wxk_TextStyle.set bits.
	private const uint FaceNameSet = 0x1;
	private const uint FontSizeSet = 0x2;
	private const uint FontWeightSet = 0x4;
	private const uint FontStyleSet = 0x8;
	private const uint UnderlineSet = 0x10;
	private const uint StrikethroughSet = 0x20;
	private const uint AlignmentSet = 0x40;
	private const uint LeftIndentSet = 0x80;
	private const uint RightIndentSet = 0x100;
	private const uint TabsSet = 0x200;

	internal WxkTextStyle ToNative(out int[] tabs) {
		WxkTextStyle native = new() {
			Foreground = Color.ToNative(ForegroundColor),
			Background = Color.ToNative(BackgroundColor),
		};
		if (FaceName is not null) native.Set |= FaceNameSet;
		if (FontSize is int size) {
			if (size <= 0) throw new ArgumentOutOfRangeException(nameof(FontSize), size, "A font's size must be more than 0 points.");
			native.Set |= FontSizeSet;
			native.FontSize = size;
		}
		if (FontWeight is FontWeight weight) {
			native.Set |= FontWeightSet;
			native.FontWeight = (int)weight;
		}
		if (FontStyle is FontStyle style) {
			native.Set |= FontStyleSet;
			native.FontStyle = (int)style;
		}
		if (Underline is TextUnderline underline) {
			native.Set |= UnderlineSet;
			native.Underline = (int)underline;
			native.UnderlineColor = Color.ToNative(UnderlineColor);
		}
		if (IsStrikethrough is bool strikethrough) {
			native.Set |= StrikethroughSet;
			native.Strikethrough = strikethrough ? (byte)1 : (byte)0;
		}
		if (Alignment is TextAlignment alignment) {
			native.Set |= AlignmentSet;
			native.Alignment = (int)alignment;
		}
		if (LeftIndent is not null || LeftSubIndent is not null) {
			native.Set |= LeftIndentSet;
			native.LeftIndent = Tenths(LeftIndent ?? 0, nameof(LeftIndent));
			native.LeftSubIndent = Tenths(LeftSubIndent ?? 0, nameof(LeftSubIndent));
		}
		if (RightIndent is double right) {
			native.Set |= RightIndentSet;
			native.RightIndent = Tenths(right, nameof(RightIndent));
		}
		tabs = [];
		if (Tabs is not null) {
			native.Set |= TabsSet;
			tabs = new int[Tabs.Count];
			for (int index = 0; index < tabs.Length; index++) tabs[index] = Tenths(Tabs[index], nameof(Tabs));
		}
		return native;
	}

	internal static TextStyle FromNative(in WxkTextStyle native, string? faceName, ReadOnlySpan<int> tabs) {
		double[]? stops = null;
		if ((native.Set & TabsSet) != 0) {
			stops = new double[tabs.Length];
			for (int index = 0; index < tabs.Length; index++) stops[index] = tabs[index] / 10.0;
		}
		bool underlined = (native.Set & UnderlineSet) != 0;
		bool indented = (native.Set & LeftIndentSet) != 0;
		return new TextStyle {
			ForegroundColor = Color.FromNative(native.Foreground),
			BackgroundColor = Color.FromNative(native.Background),
			FaceName = (native.Set & FaceNameSet) != 0 ? faceName : null,
			FontSize = (native.Set & FontSizeSet) != 0 ? native.FontSize : null,
			FontWeight = (native.Set & FontWeightSet) != 0 ? (FontWeight)native.FontWeight : null,
			FontStyle = (native.Set & FontStyleSet) != 0 ? (FontStyle)native.FontStyle : null,
			Underline = underlined ? (TextUnderline)native.Underline : null,
			UnderlineColor = underlined ? Color.FromNative(native.UnderlineColor) : null,
			IsStrikethrough = (native.Set & StrikethroughSet) != 0 ? native.Strikethrough != 0 : null,
			Alignment = (native.Set & AlignmentSet) != 0 ? (TextAlignment)native.Alignment : null,
			LeftIndent = indented ? native.LeftIndent / 10.0 : null,
			LeftSubIndent = indented ? native.LeftSubIndent / 10.0 : null,
			RightIndent = (native.Set & RightIndentSet) != 0 ? native.RightIndent / 10.0 : null,
			Tabs = stops,
		};
	}

	private static int Tenths(double millimeters, string name) {
		double tenths = Math.Round(millimeters * 10, MidpointRounding.AwayFromZero);
		if (!double.IsFinite(tenths) || tenths is < int.MinValue or > int.MaxValue) throw new ArgumentOutOfRangeException(name, millimeters, "An indent or a tab stop must be a finite number of millimeters.");
		return (int)tenths;
	}
}

/// <summary>
/// A range of a <see cref="TextCtrl"/>'s text, from <paramref name="Start"/> up to
/// <paramref name="End"/>, and the style to give it, for <see cref="TextCtrl.SetStyles"/>.
/// </summary>
/// <param name="Start">The position of the range's first character.</param>
/// <param name="End">The position after the range's last character.</param>
/// <param name="Style">The style to give the range.</param>
public readonly record struct TextStyleRange(int Start, int End, TextStyle Style);

public unsafe partial class TextCtrl {
	/// <summary>
	/// Gives the text from <paramref name="start"/> up to <paramref name="end"/> a style, changing
	/// only what the style sets. A style that sets any part of the font, such as its weight, takes
	/// the parts it doesn't set from <see cref="DefaultStyle"/>, or else from the control's font,
	/// for the whole range, so making a range bold also gives it the control's face and size.
	/// Returns false when the control can't style its text. Wraps SetStyle.
	/// </summary>
	/// <remarks>
	/// Only a multi-line control styles its text, and on Windows only one made with
	/// <see cref="TextCtrlStyle.Rich2"/>, as in <c>new TextCtrl(frame, style: TextCtrlStyle.MultiLine | TextCtrlStyle.Rich2)</c>.
	/// The selection, the scroll position and <see cref="IsModified"/> stay as they are, and
	/// <see cref="TextChanged"/> isn't raised. On Windows, <see cref="Undo"/> takes the style away again.
	/// A read-only control is styled as well, and stays read-only.
	/// </remarks>
	/// <exception cref="ArgumentOutOfRangeException">The range isn't within the text, from 0 to <see cref="LastPosition"/>, or ends before it starts.</exception>
	public bool SetStyle(int start, int end, TextStyle style) {
		ArgumentNullException.ThrowIfNull(style);
		WxkWindow* native = Native;
		ArgumentOutOfRangeException.ThrowIfNegative(start);
		ArgumentOutOfRangeException.ThrowIfGreaterThan(end, LastPosition);
		ArgumentOutOfRangeException.ThrowIfLessThan(end, start);
		WxkTextStyle attributes = style.ToNative(out int[] tabs);
		string face = style.FaceName ?? "";
		fixed (char* faceName = face)
		fixed (int* stops = tabs) {
			return WxKitNative.TextCtrlSetStyle(native, start, end, &attributes, faceName, NativeString.Length(face), stops, (nuint)tabs.Length) != 0;
		}
	}

	/// <summary>
	/// Gives each of many ranges a style, as <see cref="SetStyle"/> gives one, for styling the
	/// application does rather than the user, such as coloring syntax or incoming messages. The
	/// styles go into neither the undo history nor <see cref="IsModified"/>, and the control is drawn
	/// once, when they're all set, which is faster than calling <see cref="SetStyle"/> for each range.
	/// A style several ranges share is sent to the control once. Returns false when the control
	/// can't style its text, as <see cref="SetStyle"/> says.
	/// </summary>
	/// <remarks>
	/// The selection and the scroll position stay as they are, and <see cref="TextChanged"/> isn't
	/// raised. A read-only control is styled as well, and stays read-only. Later ranges are styled
	/// over earlier ones where they overlap.
	/// </remarks>
	/// <exception cref="ArgumentNullException"><paramref name="ranges"/>, or a range's style, is null.</exception>
	/// <exception cref="ArgumentOutOfRangeException">
	/// A range isn't within the text, from 0 to <see cref="LastPosition"/>, or ends before it starts,
	/// or a style is one <see cref="SetStyle"/> refuses. Nothing is styled then.
	/// </exception>
	public bool SetStyles(IEnumerable<TextStyleRange> ranges) {
		ArgumentNullException.ThrowIfNull(ranges);
		WxkWindow* native = Native;
		int last = LastPosition;
		List<WxkTextStyleRange> runs = [];
		Dictionary<TextStyle, uint> indexes = [];
		List<WxkTextStyle> styles = [];
		StringBuilder faceNames = new();
		List<nuint> faceNameLengths = [];
		List<int> tabs = [];
		List<nuint> tabCounts = [];
		foreach (TextStyleRange range in ranges) {
			if (range.Style is null) throw new ArgumentNullException(nameof(ranges), "A range has no style.");
			if (range.Start < 0 || range.End > last || range.End < range.Start) throw new ArgumentOutOfRangeException(nameof(ranges), range, $"A range must be within the text, from 0 to {last}, and can't end before it starts.");
			if (!indexes.TryGetValue(range.Style, out uint index)) {
				index = (uint)styles.Count;
				styles.Add(range.Style.ToNative(out int[] stops));
				indexes.Add(range.Style, index);
				string face = range.Style.FaceName ?? "";
				faceNames.Append(face);
				faceNameLengths.Add(NativeString.Length(face));
				tabs.AddRange(stops);
				tabCounts.Add((nuint)stops.Length);
			}
			runs.Add(new WxkTextStyleRange(range.Start, range.End, index));
		}
		string faces = faceNames.ToString();
		fixed (WxkTextStyleRange* nativeRuns = CollectionsMarshal.AsSpan(runs))
		fixed (WxkTextStyle* nativeStyles = CollectionsMarshal.AsSpan(styles))
		fixed (char* nativeFaces = faces)
		fixed (nuint* nativeFaceLengths = CollectionsMarshal.AsSpan(faceNameLengths))
		fixed (int* nativeTabs = CollectionsMarshal.AsSpan(tabs))
		fixed (nuint* nativeTabCounts = CollectionsMarshal.AsSpan(tabCounts)) {
			return WxKitNative.TextCtrlSetStyles(native, nativeRuns, (nuint)runs.Count, nativeStyles, (nuint)styles.Count, nativeFaces, nativeFaceLengths, nativeTabs, nativeTabCounts) != 0;
		}
	}

	/// <summary>
	/// The style of the character at a position, with each property the platform reports set, or
	/// null when the control can't style its text, as <see cref="SetStyle"/> says. On Linux, text
	/// without a style of its own reports <see cref="DefaultStyle"/>. Wraps GetStyle.
	/// </summary>
	/// <exception cref="ArgumentOutOfRangeException">The position isn't within the text, from 0 to <see cref="LastPosition"/>.</exception>
	public TextStyle? GetStyle(int position) {
		WxkWindow* native = Native;
		ArgumentOutOfRangeException.ThrowIfNegative(position);
		ArgumentOutOfRangeException.ThrowIfGreaterThan(position, LastPosition);
		return ReadStyle(native, position);
	}

	/// <summary>
	/// The style text added from now on takes, by <see cref="AppendText"/> or by the user
	/// typing. It is empty until <see cref="SetDefaultStyle"/> sets one, and from then on has the
	/// control's own colors and font for what wasn't set. Wraps GetDefaultStyle.
	/// </summary>
	public TextStyle DefaultStyle => ReadStyle(Native, -1) ?? new TextStyle();

	/// <summary>
	/// Adds what a style sets to <see cref="DefaultStyle"/>, the style text added from now on takes,
	/// keeping what it doesn't set, or, given an empty <c>new TextStyle()</c>, makes the default
	/// style empty again. A style that sets any part of the font takes the other parts as
	/// <see cref="SetStyle"/> does. Returns false when the control can't style its text. Wraps
	/// SetDefaultStyle.
	/// </summary>
	public bool SetDefaultStyle(TextStyle style) {
		ArgumentNullException.ThrowIfNull(style);
		WxkWindow* native = Native;
		WxkTextStyle attributes = style.ToNative(out int[] tabs);
		string face = style.FaceName ?? "";
		fixed (char* faceName = face)
		fixed (int* stops = tabs) {
			return WxKitNative.TextCtrlSetDefaultStyle(native, &attributes, faceName, NativeString.Length(face), stops, (nuint)tabs.Length) != 0;
		}
	}

	/// <summary>
	/// Puts a tab stop every <paramref name="millimeters"/> along every line of the text, however far
	/// right it goes, for a tab width that holds throughout, as a code editor needs. A paragraph's own
	/// <see cref="TextStyle.Tabs"/> can't stand in for it, since Windows keeps at most 32 of them.
	/// Returns false when the control can't set it.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Only a multi-line control sets it, and on Windows only one made with <see cref="TextCtrlStyle.Rich2"/>.
	/// It goes into neither the undo history nor <see cref="IsModified"/>, the selection and the scroll
	/// position stay as they are, and <see cref="TextChanged"/> isn't raised.
	/// </para>
	/// <para>
	/// On Windows, a paragraph with tabs of its own has those first, and these after its last. On
	/// Linux, such a paragraph has only its own, the last distance between them repeated. A
	/// millimeter is measured as the font's points are, so a width measured in the control's font,
	/// such as four spaces' with <see cref="Window.GetTextExtent"/>, is that width in pixels times
	/// 25.4 over <see cref="Window.Dpi"/>. macOS doesn't set it yet, and returns false.
	/// </para>
	/// </remarks>
	/// <exception cref="ArgumentOutOfRangeException"><paramref name="millimeters"/> isn't a finite number more than 0.</exception>
	public bool SetDefaultTabInterval(double millimeters) {
		WxkWindow* native = Native;
		if (!double.IsFinite(millimeters) || millimeters <= 0) throw new ArgumentOutOfRangeException(nameof(millimeters), millimeters, "A tab interval must be a finite number of millimeters, more than 0.");
		return WxKitNative.TextCtrlSetDefaultTabInterval(native, millimeters) != 0;
	}

	/// <summary>
	/// Makes the control insert only the plain text of what is pasted or dropped into it, which then
	/// takes the style of the text around it, as typed text does, or, with <paramref name="only"/>
	/// false, the richest format again, such as rich text with its fonts and colors. Data with no
	/// text, such as a picture, is refused. Wraps AcceptOnlyPlainText.
	/// </summary>
	/// <remarks>
	/// For a control whose text the application styles itself, such as a code editor coloring its
	/// syntax. It covers every paste, from <see cref="Paste"/>, the keyboard, or the context menu, and
	/// every drop, text dragged within the control included. On Windows, only a control made with
	/// <see cref="TextCtrlStyle.Rich"/> or <see cref="TextCtrlStyle.Rich2"/> takes rich text in, so
	/// this does nothing for any other. It does nothing on Linux either, where what is pasted or
	/// dropped comes in as plain text already, nor on macOS yet, where a rich control takes rich text in.
	/// </remarks>
	public void AcceptOnlyPlainText(bool only) => WxKitNative.TextCtrlAcceptOnlyPlainText(Native, only ? (byte)1 : (byte)0);

	private static TextStyle? ReadStyle(WxkWindow* native, int position) {
		WxkTextStyle style;
		WxkString* face;
		nuint count;
		Span<int> tabs = stackalloc int[32];
		byte read;
		fixed (int* stops = tabs) read = WxKitNative.TextCtrlGetStyle(native, position, &style, &face, stops, (nuint)tabs.Length, &count);
		if (read == 0) return null;
		string? faceName = face is null ? null : NativeString.Take(face);
		if (count > (nuint)tabs.Length) {
			tabs = new int[checked((int)count)];
			fixed (int* stops = tabs) read = WxKitNative.TextCtrlGetStyle(native, position, &style, &face, stops, (nuint)tabs.Length, &count);
			if (face is not null) NativeString.Take(face);
			if (read == 0) return null;
		}
		return TextStyle.FromNative(style, faceName, tabs[..(int)count]);
	}
}
