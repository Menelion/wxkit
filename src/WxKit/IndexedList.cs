using System.Collections;
using System.Collections.ObjectModel;
using WxKit.Interop;

namespace WxKit;

// A view of what a native object gives by index, read as it is each time. Its length is fixed, like an array's.
internal sealed class IndexedList<T>(Func<int> count, Func<int, T> get, Action<int, T>? set = null) : IList<T>, IReadOnlyList<T> {
	public int Count => count();

	public bool IsReadOnly => set is null;

	public T this[int index] {
		get {
			Check(index);
			return get(index);
		}
		set {
			if (set is null) throw FixedLength();
			Check(index);
			set(index, value);
		}
	}

	public int IndexOf(T item) {
		int length = Count;
		for (int index = 0; index < length; index++) {
			if (EqualityComparer<T>.Default.Equals(get(index), item)) return index;
		}
		return -1;
	}

	public bool Contains(T item) => IndexOf(item) >= 0;

	public void CopyTo(T[] array, int arrayIndex) {
		ArgumentNullException.ThrowIfNull(array);
		foreach (T item in this) array[arrayIndex++] = item;
	}

	public IEnumerator<T> GetEnumerator() {
		for (int index = 0; index < Count; index++) yield return get(index);
	}

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

	void ICollection<T>.Add(T item) => throw FixedLength();

	void ICollection<T>.Clear() => throw FixedLength();

	bool ICollection<T>.Remove(T item) => throw FixedLength();

	void IList<T>.Insert(int index, T item) => throw FixedLength();

	void IList<T>.RemoveAt(int index) => throw FixedLength();

	private void Check(int index) {
		ArgumentOutOfRangeException.ThrowIfNegative(index);
		ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, Count);
	}

	private static NotSupportedException FixedLength() => new("This list can't be changed this way.");
}

public unsafe partial class BookCtrlBase {
	private IndexedList<Window>? _pages;

	/// <summary>The pages' windows, in order, as they are now. Change them with members such as <see cref="AddPage"/>. Wraps GetPageCount and GetPage.</summary>
	public IReadOnlyList<Window> Pages => _pages ??= new(
		() => checked((int)WxKitNative.BookCtrlBaseGetPageCount(Native)),
		index => ObjectRegistry.Wrap<Window>(WxKitNative.BookCtrlBaseGetPage(Native, (nuint)index))!);
}

public unsafe partial class DataViewCtrl {
	private ReadOnlyCollection<DataViewColumn>? _columnList;

	/// <summary>
	/// The columns, in the order they show in, as they are now. Change them with members such as
	/// <see cref="DeleteColumn"/>. Wraps GetColumnCount, GetColumn, and GetColumnPosition.
	/// </summary>
	public ReadOnlyCollection<DataViewColumn> Columns => _columnList ??= new(new IndexedList<DataViewColumn>(
		() => checked((int)WxKitNative.DataViewCtrlGetColumnCount(Native)),
		index => DataViewColumn.Wrap(WxKitNative.DataViewCtrlGetColumn(Native, (uint)index))!));
}

public unsafe partial class ListCtrl {
	private IndexedList<ListItem>? _columns;

	/// <summary>
	/// The columns of a report, in the order they were added, as they are now. Each time one is
	/// read, it's a new <see cref="ListItem"/> with the column's heading, alignment, width, and
	/// image, which changes nothing until it's given to <see cref="SetColumn"/>. Wraps
	/// GetColumnCount and GetColumn.
	/// </summary>
	public IReadOnlyList<ListItem> Columns => _columns ??= new(() => WxKitNative.ListCtrlGetColumnCount(Native), ReadColumn);

	/// <summary>The indexes of the selected items, in order. Wraps GetNextItem.</summary>
	public IReadOnlyList<int> SelectedIndices {
		get {
			List<int> selected = [];
			for (int item = GetNextItem(-1, ListNextItem.All, ListItemState.Selected); item >= 0; item = GetNextItem(item, ListNextItem.All, ListItemState.Selected)) selected.Add(item);
			return selected;
		}
	}

	private ListItem ReadColumn(int column) {
		ListItem info = new() { Mask = Everything };
		if (WxKitNative.ListCtrlGetColumn(Native, column, info.Native) != 0) return info;
		info.Dispose();
		throw new InvalidOperationException($"wxWidgets could not give column {column}.");
	}
}

public unsafe partial class MenuBar {
	private IndexedList<Menu>? _menus;

	/// <summary>The menus, in order, as they are now. Change them with members such as <see cref="Append"/>. Wraps GetMenuCount and GetMenu.</summary>
	public IReadOnlyList<Menu> Menus => _menus ??= new(
		() => checked((int)WxKitNative.MenuBarGetMenuCount(Native)),
		index => ObjectRegistry.Wrap<Menu>(WxKitNative.MenuBarGetMenu(Native, (nuint)index))!);
}

public unsafe partial class InfoBar {
	private IndexedList<int>? _buttonIds;

	/// <summary>The ids of the buttons, in order, as they are now. Change them with <see cref="AddButton"/> and <see cref="RemoveButton"/>. Wraps GetButtonCount and GetButtonId.</summary>
	public IReadOnlyList<int> ButtonIds => _buttonIds ??= new(
		() => checked((int)WxKitNative.InfoBarGetButtonCount(Native)),
		index => WxKitNative.InfoBarGetButtonId(Native, (nuint)index));
}

public unsafe partial class ColorData {
	// wxColourData::NUM_CUSTOM.
	private const int CustomColorCount = 16;

	private IndexedList<Color?>? _customColors;

	/// <summary>
	/// The 16 custom colors the dialog shows, each of which can be set, though none can be added or
	/// removed. Null is one that isn't set. Wraps GetCustomColour and SetCustomColour.
	/// </summary>
	public IList<Color?> CustomColors => _customColors ??= new(
		static () => CustomColorCount,
		index => WxKit.Color.FromNative(WxKitNative.ColorDataGetCustomColour(Native, index)),
		(index, color) => WxKitNative.ColorDataSetCustomColour(Native, index, WxKit.Color.ToNative(color)));
}
