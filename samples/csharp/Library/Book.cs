namespace Library;

internal sealed record Book {
	public required string Title { get; init; }

	public required string Author { get; init; }

	public required int Year { get; init; }

	public bool IsRead { get; init; }

	public bool Matches(string text) => Title.Contains(text, StringComparison.CurrentCultureIgnoreCase) || Author.Contains(text, StringComparison.CurrentCultureIgnoreCase);
}

internal enum BookColumn {
	Title,
	Author,
	Year,
	IsRead,
}
