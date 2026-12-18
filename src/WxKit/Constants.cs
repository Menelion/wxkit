namespace WxKit;

/// <summary>
/// The ids wxWidgets gives standard commands, such as wxID_OK. A button or menu item with one of
/// these gets the platform's standard label and shortcut, and a dialog's buttons with them close
/// it. <see cref="Any"/> lets wxWidgets pick an id. The ids are generated from wxStandardID.
/// </summary>
public static partial class StandardId;

/// <summary>
/// The styled text control's numbers that aren't enums: above all the styles each lexer gives
/// text, named for the lexer, such as <c>PythonWord</c> for the keywords of
/// <see cref="StyledTextLexer.Python"/>, which <see cref="StyledTextCtrl.StyleSetForeground"/> and
/// the other style members take. They are generated from Scintilla's wxSTC_ constants.
/// </summary>
public static partial class StyledText;

/// <summary>How an <see cref="Image"/> loads a file.</summary>
[Flags]
public enum ImageLoadFlags {
	/// <summary>Logs nothing for a problem that doesn't keep the image from loading.</summary>
	None = 0,
	/// <summary>Logs a warning for a problem that does not keep the image from loading. It is on by default.</summary>
	Verbose = 1,
}

/// <summary>Which way a sizer lays its items out, or which way to center a window.</summary>
[Flags]
public enum Orientation {
	/// <summary>Left to right, or centered across the width.</summary>
	Horizontal = 0x0004,
	/// <summary>Top to bottom, or centered across the height.</summary>
	Vertical = 0x0008,
	/// <summary>Both ways, as for centering a window both across and down.</summary>
	Both = Horizontal | Vertical,
}

/// <summary>The sides of an item that a border applies to.</summary>
[Flags]
public enum Direction {
	/// <summary>The left side.</summary>
	Left = 0x0010,
	/// <summary>The right side.</summary>
	Right = 0x0020,
	/// <summary>The top.</summary>
	Top = 0x0040,
	/// <summary>The bottom.</summary>
	Bottom = 0x0080,
	/// <summary>Every side.</summary>
	All = Left | Right | Top | Bottom,
}

/// <summary>What kind of item a menu item is.</summary>
public enum MenuItemKind {
	/// <summary>A line between items, which can't be chosen, as <see cref="Menu.AppendSeparator"/> adds.</summary>
	Separator = -1,
	/// <summary>An ordinary item, which does something when chosen.</summary>
	Normal = 0,
	/// <summary>An item with a check mark, which choosing it turns on or off.</summary>
	Check = 1,
	/// <summary>One of a group of items next to each other, of which one is checked, and choosing one checks it.</summary>
	Radio = 2,
}
