namespace WxKit;

// The cancellations WxKit makes, such as EvtHandler.DisposedToken's, whose
// OperationCanceledException means the work was only stopped, so it is not reported as unhandled.
internal static class QuietCancellation {
	private static readonly Lock Gate = new();
	private static readonly List<WeakReference<CancellationTokenSource>> Sources = [];

	// The token of an object already destroyed.
	internal static CancellationToken Canceled { get; } = MakeCanceled();

	internal static CancellationTokenSource CreateSource() {
		CancellationTokenSource source = new();
		lock (Gate) {
			Sources.RemoveAll(reference => !reference.TryGetTarget(out _));
			Sources.Add(new(source));
		}
		return source;
	}

	// The callbacks registered on the token run now, and any that throws is reported, as an
	// exception from an event handler is.
	internal static void Cancel(CancellationTokenSource source) {
		try {
			source.Cancel();
		} catch (AggregateException errors) {
			foreach (Exception error in errors.InnerExceptions) Application.ReportException(error);
		}
	}

	// Only the exception for one of these tokens is quiet, not for a token linked to one, nor
	// another exception that holds it.
	internal static bool Covers(Exception error) {
		if (error is not OperationCanceledException { CancellationToken: { IsCancellationRequested: true } token }) return false;
		lock (Gate) {
			foreach (WeakReference<CancellationTokenSource> reference in Sources) {
				if (reference.TryGetTarget(out CancellationTokenSource? source) && source.Token == token) return true;
			}
		}
		return false;
	}

	private static CancellationToken MakeCanceled() {
		CancellationTokenSource source = CreateSource();
		source.Cancel();
		return source.Token;
	}
}
