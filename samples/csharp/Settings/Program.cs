using Settings;
using WxKit;

bool smoke = args is ["--smoke"];
return Application.Run(() => {
	AppSettings settings = AppSettings.Load(AppSettings.DefaultPath);
	// Set the locale and language before making any window.
	UILocale.UseDefault();
	Languages.Use(settings.Language);
	MainFrame frame = new(settings);
	frame.Show();
	if (smoke) {
		Application.Post(() => {
			frame.OpenAndCancelSettings();
			frame.Close(force: true);
		});
	}
});
