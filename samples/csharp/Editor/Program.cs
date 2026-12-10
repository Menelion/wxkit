using Editor;
using WxKit;

// A text editor, as a fuller example of WxKit than the Hello sample: menus with the platform's
// standard labels and shortcuts, files opened and saved without blocking the window, find and
// replace, and a prompt before unsaved changes are lost. A file named on the command line opens, as
// does one opened with the editor from Finder on macOS, whose bundle lists the files it opens.
// With --smoke, the editor makes a print preview, waits for it to lay out and draw a page, and
// closes, so CI can check that a published editor starts, prints, and ends cleanly.
bool smoke = args is ["--smoke"];
return Application.Run(() => {
	EditorFrame frame = new();
	frame.Show();
	Application.OpenFilesRequested += (_, e) => _ = frame.ConfirmAndOpenAsync(e.Paths[0]);
	if (smoke) {
		Application.Post(async () => {
			await frame.PreviewAndCloseAsync();
			frame.Close(force: true);
		});
	} else if (args is [string path]) {
		_ = frame.OpenAsync(path);
	}
});
