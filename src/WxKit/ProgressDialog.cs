namespace WxKit;

// Shows a progress dialog while asynchronous work runs, which reports its progress through
// IProgress and is canceled through a token, as .NET's asynchronous APIs are.
public partial class ProgressDialog {
	/// <summary>
	/// Shows a progress dialog while <paramref name="work"/> runs, and closes it when the work
	/// ends. The task ends true when the work finishes, and false when it was canceled: by the
	/// dialog's Cancel button, which <see cref="ProgressDialogStyle.CanAbort"/> gives it, by the
	/// dialog or its parent being destroyed, or by <paramref name="cancellation"/>. The work is
	/// given a token that says so, and its <see cref="OperationCanceledException"/> for it ends the
	/// task false. Any other exception from the work ends the task with that exception.
	/// </summary>
	/// <remarks>
	/// The work starts on the GUI thread, which the dialog doesn't block, so its <c>await</c>s
	/// resume there too. Run what would block the GUI thread with <see cref="Task.Run(Func{Task})"/>.
	/// The work reports a value up to <paramref name="maximum"/>, or a <see cref="ProgressUpdate"/>
	/// with no value to show that it is busy without saying how far along it is, and either can
	/// change the message. The dialog shows reports on the GUI thread, from whichever thread made
	/// them. Wraps wxProgressDialog.
	/// </remarks>
	/// <example>
	/// <code>
	/// bool copied = await ProgressDialog.RunAsync("Copying", "Copying files", async (progress, cancellation) => {
	/// 	for (int index = 0; index &lt; files.Length; index++) {
	/// 		progress.Report(new ProgressUpdate(index, files[index]));
	/// 		await CopyAsync(files[index], cancellation);
	/// 	}
	/// }, frame, files.Length);
	/// </code>
	/// </example>
	public static async Task<bool> RunAsync(string title, string message, Func<IProgress<ProgressUpdate>, CancellationToken, Task> work, Window? parent = null, int maximum = 100, ProgressDialogStyle style = ProgressDialogStyle.AppModal | ProgressDialogStyle.AutoHide | ProgressDialogStyle.CanAbort, CancellationToken cancellation = default) {
		ArgumentNullException.ThrowIfNull(work);
		ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximum);
		using ProgressDialog dialog = new(title, message, maximum, parent, style);
		// The parent's token is its own, as wxMSW's native task dialog isn't among the parent's
		// children, which destroying the parent destroys with it.
		using CancellationTokenSource canceled = CancellationTokenSource.CreateLinkedTokenSource(dialog.DisposedToken, parent?.DisposedToken ?? CancellationToken.None, cancellation);
		// wxWidgets notes the Cancel button but only says so when asked, as Update does.
		using Timer poll = new();
		poll.Tick += (_, _) => {
			if (!dialog.IsDisposed && dialog.IsCanceled) canceled.Cancel();
		};
		poll.Start(TimeSpan.FromMilliseconds(100));
		Progress<ProgressUpdate> progress = new(update => {
			if (dialog.IsDisposed || canceled.IsCancellationRequested) return;
			string text = update.Message ?? "";
			bool going = update.Value is int value ? dialog.Update(Math.Clamp(value, 0, maximum), text) : dialog.Pulse(text);
			if (!going) canceled.Cancel();
		});
		try {
			await work(progress, canceled.Token);
			return true;
		} catch (OperationCanceledException) when (canceled.IsCancellationRequested) {
			return false;
		} finally {
			poll.Stop();
		}
	}
}

/// <summary>
/// What work reports to <see cref="ProgressDialog.RunAsync"/>: how far along it is, up to the
/// dialog's maximum, or null to show only that it is busy, and the message to show, or null to
/// keep the one it shows. An int converts to one with just the value.
/// </summary>
public readonly record struct ProgressUpdate(int? Value, string? Message = null) {
	/// <summary>An update with <paramref name="value"/>, which keeps the message.</summary>
	public static implicit operator ProgressUpdate(int value) => new(value);
}
