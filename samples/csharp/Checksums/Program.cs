using Checksums;
using WxKit;

bool smoke = args is ["--smoke"];
return Application.Run(() => {
	ChecksumsFrame frame = new();
	frame.Show();
	if (smoke) {
		Application.Post(async () => {
			await frame.ComputeAsync(AppContext.BaseDirectory);
			if (frame.ResultCount == 0) throw new InvalidOperationException("No checksums were computed.");
			frame.Close(force: true);
		});
	}
});
