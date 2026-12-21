using WxKit.Interop;

namespace WxKit;

/// <summary>
/// Raises <see cref="Tick"/> on the GUI thread after an interval, once or repeatedly. Wraps wxTimer.
/// Dispose it when you are done with it; wxWidgets does not free timers on its own.
/// </summary>
public sealed unsafe class Timer : EvtHandler, IDisposable {
	/// <summary>Creates a timer, which doesn't run until <see cref="Start()"/>.</summary>
	public Timer() : base(Create()) {
	}

	/// <summary>Whether the timer is running, which a one-shot timer stops doing once it ticks.</summary>
	public bool IsRunning => WxKitNative.TimerIsRunning(Handle) != 0;

	/// <summary>
	/// How long the timer waits before it ticks, which has to be more than zero. It is zero until
	/// it is set, here or by <see cref="Start(TimeSpan, bool)"/>. Setting it while the timer runs starts the wait over.
	/// </summary>
	public TimeSpan Interval {
		get;
		set {
			ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(value, TimeSpan.Zero);
			_ = Milliseconds(value);
			field = value;
			if (IsRunning) Start();
		}
	}

	/// <summary>Whether the timer ticks once and stops, rather than ticking until it is stopped. Setting it while the timer runs starts the wait over.</summary>
	public bool IsOneShot {
		get;
		set {
			field = value;
			if (IsRunning) Start();
		}
	}

	/// <summary>Raised on the GUI thread each time the interval passes.</summary>
	public event EventHandler<TimerEventArgs>? Tick {
		add => AddHandler(EventType.TimerTick, StandardId.Any, StandardId.Any, value, this);
		remove => RemoveHandler(EventType.TimerTick, StandardId.Any, StandardId.Any, value);
	}

	/// <summary>Starts the timer, or restarts it if it is running. Returns false when the system could not start it.</summary>
	/// <exception cref="InvalidOperationException"><see cref="Interval"/> hasn't been set.</exception>
	public bool Start() {
		if (Interval == TimeSpan.Zero) throw new InvalidOperationException("Set the timer's Interval before starting it.");
		int milliseconds = Milliseconds(Interval);
		return (IsOneShot ? WxKitNative.TimerStartOnce(Handle, milliseconds) : WxKitNative.TimerStart(Handle, milliseconds)) != 0;
	}

	/// <summary>Sets <see cref="Interval"/> and <see cref="IsOneShot"/>, and starts the timer, or restarts it if it is running. Returns false when the system could not start it.</summary>
	public bool Start(TimeSpan interval, bool oneShot = false) {
		ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(interval, TimeSpan.Zero);
		Stop();
		Interval = interval;
		IsOneShot = oneShot;
		return Start();
	}

	/// <summary>Stops the timer, so it doesn't tick again until it is started.</summary>
	public void Stop() => WxKitNative.TimerStop(Handle);

	/// <summary>Stops the timer and frees it.</summary>
	public void Dispose() {
		if (!IsDisposed) WxKitNative.ObjectFree((WxkObject*)Handle);
	}

	private static int Milliseconds(TimeSpan interval) => checked((int)Math.Ceiling(interval.TotalMilliseconds));

	private static WxkEvtHandler* Create() {
		Application.VerifyAccess();
		WxkEvtHandler* timer = WxKitNative.TimerNewDefault();
		// An ownerless timer sends its events to itself, where WxKit binds them.
		if (timer is not null) WxKitNative.TimerSetOwner(timer, timer, -1);
		return timer;
	}
}
