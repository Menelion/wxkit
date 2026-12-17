using WxKit.Interop;

namespace WxKit;

/// <summary>
/// A menu, on a menu bar or inside another menu, or shown on its own by
/// <see cref="Window.PopupMenu(Menu, Point?)"/>. Wraps wxMenu. A menu bar or a menu owns a menu
/// appended to it, and destroys it, as a toolbar does a menu one of its tools drops down, so a
/// menu can only be on one of them. A menu on none is the application's, to dispose.
/// </summary>
public sealed unsafe partial class Menu : EvtHandler, IDisposable {
	// Never pruned: only a FileHistory removes items, and MenuItem checks for that.
	private readonly Dictionary<nint, MenuItem> _items = [];
	private bool _belongsToWindow;
	private bool _isClosing;

	/// <summary>Creates an empty menu, to append items to.</summary>
	public Menu() : base(Create()) {
	}

	internal Menu(WxkMenu* native) : base((WxkEvtHandler*)native) {
	}

	internal WxkMenu* Native => (WxkMenu*)Handle;

	/// <summary>
	/// Adds an item. With a standard id, such as <see cref="StandardId.Exit"/>, and no text, the item
	/// gets the platform's standard text, and on macOS goes where the platform puts it. A tab in the
	/// text starts its keyboard shortcut, as in "&amp;Open\tCtrl+O".
	/// </summary>
	public MenuItem Append(int id, string text = "", string help = "", MenuItemKind kind = MenuItemKind.Normal) {
		ArgumentNullException.ThrowIfNull(text);
		ArgumentNullException.ThrowIfNull(help);
		fixed (char* itemText = text)
		fixed (char* helpText = help) {
			return Item(WxKitNative.MenuAppendIntStringStringMenuItemKind(Native, id, itemText, NativeString.Length(text), helpText, NativeString.Length(help), (int)kind));
		}
	}

	/// <summary>Adds a line between the items before it and those after it.</summary>
	public MenuItem AppendSeparator() => Item(WxKitNative.MenuAppendSeparator(Native));

	/// <summary>Adds a submenu, which this menu then owns, as an item that opens it.</summary>
	public MenuItem AppendSubMenu(Menu submenu, string text, string help = "") {
		ArgumentNullException.ThrowIfNull(submenu);
		ArgumentNullException.ThrowIfNull(text);
		ArgumentNullException.ThrowIfNull(help);
		for (Menu? menu = this; menu is not null; menu = ObjectRegistry.Wrap<Menu>(WxKitNative.MenuGetParent(menu.Native))) {
			if (menu == submenu) throw new ArgumentException("A menu cannot contain itself.", nameof(submenu));
		}
		fixed (char* itemText = text)
		fixed (char* helpText = help) {
			return Item(WxKitNative.MenuAppendSubMenu(Native, submenu.Unowned, itemText, NativeString.Length(text), helpText, NativeString.Length(help)));
		}
	}

	/// <summary>How many items the menu has, separators and submenus included, but not the items of its submenus.</summary>
	public int ItemCount => checked((int)WxKitNative.MenuGetMenuItemCount(Native));

	/// <summary>The menu's items, in order, separators and submenus included, as <see cref="Append"/> returned them.</summary>
	public IReadOnlyList<MenuItem> Items {
		get {
			WxkMenu* native = Native;
			int count = checked((int)WxKitNative.MenuGetMenuItemCount(native));
			MenuItem[] items = new MenuItem[count];
			for (int position = 0; position < count; position++) items[position] = Item(WxKitNative.MenuFindItemByPosition(native, (nuint)position));
			return items;
		}
	}

	/// <summary>The item with an id, on this menu or in one of its submenus, or null when there is none.</summary>
	public MenuItem? FindItem(int id) {
		WxkMenuItem* found = WxKitNative.MenuFindItem(Native, id);
		return found is null ? null : ItemOf(found);
	}

	/// <summary>
	/// The item with a label, on this menu or in one of its submenus, or null when there is none.
	/// The labels are compared without their accelerator's ampersand and their shortcut, so "Open"
	/// finds "&amp;Open\tCtrl+O". A submenu's item comes before a later item of this menu with the
	/// same label, and a submenu is found by its own label too.
	/// </summary>
	public MenuItem? FindItem(string label) {
		ArgumentNullException.ThrowIfNull(label);
		WxkMenu* native = Native;
		WxkMenuItem* found;
		// By item, not id, since items can share an id.
		fixed (char* text = label) found = WxKitNative.MenuFindItemByLabel(native, text, NativeString.Length(label));
		return found is null ? null : ItemOf(found);
	}

