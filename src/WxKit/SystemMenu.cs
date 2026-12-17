using WxKit.Interop;

namespace WxKit;

public unsafe partial class TopLevelWindow {
	/// <summary>
	/// The window's system menu on Windows, which its icon and Alt+Space open, to add items of the
	/// application's own to, such as "Always on top", or null elsewhere. Windows only reports an
	/// item whose id is a multiple of 16, so give each one such an id, from
	/// <see cref="SystemMenuId"/>, rather than letting the menu choose one. Then its
	/// <see cref="MenuItem.Click"/> is raised as for any menu item. The window owns the menu, and
	/// Windows' own items in it can't be changed. Wraps MSWGetSystemMenu.
	/// </summary>
	/// <example>
	/// <code>
	/// if (frame.SystemMenu is Menu menu) {
	///     menu.AppendSeparator();
	///     menu.Append(TopLevelWindow.SystemMenuId(1), "Always on top", kind: MenuItemKind.Check).Click += (_, e) =&gt; ...;
	/// }
	/// </code>
	/// </example>
	public Menu? SystemMenu {
		get {
			Menu? menu = ObjectRegistry.Wrap<Menu>(WxKitNative.TopLevelWindowMSWGetSystemMenu(Native));
			menu?.SetBelongsToWindow();
			return menu;
		}
	}

	/// <summary>
	/// An id for an item of a <see cref="SystemMenu"/>: the <paramref name="number"/>th multiple of
	/// 16, as Windows needs, from 1 to 3839, which keeps it below 0xF000, where the ids of Windows'
	/// own items begin.
	/// </summary>
	public static int SystemMenuId(int number) {
		ArgumentOutOfRangeException.ThrowIfLessThan(number, 1);
		ArgumentOutOfRangeException.ThrowIfGreaterThan(number, 3839);
		return number * 16;
	}
}
