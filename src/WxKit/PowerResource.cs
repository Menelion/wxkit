using WxKit.Interop;

namespace WxKit;

public static unsafe partial class PowerResource {
	/// <summary>
	/// Keeps the system or the screen on until what it returns is disposed, as in
	/// <c>using PowerResourceBlocker awake = PowerResource.Block(PowerResourceKind.System, "Burning a disc");</c>.
	/// Linux only keeps the system on, through systemd. Wraps wxPowerResourceBlocker.
	/// </summary>
	/// <param name="kind">What to keep on.</param>
	/// <param name="reason">Why, which some platforms show the user.</param>
	/// <param name="blockKind">Whether to keep the system from suspending, or only to delay it while the application handles PowerSuspended.</param>
	public static PowerResourceBlocker Block(PowerResourceKind kind, string reason = "", PowerBlockKind blockKind = PowerBlockKind.Prevent) {
		Application.VerifyAccess();
		ArgumentNullException.ThrowIfNull(reason);
		fixed (char* text = reason) return new PowerResourceBlocker(kind, WxKitNative.PowerResourceAcquire((int)kind, text, NativeString.Length(reason), (int)blockKind) != 0);
	}
}

/// <summary>Keeps the system or the screen on until it is disposed, on the GUI thread. <see cref="PowerResource.Block"/> makes one.</summary>
public sealed unsafe class PowerResourceBlocker : IDisposable {
	private readonly PowerResourceKind _kind;

	internal PowerResourceBlocker(PowerResourceKind kind, bool isHeld) {
		_kind = kind;
		IsHeld = isHeld;
	}

	/// <summary>Whether it keeps the system or the screen on, which is false when the platform refused, and once it is disposed.</summary>
	public bool IsHeld { get; private set; }

	/// <summary>Lets the system or the screen turn off again.</summary>
	public void Dispose() {
		if (!IsHeld) return;
		Application.VerifyAccess();
		IsHeld = false;
		WxKitNative.PowerResourceRelease((int)_kind);
	}
}
