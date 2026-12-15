using Scrapbook;
using WxKit;

bool smoke = args is ["--smoke"];
return Application.Run(() => {
	ScrapbookFrame frame = new();
	frame.Show();
	if (smoke) {
		Application.Post(() => {
			frame.Add(new TextSnippet { Text = "Copied by the smoke test" });
			frame.Copy();
			frame.Paste();
			if (frame.Snippets is not [TextSnippet first, TextSnippet second] || first != second) throw new InvalidOperationException("The snippet didn't come back from the clipboard.");
			frame.Close(force: true);
		});
	}
});
