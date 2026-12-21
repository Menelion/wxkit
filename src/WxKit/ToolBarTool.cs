using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using WxKit.Interop;

namespace WxKit;

// The toolbar deletes its tools silently, so it keeps each tool's managed object and marks it destroyed.
// A tool's own setters only change its record, so properties go through the toolbar.
public sealed unsafe partial class ToolBarTool {
	private readonly ToolBar _toolBar;
	private WxkToolBarTool* _native;
	private EventHandler<CommandEventArgs>? _click;

	internal ToolBarTool(ToolBar toolBar, WxkToolBarTool* native) {
		_toolBar = toolBar;
		_native = native;
	}

	/// <summary>Whether wxWidgets has deleted the tool, along with the toolbar or when the toolbar deleted it.</summary>
	public bool IsDisposed => _native is null;

	internal WxkToolBarTool* Native {
		get {
			Application.VerifyAccess();
			return _native is not null ? _native : throw new ObjectDisposedException(nameof(ToolBarTool), "wxWidgets has deleted this tool, along with the toolbar or when the toolbar deleted it.");
		}
	}

	/// <summary>The toolbar the tool is on.</summary>
	public ToolBar ToolBar {
		get {
			_ = Native;
			return _toolBar;
		}
	}

	/// <summary>Whether the tool can be used.</summary>
	public bool IsEnabled {
		get => WxKitNative.ToolBarGetToolEnabled(ToolBarNative, Id) != 0;
		set => WxKitNative.ToolBarEnableTool(ToolBarNative, Id, value ? (byte)1 : (byte)0);
	}

	/// <summary>Whether a check or radio tool is down.</summary>
	public bool IsToggled {
		get => WxKitNative.ToolBarGetToolState(ToolBarNative, Id) != 0;
		set => WxKitNative.ToolBarToggleTool(ToolBarNative, Id, value ? (byte)1 : (byte)0);
	}

	/// <summary>The tool's tooltip.</summary>
	public string ShortHelp {
		get => NativeString.Take(WxKitNative.ToolBarGetToolShortHelp(ToolBarNative, Id));
		set {
			ArgumentNullException.ThrowIfNull(value);
			fixed (char* text = value) WxKitNative.ToolBarSetToolShortHelp(ToolBarNative, Id, text, NativeString.Length(value));
		}
	}

	/// <summary>The tool's longer help, which a frame shows in its status bar.</summary>
	public string LongHelp {
		get => NativeString.Take(WxKitNative.ToolBarGetToolLongHelp(ToolBarNative, Id));
		set {
			ArgumentNullException.ThrowIfNull(value);
			fixed (char* text = value) WxKitNative.ToolBarSetToolLongHelp(ToolBarNative, Id, text, NativeString.Length(value));
		}
	}

	/// <summary>The tool's bitmap. Wraps GetNormalBitmap and SetToolNormalBitmap.</summary>
	public Bitmap? NormalBitmap {
		get => Bitmap.Take(WxKitNative.ToolBarToolBaseGetNormalBitmap(Native));
		[param: DisallowNull]
		set {
			ArgumentNullException.ThrowIfNull(value);
			WxKitNative.ToolBarSetToolNormalBitmap(ToolBarNative, Id, value.Native);
		}
	}

	/// <summary>The bitmap shown while the tool is disabled, or null for one made from its bitmap. Wraps GetDisabledBitmap and SetToolDisabledBitmap.</summary>
	public Bitmap? DisabledBitmap {
		get => Bitmap.Take(WxKitNative.ToolBarToolBaseGetDisabledBitmap(Native));
		set => WxKitNative.ToolBarSetToolDisabledBitmap(ToolBarNative, Id, value is null ? null : value.Native);
	}

	/// <summary>
	/// Raised when the user clicks the tool, or presses it with the keyboard. For a check or radio
	/// tool, <see cref="IsToggled"/> is its new state. The toolbar's
	/// <see cref="ToolBar.ToolClicked"/> is raised after it. Wraps wxEVT_TOOL.
	/// </summary>
	public event EventHandler<CommandEventArgs>? Click {
		add {
			ToolBar.BindToolClicks();
			_click += value;
		}
		remove {
			Application.VerifyAccess();
			_click -= value;
		}
	}

