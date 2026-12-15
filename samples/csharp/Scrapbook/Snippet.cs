using WxKit;

namespace Scrapbook;

internal abstract record Snippet {
	public abstract string Describe();

	public abstract ClipboardContent ToContent();

	public static Snippet? FromClipboard() {
		if (Clipboard.HasFiles && Clipboard.GetFiles() is [_, ..] files) return new FilesSnippet { Files = files };
		if (Clipboard.HasText && Clipboard.GetText() is { Length: > 0 } text) return new TextSnippet { Text = text };
		return null;
	}
}

internal sealed record TextSnippet : Snippet {
	public required string Text { get; init; }

	public override string Describe() {
		string line = Text.Split('\n')[0].Trim();
		return line.Length > 60 ? line[..60] + "..." : line;
	}

	public override ClipboardContent ToContent() => new() { Text = Text };
}

internal sealed record FilesSnippet : Snippet {
	public required IReadOnlyList<string> Files { get; init; }

	public override string Describe() => Files.Count == 1 ? $"File: {Path.GetFileName(Files[0])}" : $"{Files.Count} files: {string.Join(", ", Files.Select(Path.GetFileName))}";

	public override ClipboardContent ToContent() => new() { Files = Files, Text = string.Join(Environment.NewLine, Files) };
}
