using WxKit.Interop;

namespace WxKit;

internal static unsafe class NativeNumbers {
	internal static int[] TakeInts(WxkNumbers* numbers) {
		long[] values = Take<long>(numbers);
		int[] result = new int[values.Length];
		for (int index = 0; index < values.Length; index++) result[index] = checked((int)values[index]);
		return result;
	}

	internal static TreeItemId[] TakeTreeItems(WxkNumbers* numbers) => Take<TreeItemId>(numbers);

	internal static DataViewItem[] TakeDataViewItems(WxkNumbers* numbers) => Take<DataViewItem>(numbers);

	internal static TreeListItem[] TakeTreeListItems(WxkNumbers* numbers) => Take<TreeListItem>(numbers);

	internal static long[] From(IEnumerable<int> values) => [.. values.Select(static value => (long)value)];

	internal static long[] From(IEnumerable<DataViewItem> items) => [.. items.Select(static item => (long)item.Value)];

	private static T[] Take<T>(WxkNumbers* numbers) where T : unmanaged {
		if (sizeof(T) != sizeof(long)) throw new InvalidOperationException($"{typeof(T)} is not 64 bits.");
		if (numbers is null) return [];
		try {
			T[] values = new T[checked((int)WxKitNative.NumbersGetCount(numbers))];
			fixed (T* data = values) WxKitNative.NumbersCopyTo(numbers, (long*)data);
			return values;
		} finally {
			WxKitNative.NumbersFree(numbers);
		}
	}
}