	internal MenuItem Item(WxkMenuItem* native) {
		if (native is null) throw new InvalidOperationException("wxWidgets could not add the menu item.");
		if (!_items.TryGetValue((nint)native, out MenuItem? item) || item.Id != WxKitNative.MenuItemGetId(native)) _items[(nint)native] = item = new MenuItem(this, native);
		return item;
	}

	private MenuItem ItemOf(WxkMenuItem* native) => (ObjectRegistry.Wrap<Menu>(WxKitNative.MenuItemGetMenu(native)) ?? this).Item(native);

	private bool IsOwned => _belongsToWindow || WxKitNative.MenuIsAttached(Native) != 0 || WxKitNative.MenuGetParent(Native) is not null;

	// For what is about to own the menu: wxWidgets would let two own it, and destroy it twice.
	internal WxkMenu* Unowned => !IsOwned ? Native : throw new InvalidOperationException("The menu already belongs to a menu bar, another menu, or a window.");

	// A toolbar and a window's system menu don't show in the native menu.
	internal void SetBelongsToWindow() => _belongsToWindow = true;

	/// <summary>
	/// Frees the menu, if nothing owns it, such as one made to pop up. A menu on a menu bar, in
	/// another menu, or a window's own stays, since its owner destroys it. A menu that is popped up,
	/// as it is while a handler of its items runs, is freed once it has closed.
	/// </summary>
	public void Dispose() {
		if (IsDisposed) return;
		Application.VerifyAccess();
		if (IsOwned || _isClosing) return;
		if (IsPoppingUp()) {
			DisposeOnceClosed();
			return;
		}
		WxKitNative.ObjectFree((WxkObject*)Native);
	}

	private bool IsPoppingUp() => WxKitNative.MenuIsPoppingUp(Native) != 0;

	private static WxkEvtHandler* Create() {
		Application.VerifyAccess();
		return (WxkEvtHandler*)WxKitNative.MenuNewDefault();
	}
}

// Apart, as an unsafe class can't await.
public sealed partial class Menu {
	// wxWidgets tells no one that it is done with the menu, which is after the handlers run.
	private async void DisposeOnceClosed() {
		_isClosing = true;
		while (!IsDisposed && IsPoppingUp()) await Task.Delay(10);
		_isClosing = false;
		Dispose();
	}
}

/// <summary>
/// An item on a menu. Wraps wxMenuItem. Its menu owns it, and destroys it with itself, after which
/// its members throw <see cref="ObjectDisposedException"/>, as they do once a
/// <see cref="FileHistory"/> has removed it.
/// </summary>
public sealed unsafe class MenuItem {
	private readonly Menu _menu;
	private readonly WxkMenuItem* _native;

	internal MenuItem(Menu menu, WxkMenuItem* native) {
		_menu = menu;
		_native = native;
		Id = WxKitNative.MenuItemGetId(native);
	}

	private WxkMenuItem* Native {
		get {
			Application.VerifyAccess();
			if (_menu.IsDisposed) throw new ObjectDisposedException(nameof(MenuItem), "wxWidgets has destroyed this item, along with its menu.");
			return WxKitNative.MenuHasItem(_menu.Native, _native, Id) != 0 ? _native : throw new ObjectDisposedException(nameof(MenuItem), "wxWidgets has removed this item from its menu, and destroyed it.");
		}
	}

	/// <summary>The menu the item is on.</summary>
	public Menu Menu => _menu;

	/// <summary>The item's id, which wxWidgets picks when the item was added with <see cref="StandardId.Any"/>.</summary>
	public int Id { get; }

	/// <summary>What kind of item it is: normal, check, or radio, or a separator. Wraps GetKind.</summary>
	public MenuItemKind Kind => (MenuItemKind)WxKitNative.MenuItemGetKind(Native);

	/// <summary>Whether the item can be checked, which a check or radio item can. Wraps IsCheckable.</summary>
	public bool IsCheckable => WxKitNative.MenuItemIsCheckable(Native) != 0;

