namespace WxKit;

internal static class QuietCancellation {
	private static readonly Lock Gate = new();
	private static readonly List<WeakReference<CancellationTokenSource>> Sources = [];

	internal static CancellationToken Canceled { get; } = MakeCanceled();

	internal static void Cancel(CancellationTokenSource source) {
		lock (Gate) {
			Sources.RemoveAll(reference => !reference.TryGetTarget(out _));
			Sources.Add(new(source));
		}
		try {
			source.Cancel();
		} catch (AggregateException errors) {
			foreach (Exception error in errors.InnerExceptions) Application.ReportException(error);
		}
	}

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
		CancellationTokenSource source = new();
		Cancel(source);
		return source.Token;
	}
}
