namespace WxKit.Interop;

// Every handle points at the start of its wxWidgets object, so a derived handle's pointer casts to a base's.

/// <summary>Any wxObject.</summary>
internal struct WxkObject;

/// <summary>A wxEvtHandler, or any class derived from it.</summary>
internal struct WxkEvtHandler;

/// <summary>A wxWindow, or any class derived from it.</summary>
internal struct WxkWindow;

/// <summary>A wxSizer, or any class derived from it.</summary>
internal struct WxkSizer;

/// <summary>A wxDataViewColumn.</summary>
internal struct WxkDataViewColumn;

/// <summary>A wxToolBarToolBase.</summary>
internal struct WxkToolBarTool;

/// <summary>A row of a window that draws itself, as the shim's wxk_AccessibleRow lays it out.</summary>
internal struct WxkAccessibleRow {
	public long Index;
	public Rect Bounds;
	public byte Selected;
	public int FirstCell;
	public int CellCount;
}

/// <summary>A wxTranslations.</summary>
internal struct WxkTranslations;

/// <summary>Where a translations loader puts the catalog it found.</summary>
internal struct WxkCatalogSink;

/// <summary>The callbacks every managed translations loader calls, as the shim's wxk_TranslationsLoaderCallbacks lays them out.</summary>
internal unsafe struct WxkTranslationsLoaderCallbacks {
	public delegate* unmanaged[Cdecl]<void*, WxkString*, WxkString*, WxkCatalogSink*, void> LoadCatalog;
	public delegate* unmanaged[Cdecl]<void*, WxkString*, WxkStringArray*, void> AvailableTranslations;
	public delegate* unmanaged[Cdecl]<void*, void> OnFree;
}

/// <summary>The callbacks every managed preferences page calls, as the shim's wxk_PreferencesPageCallbacks lays them out.</summary>
internal unsafe struct WxkPreferencesPageCallbacks {
	public delegate* unmanaged[Cdecl]<void*, WxkWindow*, WxkWindow*> CreateWindow;
	public delegate* unmanaged[Cdecl]<void*, void> OnFree;
}

/// <summary>A wxPreferencesEditor.</summary>
internal struct WxkPreferencesEditor;

/// <summary>A language, as the shim's wxk_LanguageInfo lays it out.</summary>
internal unsafe struct WxkLanguageInfo {
	public int Language;
	public WxkString* CanonicalName;
	public WxkString* LocaleTag;
	public WxkString* Description;
	public WxkString* DescriptionNative;
	public int LayoutDirection;
}

/// <summary>What an About box shows, as the shim's wxk_AboutInfo lays it out.</summary>
internal unsafe struct WxkAboutInfo {
	public WxkString* Name;
	public WxkString* Version;
	public WxkString* LongVersion;
	public WxkString* Description;
	public WxkString* Copyright;
	public WxkString* License;
	public WxkString* WebSite;
	public WxkString* WebSiteDescription;
	public WxkStringArray* Developers;
	public WxkStringArray* DocWriters;
	public WxkStringArray* Artists;
	public WxkStringArray* Translators;
	public WxkObject* Icon;
}

/// <summary>A wxMenu.</summary>
internal struct WxkMenu;

/// <summary>A wxMenuItem.</summary>
internal struct WxkMenuItem;

/// <summary>A wxEvent, or any class derived from it. Only valid while its handlers run.</summary>
internal struct WxkEvent;

/// <summary>A wxClassInfo, which lives as long as the program.</summary>
internal struct WxkClassInfo;

/// <summary>
/// Text the shim hands out, as the shim's wxk_String lays it out: its length, and then its UTF-16
/// text in the same block. Freed with <see cref="WxKitNative.StringFree"/>.
/// </summary>
internal struct WxkString {
	public nuint Length;
}

/// <summary>A wxColour's channels, and whether it is set, as the shim passes them.</summary>
internal readonly record struct WxkColor(byte Red, byte Green, byte Blue, byte Alpha, byte Valid);

