namespace WxKit.Tests;

public class ApplicationNamesTests {
	[Fact]
	public Task NamesTheApplication() => Gui.Run(() => {
		string defaultName = Application.Name;
		Assert.NotEmpty(defaultName);
		Assert.Equal(char.ToUpperInvariant(defaultName[0]) + defaultName[1..].ToLowerInvariant(), Application.DisplayName);
		Assert.Equal("", Application.VendorName);
		Assert.Equal("", Application.Id);
		try {
			Application.Id = "com.example.TextEditor";
			Assert.Equal("com.example.TextEditor", Application.Id);
			Application.Name = "com.example.TextEditor";
			Application.DisplayName = "Text Editor";
			Application.VendorName = "Example";
			Assert.Equal("com.example.TextEditor", Application.Name);
			Assert.Equal("Text Editor", Application.DisplayName);
			Assert.Equal("Example", Application.VendorName);
			// The vendor's display name is its name until it is set.
			Assert.Equal("Example", Application.VendorDisplayName);
			Application.VendorDisplayName = "Example Inc.";
			Assert.Equal("Example Inc.", Application.VendorDisplayName);
		} finally {
			Application.Id = "";
			Application.Name = "";
			Application.DisplayName = "";
			Application.VendorName = "";
			Application.VendorDisplayName = "";
		}
		Assert.Equal(defaultName, Application.Name);
		Assert.Equal("", Application.VendorDisplayName);
	});
}
