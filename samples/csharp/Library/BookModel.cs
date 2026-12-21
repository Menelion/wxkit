using System.Globalization;
using WxKit;

namespace Library;

internal sealed class BookModel(Func<IReadOnlyList<Book>> shown, Action<int, bool> markRead) : DataViewVirtualListModel(0) {
	protected override object? GetValue(int row, int column) {
		Book book = shown()[row];
		return (BookColumn)column switch {
			BookColumn.Title => book.Title,
			BookColumn.Author => book.Author,
			BookColumn.Year => book.Year.ToString(CultureInfo.CurrentCulture),
			BookColumn.IsRead => book.IsRead,
			_ => null,
		};
	}

	// Returning true makes the view refresh the row itself.
	protected override bool SetValue(int row, int column, object? value) {
		if ((BookColumn)column != BookColumn.IsRead || value is not bool read) return false;
		markRead(row, read);
		return true;
	}
}
