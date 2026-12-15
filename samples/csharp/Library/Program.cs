using Library;
using WxKit;

bool smoke = args is ["--smoke"];
return Application.Run(() => {
	LibraryFrame frame = new();
	frame.Show();
	if (smoke) {
		Application.Post(() => {
			frame.Exercise();
			frame.Close(force: true);
		});
	}
});
