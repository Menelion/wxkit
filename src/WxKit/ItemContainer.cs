namespace WxKit;

/// <summary>
/// What the controls that hold a list of items share: <see cref="Choice"/>, <see cref="ComboBox"/>,
/// <see cref="ListBox"/>, and those derived from them, such as <see cref="CheckListBox"/>. Code
/// that fills or reads a list can take any of them. Wraps wxItemContainer, which each of them
/// derives from in wxWidgets, beside its window class.
/// </summary>
public interface IItemContainer {
	/// <summary>
	/// The items' text, in order. It shows the control's items as they are, and changing it
	/// changes them. To add an item with an object kept with it, use <see cref="Append(string, object?)"/>.
	/// </summary>
	IList<string> Items { get; }

	/// <summary>Whether the control keeps its items in alphabetical order, so that an item can only be added, not inserted at a position.</summary>
	bool IsSorted { get; }

	/// <summary>The index of the selected item, or -1 for none. Setting it raises no event.</summary>
	int SelectedIndex { get; set; }

	/// <summary>The selected item's text, or an empty string for none. Setting it selects the item with that text.</summary>
	string SelectedItem { get; set; }

	/// <summary>Adds an item at the end, and returns its index, which in a sorted control is where it sorted to.</summary>
	int Append(string item);

	/// <summary>Adds an item at the end, with an object the control keeps with it, and returns its index.</summary>
	int Append(string item, object? data);

	/// <summary>Adds items at the end, and returns the index of the last.</summary>
	int Append(IEnumerable<string> items);

	/// <summary>Adds an item before a position, and returns its index.</summary>
	int Insert(string item, int position);

	/// <summary>Adds an item before a position, with an object the control keeps with it, and returns its index.</summary>
	int Insert(string item, int position, object? data);

	/// <summary>Adds items before a position, and returns the index of the last.</summary>
	int Insert(IEnumerable<string> items, int position);

	/// <summary>Replaces every item.</summary>
	void Set(IEnumerable<string> items);

	/// <summary>Removes an item, and the object kept with it.</summary>
	void Delete(int index);

	/// <summary>Removes every item.</summary>
	void Clear();

	/// <summary>The index of the first item with a text, or -1 for none.</summary>
	int FindString(string text, bool caseSensitive = false);

	/// <summary>The object kept with an item, or null for none.</summary>
	object? GetItemData(int index);

	/// <summary>Keeps an object with an item, in place of any it had.</summary>
	void SetItemData(int index, object? data);
}

public partial class Choice : IItemContainer {
	private ItemList? _items;

	/// <inheritdoc/>
	public IList<string> Items => _items ??= new ItemList(this);
}

public partial class ComboBox : IItemContainer {
	private ItemList? _items;

	/// <inheritdoc/>
	public IList<string> Items => _items ??= new ItemList(this);
}

public partial class ListBox : IItemContainer {
	private ItemList? _items;

	/// <inheritdoc/>
	public IList<string> Items => _items ??= new ItemList(this);
}

public partial class ControlWithItems : IItemContainer {
	private ItemList? _items;

	/// <inheritdoc/>
	public IList<string> Items => _items ??= new ItemList(this);
}

public partial class RadioBox {
	private ItemList? _items;

	/// <summary>The buttons' labels, in order. Change one with <see cref="SetString"/>.</summary>
	public IReadOnlyList<string> Items => _items ??= new ItemList(this);
}
