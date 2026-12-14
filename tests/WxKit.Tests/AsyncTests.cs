namespace WxKit.Tests;

// The token canceled as an object is destroyed, and the progress dialog that runs asynchronous work.
public class AsyncTests {
	// The token is canceled as wxWidgets destroys the object, before Disposed is raised, and an
	// object already destroyed gives one canceled already.
	[Fact]
	public Task CancelsTheTokenOfADestroyedObject() => Gui.WithFrame(frame => {
		Button button = new(frame, "Go");
		CancellationToken token = button.DisposedToken;
		Assert.False(token.IsCancellationRequested);
		Assert.Equal(token, button.DisposedToken);
		List<string> order = [];
		token.Register(() => order.Add("token"));
		button.Disposed += (_, _) => order.Add("disposed");
		button.Destroy();
		Assert.Equal(["token", "disposed"], order);
		Assert.True(token.IsCancellationRequested);
		Assert.True(button.DisposedToken.IsCancellationRequested);
	});

	// Work an async handler awaited with the token ends without being reported when the window
	// goes, but another cancellation still is.
	[Fact]
	public Task KeepsQuietWhenWorkForADestroyedWindowStops() => Gui.WithFrame(async frame => {
		Button button = new(frame, "Go");
		bool stopped = false;
		bool finished = false;
		Application.Post(async () => {
			try {
				await Task.Delay(Timeout.Infinite, button.DisposedToken);
				finished = true;
			} finally {
				stopped = true;
			}
		});
		await Task.Delay(20);
		button.Destroy();
		await Gui.WaitUntil(() => stopped);
		await Task.Delay(20);
		Assert.False(finished);
		Assert.Empty(Gui.TakeUnhandled());

		Application.Post(() => button.DisposedToken.ThrowIfCancellationRequested());
		using CancellationTokenSource other = new();
		other.Cancel();
		Application.Post(() => other.Token.ThrowIfCancellationRequested());
		await Task.Delay(20);
		Exception error = Assert.Single(Gui.TakeUnhandled());
		Assert.Equal(other.Token, Assert.IsAssignableFrom<OperationCanceledException>(error).CancellationToken);
	});

	[Fact]
	public Task ShowsProgressWhileWorkRuns() => Gui.WithFrame(async frame => {
		List<bool> onGuiThread = [];
		bool finished = await ProgressDialog.RunAsync("Copying", "Starting", async (progress, cancellation) => {
			progress.Report(1);
			await Task.Run(() => progress.Report(new ProgressUpdate(2, "Copying two")), cancellation);
			progress.Report(new ProgressUpdate(null, "Still copying"));
			await Task.Delay(50, cancellation);
			onGuiThread.Add(Application.IsGuiThread);
		}, frame, 3);
		Assert.True(finished);
		Assert.Equal([true], onGuiThread);
		Assert.Empty(Gui.TakeUnhandled());
	});

	[Fact]
	public Task StopsProgressWhenCanceled() => Gui.WithFrame(async frame => {
		using CancellationTokenSource cancel = new();
		Application.Post(cancel.Cancel);
		Assert.False(await ProgressDialog.RunAsync("Copying", "Starting", (_, cancellation) => Task.Delay(Timeout.Infinite, cancellation), frame, cancellation: cancel.Token));

		// Destroying the parent destroys the dialog, which stops the work.
		Frame parent = new(frame, "Parent");
		Task<bool> running = ProgressDialog.RunAsync("Copying", "Starting", (_, cancellation) => Task.Delay(Timeout.Infinite, cancellation), parent);
		await Task.Delay(20);
		parent.Destroy();
		Assert.False(await running);

		// So does a dialog that only disables its parent, which is gone by the time the dialog goes.
		Frame other = new(frame, "Other parent");
		running = ProgressDialog.RunAsync("Copying", "Starting", (_, cancellation) => Task.Delay(Timeout.Infinite, cancellation), other, style: ProgressDialogStyle.CanAbort);
		await Task.Delay(20);
		other.Destroy();
		Assert.False(await running);

		InvalidOperationException error = await Assert.ThrowsAsync<InvalidOperationException>(() => ProgressDialog.RunAsync("Copying", "Starting", (_, _) => throw new InvalidOperationException("failed"), frame, cancellation: TestContext.Current.CancellationToken));
		Assert.Equal("failed", error.Message);
		Assert.Empty(Gui.TakeUnhandled());
	});
}
