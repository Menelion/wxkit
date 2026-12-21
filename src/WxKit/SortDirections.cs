using System.ComponentModel;
using WxKit.Interop;

namespace WxKit;

/// <summary>The arrow in a column's heading that says a <see cref="ListCtrl"/> is sorted by it.</summary>
/// <param name="Column">The column's index.</param>
/// <param name="Direction">Which way the list is sorted.</param>
public readonly record struct ListSortIndicator(int Column, ListSortDirection Direction = ListSortDirection.Ascending);

public unsafe partial class ListCtrl {
	/// <summary>
	/// The column whose heading shows an arrow that says the list is sorted by it, and which way, or
	/// null for none. It doesn't sort the list, which SortItems does. Wraps GetSortIndicator,
	/// ShowSortIndicator, and RemoveSortIndicator.
	/// </summary>
	public ListSortIndicator? SortIndicator {
		get => WxKitNative.ListCtrlGetSortIndicator(Native) is >= 0 and int column ? new ListSortIndicator(column, Directions.From(WxKitNative.ListCtrlIsAscendingSortIndicator(Native))) : null;
		set {
			if (value is ListSortIndicator indicator) {
				IndexCheck.ThrowIfOutside(indicator.Column, Columns.Count, nameof(value));
				WxKitNative.ListCtrlShowSortIndicator(Native, indicator.Column, Directions.IsAscending(indicator.Direction));
			} else {
				WxKitNative.ListCtrlRemoveSortIndicator(Native);
			}
		}
	}

	/// <summary>
	/// Which way to sort the list when the user clicks a column's heading: the other way when the
	/// list is sorted by that column already, and ascending otherwise. Wraps GetUpdatedAscendingSortIndicator.
	/// </summary>
	public ListSortDirection GetNextSortDirection(int column) => Directions.From(WxKitNative.ListCtrlGetUpdatedAscendingSortIndicator(Native, column));
}

public sealed unsafe partial class DataViewColumn {
	/// <summary>
	/// Which way the column sorts the data view. Setting it makes the column the one that sorts it.
	/// <see cref="IsSortKey"/> says whether it is. Wraps IsSortOrderAscending and SetSortOrder.
	/// </summary>
	public ListSortDirection SortDirection {
		get => Directions.From(WxKitNative.DataViewColumnIsSortOrderAscending(Native));
		set => WxKitNative.DataViewColumnSetSortOrder(Native, Directions.IsAscending(value));
	}
}

file static class Directions {
	public static ListSortDirection From(byte ascending) => ascending != 0 ? ListSortDirection.Ascending : ListSortDirection.Descending;

	public static byte IsAscending(ListSortDirection direction) => direction == ListSortDirection.Ascending ? (byte)1 : (byte)0;
}
