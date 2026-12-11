namespace WxKit.Tests;

public class JumpListTests {
	[Fact]
	public Task SetsTheJumpList() => Gui.Run(() => {
		Assert.Equal(OperatingSystem.IsWindows(), JumpList.IsSupported);
		JumpList list = new() { ShowRecent = true };
		list.Tasks.Add(new JumpListTask("New window", "--new-window") { Description = "Opens another window" });
		list.Tasks.Add(JumpListItem.Separator);
		list.Tasks.Add(new JumpListTask("Help", "--help"));
		string file = Path.Combine(Path.GetTempPath(), "wxkit-jump-list.txt");
		File.WriteAllText(file, "a file");
		list.Categories.Add(new JumpListCategory("Pinned", [new JumpListFile(file)]));
		try {
			Assert.Equal(OperatingSystem.IsWindows(), list.Apply());
			JumpList.AddToRecent(file);
		} finally {
			Assert.Equal(OperatingSystem.IsWindows(), JumpList.Clear());
			File.Delete(file);
		}
	});

	[Fact]
	public void ComparesItemsByValue() {
		Assert.Equal(new JumpListTask("New", "--new"), new JumpListTask("New", "--new"));
		Assert.NotEqual(new JumpListTask("New", "--new"), new JumpListTask("New", "--old"));
		Assert.Same(JumpListItem.Separator, JumpListItem.Separator);
	}
}
