using WxKit.Interop;

namespace WxKit;

public unsafe partial class FileHistory {
	private readonly List<(Menu Menu, nint Native)> _menus = [];

	// wxWidgets would go on changing a menu that has been destroyed.
	internal new WxkObject* Native {
		get {
			WxkObject* native = base.Native;
			for (int index = _menus.Count - 1; index >= 0; index--) {
				if (!_menus[index].Menu.IsDisposed) continue;
				WxKitNative.FileHistoryRemoveMenu(native, (WxkMenu*)_menus[index].Native);
				_menus.RemoveAt(index);
			}
			return native;
		}
	}

	/// <summary>
	/// Keeps the history's files on <paramref name="menu"/>, until it is destroyed or given to
	/// <see cref="RemoveMenu"/>. Files already in the history aren't added to it, which
	/// <see cref="AddFilesToMenu(Menu)"/> does. Wraps UseMenu.
	/// </summary>
	public void UseMenu(Menu menu) {
		ArgumentNullException.ThrowIfNull(menu);
		WxKitNative.FileHistoryUseMenu(Native, menu.Native);
		if (!_menus.Exists(used => used.Menu == menu)) _menus.Add((menu, (nint)menu.Native));
	}

	/// <summary>Stops keeping the files on <paramref name="menu"/>, which keeps the ones it has. Wraps RemoveMenu.</summary>
	public void RemoveMenu(Menu menu) {
		ArgumentNullException.ThrowIfNull(menu);
		WxKitNative.FileHistoryRemoveMenu(Native, menu.Native);
		_menus.RemoveAll(used => used.Menu == menu);
	}

	/// <summary>
	/// The files in the history, the most recent first, as the menus show them. Keep them where the
	/// application keeps its settings when it closes, and set them back when it starts, which puts
	/// them on the menus given to <see cref="UseMenu"/>. Setting keeps the first
	/// <see cref="MaxFiles"/> of them, and the first of each that is given twice. An empty list
	/// clears the history.
	/// </summary>
	/// <example>
	/// <code>
	/// history.Files = settings.RecentFiles;
	/// // and as the application closes:
	/// settings.RecentFiles = [.. history.Files];
	/// </code>
	/// </example>
	public IReadOnlyList<string> Files {
		get {
			int count = Count;
			string[] files = new string[count];
			for (int index = 0; index < count; index++) files[index] = GetHistoryFile(index);
			return files;
		}
		set {
			ArgumentNullException.ThrowIfNull(value);
			List<string> files = [];
			foreach (string file in value) {
				ArgumentNullException.ThrowIfNull(file, nameof(value));
				if (files.Count == MaxFiles) break;
				if (file.Length > 0 && !files.Contains(file, StringComparer.Ordinal)) files.Add(file);
			}
			while (Count > 0) RemoveFileFromHistory(Count - 1);
			// Each added file goes first, so add the oldest first.
			for (int index = files.Count - 1; index >= 0; index--) AddFileToHistory(files[index]);
		}
	}
}
