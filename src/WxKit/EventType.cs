using WxKit.Interop;

namespace WxKit;

// Each is made the first time it is used, by a class of its own, so the number is read from
// wxWidgets then.
/// <summary>A kind of event, such as a button click, and the class its handlers receive. Wraps wxEventType.</summary>
public sealed unsafe class EventType<TEventArgs> where TEventArgs : NativeEventArgs {
	private readonly Func<nint, TEventArgs> _create;

	internal EventType(int value, Func<nint, TEventArgs> create) {
		Value = value;
		_create = create;
	}

	/// <summary>The number wxWidgets gives this kind of event, which can differ between runs.</summary>
	public int Value { get; }

	internal TEventArgs Create(WxkEvent* native) => _create((nint)native);
}

/// <summary>The kinds of events WxKit knows. Wraps the wxEVT_ constants.</summary>
public static partial class EventType;
