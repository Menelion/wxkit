using WxKit.Interop;

namespace WxKit;

/// <remarks>
/// Show a dialog with <see cref="ShowModal"/> inside a <c>using</c> block, which destroys it once
/// it closes.
/// </remarks>
public unsafe partial class Dialog : IDisposable {
	private bool _isShowingModal;
	private bool _isDestroyedOnceClosed;

	/// <summary>
	/// Shows the dialog, which the user has to close before going back to the application's other
	/// windows, and returns what closed it, such as <see cref="StandardId.Ok"/>. Wraps ShowModal.
	/// </summary>
	public int ShowModal() {
		bool wasShowingModal = _isShowingModal;
		WxkWindow* native = Native;
		_isShowingModal = true;
		try {
			return WxKitNative.DialogShowModal(native);
		} finally {
			EndShowingModal(wasShowingModal);
		}
	}

	// The event loop in wxWidgets' ShowModal would delete the dialog under it.
	internal bool DestroyOnceClosed() {
		if (!_isShowingModal) return false;
		_isDestroyedOnceClosed = true;
		if (IsModal) EndModal(StandardId.Cancel);
		return true;
	}

	private void EndShowingModal(bool wasShowingModal) {
		_isShowingModal = wasShowingModal;
		if (_isDestroyedOnceClosed && !wasShowingModal && !IsDisposed) Destroy();
	}

	/// <summary>
	/// Shows the dialog modal to its parent window alone, which on macOS is a sheet, and returns at
	/// once. The task ends when the dialog closes, with what it returned, such as
	/// <see cref="StandardId.Ok"/>. Wraps ShowWindowModal.
	/// </summary>
	public Task<int> ShowWindowModalAsync() {
		TaskCompletionSource<int> closed = new(TaskCreationOptions.RunContinuationsAsynchronously);
		EventHandler<WindowModalDialogEventArgs>? handler = null;
		handler = (_, e) => {
			WindowModalClosed -= handler;
			closed.TrySetResult(e.ReturnCode);
		};
		WindowModalClosed += handler;
		bool wasShowingModal = _isShowingModal;
		_isShowingModal = true;
		try {
			WxKitNative.DialogShowWindowModal(Native);
		} finally {
			EndShowingModal(wasShowingModal);
		}
		return closed.Task;
	}

	/// <summary>
	/// Makes a sizer with the dialog's standard buttons, in the platform's order, with the usual
	/// one the default. Add it to the dialog's sizer. The buttons close the dialog as their ids
	/// say, such as <see cref="StandardId.Ok"/>. Wraps CreateStdDialogButtonSizer.
	/// </summary>
	public StdDialogButtonSizer CreateStdDialogButtonSizer(DialogButtons buttons) => new(WxKitNative.DialogCreateStdDialogButtonSizer(Native, (long)buttons));

	/// <summary>Destroys the dialog, unless wxWidgets already has, as <see cref="Window.Destroy"/> does.</summary>
	public void Dispose() {
		if (!IsDisposed) Destroy();
		GC.SuppressFinalize(this);
	}
}

/// <summary>Shows a message in one call.</summary>
public static class MessageBox {
	/// <summary>Shows a <see cref="MessageDialog"/> and returns the id of the button that closed it, such as <see cref="StandardId.Yes"/>.</summary>
	public static int Show(string message, string caption = "Message", MessageDialogStyle style = MessageDialogStyle.Ok | MessageDialogStyle.Center, Window? parent = null) {
		using MessageDialog dialog = new(parent, message, caption, style);
		return dialog.ShowModal();
	}
}
