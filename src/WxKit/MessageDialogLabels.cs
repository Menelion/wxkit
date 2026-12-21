using WxKit.Interop;

namespace WxKit;

public unsafe partial class MessageDialog {
	/// <summary>The Yes button's label: the application's own, or the standard one. Set it empty for the standard one.</summary>
	public string YesLabel {
		get => NativeString.Take(WxKitNative.MessageDialogGetYesLabel(Native));
		set => MessageDialogLabels.Set(this, 0, value);
	}

	/// <summary>The No button's label: the application's own, or the standard one. Set it empty for the standard one.</summary>
	public string NoLabel {
		get => NativeString.Take(WxKitNative.MessageDialogGetNoLabel(Native));
		set => MessageDialogLabels.Set(this, 1, value);
	}

	/// <summary>The Cancel button's label: the application's own, or the standard one. Set it empty for the standard one.</summary>
	public string CancelLabel {
		get => NativeString.Take(WxKitNative.MessageDialogGetCancelLabel(Native));
		set => MessageDialogLabels.Set(this, 2, value);
	}
}

public unsafe partial class RichMessageDialog {
	/// <summary>The Yes button's label: the application's own, or the standard one. Set it empty for the standard one.</summary>
	public string YesLabel {
		get => NativeString.Take(WxKitNative.RichMessageDialogGetYesLabel(Native));
		set => MessageDialogLabels.Set(this, 0, value);
	}

	/// <summary>The No button's label: the application's own, or the standard one. Set it empty for the standard one.</summary>
	public string NoLabel {
		get => NativeString.Take(WxKitNative.RichMessageDialogGetNoLabel(Native));
		set => MessageDialogLabels.Set(this, 1, value);
	}

	/// <summary>The Cancel button's label: the application's own, or the standard one. Set it empty for the standard one.</summary>
	public string CancelLabel {
		get => NativeString.Take(WxKitNative.RichMessageDialogGetCancelLabel(Native));
		set => MessageDialogLabels.Set(this, 2, value);
	}
}

internal static unsafe class MessageDialogLabels {
	public static void Set(Window dialog, int button, string label) {
		ArgumentNullException.ThrowIfNull(label);
		fixed (char* text = label) WxKitNative.MessageDialogSetLabel(dialog.Native, button, text, NativeString.Length(label));
	}
}
