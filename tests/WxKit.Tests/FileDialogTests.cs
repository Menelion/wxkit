namespace WxKit.Tests;

public class FileDialogTests {
	private static readonly string Recent = Environment.GetFolderPath(Environment.SpecialFolder.Recent);

	[Fact]
	public Task KeepsChosenFilesAndFoldersOutOfRecentDocumentsWhenAskedOnWindows() => Gui.WithFrame(async frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows' dialogs add what is chosen to a list of recent documents.");
		// Not in the temporary folder, whose files the shell never lists as recent.
		string id = Guid.NewGuid().ToString("N");
		string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WxKit.Tests", id);
		string keptFile = Path.Combine(folder, $"kept-{id}.txt");
		string listedFile = Path.Combine(folder, $"listed-{id}.txt");
		string keptFolder = Path.Combine(folder, $"kept-{id}");
		string listedFolder = Path.Combine(folder, $"listed-{id}");
		string[] chosen = [keptFile, listedFile, keptFolder, listedFolder];
		Directory.CreateDirectory(keptFolder);
		Directory.CreateDirectory(listedFolder);
		File.WriteAllText(keptFile, "kept");
		File.WriteAllText(listedFile, "listed");
		try {
			// Those kept out are chosen first: once the others are listed, they would be too.
			await Choose(new FileDialog(frame, "Kept file", style: FileDialogStyle.Open | FileDialogStyle.NoAddToRecent), "Kept file", keptFile);
			await Choose(new DirDialog(frame, "Kept folder", style: DirDialogStyle.Default | DirDialogStyle.NoAddToRecent), "Kept folder", keptFolder);
			await Choose(new FileDialog(frame, "Listed file", style: FileDialogStyle.Open), "Listed file", listedFile);
			await Choose(new DirDialog(frame, "Listed folder"), "Listed folder", listedFolder);
			Assert.SkipUnless(await IsListedAsRecent(listedFile), "The shell keeps no list of recent documents here, so there is nothing to keep out of it.");
			Assert.True(await IsListedAsRecent(listedFolder));
			Assert.False(await IsListedAsRecent(keptFile, TimeSpan.Zero));
			Assert.False(await IsListedAsRecent(keptFolder, TimeSpan.Zero));
		} finally {
			foreach (string path in chosen) File.Delete(Shortcut(path));
			JumpList.Clear();
			Directory.Delete(folder, recursive: true);
		}
	}, TimeSpan.FromSeconds(60));

	private static async Task Choose(Dialog dialog, string title, string path) {
		using (dialog) {
			Task typing = Task.Run(() => Win32.ChooseInSystemDialog(title, path));
			int result = dialog.ShowModal();
			await typing;
			Assert.Equal(StandardId.Ok, result);
			Assert.Equal(path, dialog is FileDialog file ? file.Path : ((DirDialog)dialog).Path);
		}
	}

	// The shell adds the shortcut a moment after the dialog closes.
	private static async Task<bool> IsListedAsRecent(string path, TimeSpan? wait = null) {
		DateTime deadline = DateTime.UtcNow + (wait ?? TimeSpan.FromSeconds(10));
		while (!File.Exists(Shortcut(path))) {
			if (DateTime.UtcNow >= deadline) return false;
			await Task.Delay(100);
		}
		return true;
	}

	private static string Shortcut(string path) => Path.Combine(Recent, Path.GetFileName(path) + ".lnk");
}
