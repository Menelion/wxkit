using WxKit.Interop;

namespace WxKit;

public unsafe partial class WizardPageSimple {
	/// <summary>The page the Next button shows, or null when this is the last. Wraps GetNext and SetNext.</summary>
	public new WizardPage? Next {
		get => base.Next;
		set => WxKitNative.WizardPageSimpleSetNext(Native, NativeOf(value));
	}

	/// <summary>The page the Back button shows, or null when this is the first. Wraps GetPrev and SetPrev.</summary>
	public new WizardPage? Previous {
		get => base.Previous;
		set => WxKitNative.WizardPageSimpleSetPrev(Native, NativeOf(value));
	}
}
