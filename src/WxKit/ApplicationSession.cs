using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace WxKit;

public unsafe partial class Application {
	private const int QueryEndSessionKind = 0;
	private const byte SessionVetoed = 1;
	private const byte SessionHandled = 2;

	/// <summary>
	/// Raised on the GUI thread when the user signs out or the system shuts down or restarts,
	/// before anything ends, so the application can save what it must, or veto. It wraps
	/// wxEVT_QUERY_END_SESSION, which wxWidgets sends to its application object only, so
	/// <see cref="EventType.QueryEndSession"/> bound on a window is never raised.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Unless a handler vetoes or sets <see cref="SessionEndingEventArgs.Handled"/>, wxWidgets
	/// then closes every top-level window, as <see cref="Window.Close"/> does, so each one's
	/// <see cref="TopLevelWindow.Closing"/> handler can ask to save, or veto, and a window that
	/// vetoes vetoes the end of the session. Hidden windows are closed too, so a dialog kept hidden
	/// to be shown again, whose <c>Closing</c> handler vetoes and hides it, keeps the session from
	/// ending. An application that saves its work here without asking, to restore it next time,
	/// sets <c>Handled</c>, so its windows aren't closed.
	/// </para>
	/// <para>
	/// The answer has to be known when the handlers return: an <c>async</c> handler's code after
	/// its first <c>await</c> runs too late. If an application takes more than about five seconds
	/// to answer, or vetoes, Windows shows the user that it is keeping Windows from signing out or
	/// shutting down, and the user can go on anyway, so a handler should only do what can't wait.
	/// While a veto stands, <see cref="SessionEnded"/> is not raised.
	/// </para>
	/// <para>
	/// On macOS, wxWidgets raises it when macOS asks the application to quit, as when the user
	/// logs out or shuts down, or chooses Quit from its Dock icon, but not for the application's
	/// own Quit item, which is a menu command. <see cref="SessionEndingEventArgs.IsLoggingOff"/> is
	/// always false there, and unless a handler vetoes or sets <c>Handled</c>, wxWidgets closes only
	/// the application's first top-level window, and vetoes while a modal dialog is open. wxWidgets
	/// doesn't take part in the desktop's session management on Linux, so it is never raised there.
	/// </para>
	/// </remarks>
	public static event EventHandler<SessionEndingEventArgs>? SessionEnding;

	/// <summary>
	/// Raised on the GUI thread when the session is ending, after <see cref="SessionEnding"/>
	/// if no handler vetoed, as the last chance to save. It wraps wxEVT_END_SESSION, which
	/// wxWidgets sends to its application object only, so <see cref="EventType.EndSession"/> bound
	/// on a window is never raised.
	/// </summary>
	/// <remarks>
	/// The session ends anyway, so a handler shouldn't show windows or ask anything, only save. On
	/// Windows, once the handlers return, wxWidgets calls the application's exit code and cleans up,
	/// and ends the process, so <see cref="Run()"/> never returns and code after it, or in a
	/// <c>finally</c> around it, doesn't run. Windows waits about five seconds for this too before
	/// it offers the user to end the application. On macOS, wxWidgets raises it just before macOS
	/// ends the application, with <see cref="SessionEndedEventArgs.IsLoggingOff"/> always false,
	/// and closes the application's first top-level window. It is never raised on Linux.
	/// </remarks>
	public static event EventHandler<SessionEndedEventArgs>? SessionEnded;

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	private static byte OnSession(int kind, byte canVeto, byte loggingOff) => HandleSession(kind, canVeto != 0, loggingOff != 0);

	// The flags tell the shim whether to veto, and whether to leave out wxWidgets' own handler.
	internal static byte HandleSession(int kind, bool canVeto, bool loggingOff) {
		if (kind == QueryEndSessionKind) {
			SessionEndingEventArgs ending = new(canVeto, loggingOff);
			try {
				SessionEnding?.Invoke(Current, ending);
			} catch (Exception error) {
				ReportException(error);
			}
			return (byte)((ending.IsVetoed ? SessionVetoed : 0) | (ending.Handled ? SessionHandled : 0));
		}
		try {
			SessionEnded?.Invoke(Current, new SessionEndedEventArgs(loggingOff));
		} catch (Exception error) {
			ReportException(error);
		}
		return 0;
	}
}

/// <summary>The session is about to end. See <see cref="Application.SessionEnding"/>.</summary>
public sealed class SessionEndingEventArgs : EventArgs {
	internal SessionEndingEventArgs(bool canVeto, bool isLoggingOff) {
		CanVeto = canVeto;
		IsLoggingOff = isLoggingOff;
	}

	/// <summary>Whether <see cref="Veto"/> can keep the session from ending, which it can whenever wxWidgets raises the event.</summary>
	public bool CanVeto { get; }

	/// <summary>Whether the user is signing out, rather than the system shutting down or restarting. Always false on macOS.</summary>
	public bool IsLoggingOff { get; }

	/// <summary>Whether a handler has vetoed.</summary>
	public bool IsVetoed { get; private set; }

	/// <summary>
	/// Set to true to leave out what wxWidgets does when no handler vetoes: closing the top-level
	/// windows, each of which can veto. The session then ends unless a handler vetoes.
	/// </summary>
	public bool Handled { get; set; }

	/// <summary>Keeps the session from ending, or with false, takes a veto back. Throws when <see cref="CanVeto"/> is false.</summary>
	public void Veto(bool veto = true) {
		if (veto && !CanVeto) throw new InvalidOperationException("The end of this session cannot be vetoed.");
		IsVetoed = veto;
	}
}

/// <summary>The session is ending. See <see cref="Application.SessionEnded"/>.</summary>
public sealed class SessionEndedEventArgs : EventArgs {
	internal SessionEndedEventArgs(bool isLoggingOff) {
		IsLoggingOff = isLoggingOff;
	}

	/// <summary>Whether the user is signing out, rather than the system shutting down or restarting. Always false on macOS.</summary>
	public bool IsLoggingOff { get; }
}
