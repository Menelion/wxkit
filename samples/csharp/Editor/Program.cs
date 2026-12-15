using Editor;
using WxKit;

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
