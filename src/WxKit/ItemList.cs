using System.Collections;
using WxKit.Interop;

namespace WxKit;

// A view of a control's items, which reads and changes the control itself.
internal sealed unsafe class ItemList(Control control) : IList<string>, IReadOnlyList<string> {
	public int Count => WxKitNative.ItemContainerGetCount(control.Native);

	public bool IsReadOnly => control is not IItemContainer;

	public string this[int index] {
		get {
			Check(index, Count);
			return NativeString.Take(WxKitNative.ItemContainerGetItem(control.Native, index));
		}
		set {
			ArgumentNullException.ThrowIfNull(value);
			_ = Container;
			Check(index, Count);
			fixed (char* text = value) WxKitNative.ItemContainerSetItem(control.Native, index, text, NativeString.Length(value));
		}
	}

	private IItemContainer Container => control as IItemContainer ?? throw new NotSupportedException($"A {control.GetType().Name}'s items can't be changed.");

	private IReadOnlyList<string> Snapshot => NativeStringArray.Take(WxKitNative.ItemContainerGetItems(control.Native));

	public void Add(string item) => Container.Append(item);

	public void Insert(int index, string item) {
		ArgumentNullException.ThrowIfNull(item);
		IItemContainer container = Container;
		Check(index, Count + 1);
		if (container.IsSorted) throw new InvalidOperationException("A sorted control puts its items in order itself. Use Add.");
		container.Insert(item, index);
	}

	public bool Remove(string item) {
		int index = IndexOf(item);
		if (index < 0) return false;
		RemoveAt(index);
		return true;
	}

	public void RemoveAt(int index) {
		IItemContainer container = Container;
		Check(index, Count);
		container.Delete(index);
	}

	public void Clear() {
		IItemContainer container = Container;
		// Its Clear empties its text too.
		string? text = container is ComboBox combo && !combo.Style.HasFlag(ComboBoxStyle.ReadOnly) ? combo.Value : null;
		container.Clear();
		if (!string.IsNullOrEmpty(text)) ((ComboBox)container).ChangeValue(text);
	}

	public bool Contains(string item) => IndexOf(item) >= 0;

	public int IndexOf(string item) {
		IReadOnlyList<string> items = Snapshot;
		for (int index = 0; index < items.Count; index++) {
			if (items[index] == item) return index;
		}
		return -1;
	}

	public void CopyTo(string[] array, int arrayIndex) => Snapshot.ToArray().CopyTo(array, arrayIndex);

	public IEnumerator<string> GetEnumerator() => Snapshot.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

	private static void Check(int index, int count) {
		ArgumentOutOfRangeException.ThrowIfNegative(index);
		ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, count);
	}
}
