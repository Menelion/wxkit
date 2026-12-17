namespace WxKit.Tests;

public class SecretStoreTests {
	[Fact]
	public Task SavesLoadsAndDeletesASecret() => Gui.Run(() => {
		Assert.SkipUnless(SecretStore.IsAvailable, $"The system's secret store can't be used: {SecretStore.UnavailableReason}");
		string service = $"WxKit test {Guid.NewGuid():N}";
		try {
			Assert.False(SecretStore.TryLoad(service, out _, out _));
			SecretStore.Save(service, "ann", "pässwörd 🔑");
			Assert.True(SecretStore.TryLoad(service, out string? user, out string? secret));
			Assert.Equal(("ann", "pässwörd 🔑"), (user, secret));
			SecretStore.Save(service, "bob", "");
			Assert.True(SecretStore.TryLoad(service, out user, out secret));
			Assert.Equal(("bob", ""), (user, secret));
			Assert.True(SecretStore.Delete(service));
			Assert.False(SecretStore.TryLoad(service, out user, out secret));
			Assert.Null(user);
			Assert.False(SecretStore.Delete(service));
		} finally {
			if (SecretStore.IsAvailable) SecretStore.Delete(service);
		}
	});

	[Fact]
	public Task SaysWhyItCantBeUsed() => Gui.Run(() => {
		Assert.SkipUnless(OperatingSystem.IsLinux(), "Only Linux has no store in WxKit.");
		Assert.False(SecretStore.IsAvailable);
		Assert.False(string.IsNullOrEmpty(SecretStore.UnavailableReason));
		Assert.Throws<InvalidOperationException>(() => SecretStore.Save("WxKit test", "ann", "secret"));
		Assert.False(SecretStore.TryLoad("WxKit test", out _, out _));
	});
}