	/// <summary>Whether the item is a radio item, one of a group of which one is checked. Wraps IsRadio.</summary>
	public bool IsRadio => WxKitNative.MenuItemIsRadio(Native) != 0;

	/// <summary>Whether the item is a line between items, which can't be chosen.</summary>
	public bool IsSeparator => WxKitNative.MenuItemIsSeparator(Native) != 0;

	/// <summary>The menu the item opens, or null when it opens none.</summary>
	public Menu? SubMenu => ObjectRegistry.Wrap<Menu>(WxKitNative.MenuItemGetSubMenu(Native));

	/// <summary>Whether the user can choose the item. A disabled one is grayed out, and screen readers say it is unavailable.</summary>
	public bool IsEnabled {
		get => WxKitNative.MenuItemIsEnabled(Native) != 0;
		set => WxKitNative.MenuItemEnable(Native, value ? (byte)1 : (byte)0);
	}

	/// <summary>Whether a check or radio item is checked.</summary>
	public bool IsChecked {
		get => WxKitNative.MenuItemIsChecked(Native) != 0;
		set => WxKitNative.MenuItemCheck(Native, value ? (byte)1 : (byte)0);
	}

	/// <summary>The item's text, with its accelerator's ampersand, and its shortcut after a tab.</summary>
	public string Label {
		get => NativeString.Take(WxKitNative.MenuItemGetItemLabel(Native));
		set {
			ArgumentNullException.ThrowIfNull(value);
			WxkMenuItem* native = Native;
			fixed (char* text = value) WxKitNative.MenuItemSetItemLabel(native, text, NativeString.Length(value));
		}
	}

	/// <summary>What a frame's status bar says of the item while it is highlighted.</summary>
	public string Help {
		get => NativeString.Take(WxKitNative.MenuItemGetHelp(Native));
		set {
			ArgumentNullException.ThrowIfNull(value);
			WxkMenuItem* native = Native;
			fixed (char* text = value) WxKitNative.MenuItemSetHelp(native, text, NativeString.Length(value));
		}
	}

	/// <summary>Raised when the user chooses the item.</summary>
	public event EventHandler<CommandEventArgs>? Click {
		add => Menu.AddHandler(EventType.MenuItemClick, Id, Id, value, this);
		remove => Menu.RemoveHandler(EventType.MenuItemClick, Id, Id, value, this);
	}
}

public unsafe partial class MenuBar {
	/// <summary>Adds a menu after the others, which the menu bar then owns. Wraps Append.</summary>
	public bool Append(Menu menu, string title) {
		ArgumentNullException.ThrowIfNull(menu);
		ArgumentNullException.ThrowIfNull(title);
		fixed (char* text = title) return WxKitNative.MenuBarAppend(Native, menu.Unowned, text, NativeString.Length(title)) != 0;
	}

	/// <summary>Adds a menu at <paramref name="position"/>, which the menu bar then owns. Wraps Insert.</summary>
	public bool Insert(int position, Menu menu, string title) {
		ArgumentNullException.ThrowIfNull(menu);
		ArgumentNullException.ThrowIfNull(title);
		fixed (char* text = title) return WxKitNative.MenuBarInsert(Native, checked((nuint)position), menu.Unowned, text, NativeString.Length(title)) != 0;
	}

	/// <summary>
	/// Puts a menu in place of the one at <paramref name="position"/>, and returns the replaced one,
	/// which is then the application's, to dispose. Wraps Replace.
	/// </summary>
	public Menu? Replace(int position, Menu menu, string title) {
		ArgumentNullException.ThrowIfNull(menu);
		ArgumentNullException.ThrowIfNull(title);
		fixed (char* text = title) return ObjectRegistry.Wrap<Menu>(WxKitNative.MenuBarReplace(Native, checked((nuint)position), menu.Unowned, text, NativeString.Length(title)));
	}

	/// <summary>The item with an id, in any of the menu bar's menus, or null when there is none. Wraps FindItem.</summary>
	public MenuItem? FindItem(int id) {
		WxkMenuItem* found = WxKitNative.MenuBarFindItem(Native, id);
		return found is null ? null : ObjectRegistry.Wrap<Menu>(WxKitNative.MenuItemGetMenu(found))?.Item(found);
	}
}
