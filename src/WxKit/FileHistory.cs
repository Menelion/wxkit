namespace WxKit;

public partial class FileHistory {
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
			// Each file added goes first, so the oldest is added first.
			for (int index = files.Count - 1; index >= 0; index--) AddFileToHistory(files[index]);
		}
	}
}