	internal bool RaiseClick(CommandEventArgs e) {
		if (_click is not EventHandler<CommandEventArgs> click) return false;
		click(this, e);
		return true;
	}

	private WxkWindow* ToolBarNative {
		get {
			_ = Native;
			return _toolBar.Native;
		}
	}

	internal static ToolBarTool? Wrap(WxkToolBarTool* native) {
		if (native is null) return null;
		ToolBar toolBar = ObjectRegistry.Wrap<ToolBar>(WxKitNative.ToolBarToolBaseGetToolBar(native)) ?? throw new InvalidOperationException("The tool is not on a toolbar WxKit knows.");
		return toolBar.ToolFor(native);
	}

	internal void MarkDestroyed() {
		_native = null;
		_click = null;
	}
}

public unsafe partial class ToolBar {
	/// <summary>
	/// Sets the menu a drop-down tool opens, which the toolbar then owns, in place of one it had,
	/// which is destroyed. Returns whether it could. Wraps SetDropdownMenu.
	/// </summary>
	public bool SetDropdownMenu(int id, Menu menu) {
		ArgumentNullException.ThrowIfNull(menu);
		if (WxKitNative.ToolBarSetDropdownMenu(Native, id, menu.Unowned) == 0) return false;
		menu.SetBelongsToWindow();
		return true;
	}

	private Dictionary<nint, ToolBarTool>? _tools;
	private ReadOnlyCollection<ToolBarTool>? _toolList;

	/// <summary>
	/// The tools, in order, separators and controls included, as they are now. Change them with
	/// members such as <see cref="AddTool"/>. Wraps GetToolsCount, GetToolByPos, and GetToolPos.
	/// </summary>
	public ReadOnlyCollection<ToolBarTool> Tools => _toolList ??= new(new IndexedList<ToolBarTool>(
		() => ToolCount,
		index => ToolBarTool.Wrap(WxKitNative.ToolBarGetToolByPos(Native, index))!));

	/// <summary>
	/// Adds a button after the other tools, whose <see cref="ToolBarTool.Click"/> says when it's
	/// clicked. Call <see cref="Realize"/> once the tools are added, to show them. Wraps AddTool.
	/// </summary>
	/// <param name="label">The button's text, which screen readers say, and which shows when the toolbar shows text.</param>
	/// <param name="bitmap">The button's bitmap.</param>
	/// <param name="shortHelp">The button's tooltip.</param>
	/// <param name="kind">Whether the button is a normal one, a check or radio button, which stays pressed, or one that drops down a menu.</param>
	/// <param name="disabledBitmap">The bitmap shown while the button is disabled, or null for one made from its bitmap.</param>
	/// <param name="longHelp">Longer help, which a frame shows in its status bar.</param>
	/// <param name="id">The tool's id, such as a <see cref="StandardId"/> a menu item shares. When left out, wxWidgets picks one.</param>
	public ToolBarTool AddTool(string label, Bitmap bitmap, string shortHelp = "", MenuItemKind kind = MenuItemKind.Normal, Bitmap? disabledBitmap = null, string longHelp = "", int id = StandardId.Any) => InsertTool(ToolCount, label, bitmap, shortHelp, kind, disabledBitmap, longHelp, id);