/// <summary>A text control's style, as the shim's wxk_TextStyle lays it out.</summary>
internal struct WxkTextStyle {
	public uint Set;
	public WxkColor Foreground;
	public WxkColor Background;
	public WxkColor UnderlineColor;
	public int FontSize;
	public int FontWeight;
	public int FontStyle;
	public int Underline;
	public byte Strikethrough;
	public int Alignment;
	public int LeftIndent;
	public int LeftSubIndent;
	public int RightIndent;
}

/// <summary>A range of a text control and the index of its style, as the shim's wxk_TextStyleRange lays it out.</summary>
internal readonly record struct WxkTextStyleRange(long Start, long End, uint Style);

/// <summary>An item of a jump list, as the shim's wxk_JumpListItem lays it out, its strings as offsets and lengths into one text.</summary>
internal struct WxkJumpListItem {
	public int Category;
	public int Type;
	public int IconIndex;
	public int Title;
	public int TitleLength;
	public int Path;
	public int PathLength;
	public int Arguments;
	public int ArgumentsLength;
	public int Tooltip;
	public int TooltipLength;
	public int IconPath;
	public int IconPathLength;
}

/// <summary>A wxDateTime's parts, in local time, and whether it is set, as the shim passes them.</summary>
internal readonly record struct WxkDateTime(int Year, int Month, int Day, int Hour, int Minute, int Second, int Millisecond, byte Valid);

/// <summary>A list of ints or item ids, freed with <see cref="WxKitNative.NumbersFree"/>.</summary>
internal struct WxkNumbers;

/// <summary>A wxArrayString, freed with <see cref="WxKitNative.StringArrayFree"/>.</summary>
internal struct WxkStringArray;

/// <summary>A list of windows, freed with <see cref="WxKitNative.WindowListFree"/>.</summary>
internal struct WxkWindowList;

/// <summary>A wxVariant, freed with <see cref="WxKitNative.VariantFree"/>.</summary>
internal struct WxkVariant;

/// <summary>A wxVector of wxVariant, freed with <see cref="WxKitNative.VariantListFree"/>.</summary>
internal struct WxkVariantList;

/// <summary>A wxDataViewModel, which is reference counted.</summary>
internal struct WxkDataViewModel;

/// <summary>The wxDataViewItemArray a model fills with an item's children.</summary>
internal struct WxkDataViewItems;

/// <summary>What wxWidgets logs while it's kept, as the shim's wxk::LogCapture.</summary>
internal struct WxkLogCapture;

/// <summary>The wxDataViewItemAttr a model fills in with a cell's look.</summary>
internal struct WxkDataViewItemAttr;

/// <summary>The types of value a wxVariant crosses with, as the shim numbers them.</summary>
internal enum WxkVariantType {
	Null = 0,
	String = 1,
	Bool = 2,
	Long = 3,
	Double = 4,
	Bitmap = 5,
	Icon = 6,
	IconText = 7,
}

/// <summary>An accessible object, which its window owns.</summary>
internal struct WxkAccessible;

/// <summary>Clipboard content in several formats, which <see cref="WxKitNative.ClipboardSetContent"/> takes ownership of.</summary>
internal struct WxkClipboardContent;

/// <summary>Data a drag carries, which a drop target's handler reads while it runs.</summary>
internal struct WxkDropData;

/// <summary>The callbacks every drop target calls, as the shim's wxk_DropTargetCallbacks lays them out.</summary>
internal unsafe struct WxkDropTargetCallbacks {
	public delegate* unmanaged[Cdecl]<void*, int, int, int, int, int, char*, nuint, int> OnDrag;
	public delegate* unmanaged[Cdecl]<void*, void> OnLeave;
	public delegate* unmanaged[Cdecl]<void*, int, int, int, int, char*, nuint, WxkDropData*, int> OnDrop;
	public delegate* unmanaged[Cdecl]<void*, void> OnFree;
}

/// <summary>The standard clipboard formats, as the shim numbers them.</summary>
internal enum WxkClipboardFormat {
	Text = 0,
	Bitmap = 1,
	Files = 2,
	Html = 3,
}