	/// <summary>Adds a button at <paramref name="position"/>, as <see cref="AddTool"/> adds one after the others. Wraps InsertTool.</summary>
	/// <param name="position">Where in <see cref="Tools"/> to add it.</param>
	/// <param name="label">The button's text, which screen readers say, and which shows when the toolbar shows text.</param>
	/// <param name="bitmap">The button's bitmap.</param>
	/// <param name="shortHelp">The button's tooltip.</param>
	/// <param name="kind">Whether the button is a normal one, a check or radio button, which stays pressed, or one that drops down a menu.</param>
	/// <param name="disabledBitmap">The bitmap shown while the button is disabled, or null for one made from its bitmap.</param>
	/// <param name="longHelp">Longer help, which a frame shows in its status bar.</param>
	/// <param name="id">The tool's id, such as a <see cref="StandardId"/> a menu item shares. When left out, wxWidgets picks one.</param>
	public ToolBarTool InsertTool(int position, string label, Bitmap bitmap, string shortHelp = "", MenuItemKind kind = MenuItemKind.Normal, Bitmap? disabledBitmap = null, string longHelp = "", int id = StandardId.Any) {
		ArgumentNullException.ThrowIfNull(label);
		ArgumentNullException.ThrowIfNull(bitmap);
		ArgumentNullException.ThrowIfNull(shortHelp);
		ArgumentNullException.ThrowIfNull(longHelp);
		ArgumentOutOfRangeException.ThrowIfNegative(position);
		ArgumentOutOfRangeException.ThrowIfGreaterThan(position, ToolCount);
		fixed (char* labelText = label)
		fixed (char* shortHelpText = shortHelp)
		fixed (char* longHelpText = longHelp) {
			WxkToolBarTool* tool = WxKitNative.ToolBarInsertTool(Native, (nuint)position, id, labelText, NativeString.Length(label), bitmap.Native, disabledBitmap is null ? null : disabledBitmap.Native, (int)kind, shortHelpText, NativeString.Length(shortHelp), longHelpText, NativeString.Length(longHelp));
			return ToolBarTool.Wrap(tool) ?? throw new InvalidOperationException("wxWidgets could not add the tool.");
		}
	}

	private EventHandler<CommandEventArgs>? _toolClicked;
	private bool _toolClicksBound;

	/// <summary>
	/// Raised when the user clicks any of the tools, whose id is the event's
	/// <see cref="NativeEventArgs.Id"/>, after the tool's own <see cref="ToolBarTool.Click"/>.
	/// Wraps wxEVT_TOOL.
	/// </summary>
	public event EventHandler<CommandEventArgs>? ToolClicked {
		add {
			BindToolClicks();
			_toolClicked += value;
		}
		remove {
			Application.VerifyAccess();
			_toolClicked -= value;
		}
	}

	internal void BindToolClicks() {
		if (_toolClicksBound) return;
		AddHandler(EventType.ToolBarToolClicked, StandardId.Any, StandardId.Any, OnToolClicked, this);
		_toolClicksBound = true;
	}

	private void OnToolClicked(object? sender, CommandEventArgs e) {
		bool handled = ToolBarTool.Wrap(WxKitNative.ToolBarFindById(Native, e.Id))?.RaiseClick(e) ?? false;
		if (_toolClicked is EventHandler<CommandEventArgs> clicked) clicked(this, e);
		else if (!handled) e.Skip();
	}

	private int ToolCount => checked((int)WxKitNative.ToolBarGetToolsCount(Native));

	/// <summary>Deletes the first tool with the id, which is then destroyed. Returns false when there is none.</summary>
	public bool DeleteTool(int toolId) {
		WxkToolBarTool* tool = WxKitNative.ToolBarFindById(Native, toolId);
		if (WxKitNative.ToolBarDeleteTool(Native, toolId) == 0) return false;
		Forget(tool);
		return true;
	}

	/// <summary>Deletes the tool at the position, which is then destroyed. Returns false when there is none.</summary>
	public bool DeleteToolByPosition(int position) {
		ArgumentOutOfRangeException.ThrowIfNegative(position);
		WxkToolBarTool* tool = WxKitNative.ToolBarGetToolByPos(Native, position);
		if (WxKitNative.ToolBarDeleteToolByPos(Native, (nuint)position) == 0) return false;
		Forget(tool);
		return true;
	}

	/// <summary>Deletes every tool, which are then destroyed.</summary>
	public void ClearTools() {
		WxKitNative.ToolBarClearTools(Native);
		MarkToolsDestroyed();
	}

	internal ToolBarTool ToolFor(WxkToolBarTool* native) {
		_tools ??= [];
		if (!_tools.TryGetValue((nint)native, out ToolBarTool? tool)) _tools[(nint)native] = tool = new ToolBarTool(this, native);
		return tool;
	}

	private protected override void OnDestroyed() {
		MarkToolsDestroyed();
		base.OnDestroyed();
	}

	private void Forget(WxkToolBarTool* native) {
		if (_tools is not null && _tools.Remove((nint)native, out ToolBarTool? tool)) tool.MarkDestroyed();
	}

	private void MarkToolsDestroyed() {
		if (_tools is null) return;
		foreach (ToolBarTool tool in _tools.Values) tool.MarkDestroyed();
		_tools = null;
	}
}
