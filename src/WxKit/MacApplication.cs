using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using WxKit.Interop;

namespace WxKit;

// What macOS asks of the application, which Finder, the Dock, and other applications send it.
public unsafe partial class Application {
	private static bool _automaticWindowTabbing;

	/// <summary>
	/// Raised on macOS when the user opens files with the application, from Finder, by dropping them
	/// on its Dock icon, or with Open With. Files it is launched with come once <see cref="OnInit"/>
	/// has returned, so subscribe there. The bundle's Info.plist has to list the files' types, as
	/// the <c>WxKitDocumentType</c> items do. Never raised elsewhere, where files come on the
	/// command line.
	/// </summary>
	public static event EventHandler<FilesRequestedEventArgs>? OpenFilesRequested;

	/// <summary>Raised on macOS when the user prints files with the application from Finder, as <see cref="OpenFilesRequested"/> is for opening them.</summary>
	public static event EventHandler<FilesRequestedEventArgs>? PrintFilesRequested;

	/// <summary>
	/// Raised on macOS when a URL of one of the application's schemes is opened, such as
	/// <c>myapp://open?id=5</c>, from a browser or another application. The bundle's Info.plist has
	/// to list the schemes, as the <c>WxKitUrlScheme</c> items do.
	/// </summary>
	public static event EventHandler<UrlRequestedEventArgs>? OpenUrlRequested;

	/// <summary>
	/// Raised on macOS when the application launches with nothing to open, and when its Dock icon is
	/// clicked with no window open, which <see cref="Reopened"/> leaves to it. A document application
	/// opens an untitled document here.
	/// </summary>
	public static event EventHandler? NewDocumentRequested;

	/// <summary>
	/// Raised on macOS when the user clicks the application's Dock icon, or opens it again, while it
	/// runs. Unless a handler sets <see cref="HandledEventArgs.Handled"/>, wxWidgets does what macOS
	/// expects: nothing when a window is open, otherwise restores the first minimized window, and
	/// otherwise raises <see cref="NewDocumentRequested"/>.
	/// </summary>
	public static event EventHandler<HandledEventArgs>? Reopened;

	/// <summary>
	/// Whether macOS puts the application's windows in tabs, as Finder's, with a tab bar and the
	/// View menu's tab commands. wxWidgets turns it off, so it is false until set. Set it on the GUI
	/// thread, or before the application runs. Does nothing elsewhere than macOS.
	/// </summary>
	public static bool AutomaticWindowTabbing {
		get => _automaticWindowTabbing;
		set {
			VerifyAccessOrNotRunning();
			WxKitNative.AppSetAutomaticTabbing(value ? (byte)1 : (byte)0);
			_automaticWindowTabbing = value;
		}
	}

	private enum RequestKind {
		OpenFiles = 0,
		PrintFiles = 1,
		OpenUrl = 2,
		NewFile = 3,
		Reopen = 4,
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	private static byte OnRequest(int kind, WxkString** items, int count) {
		string[] strings = new string[count];
		for (int i = 0; i < count; i++) strings[i] = NativeString.Take(items[i]);
		return HandleRequest(kind, strings) ? (byte)1 : (byte)0;
	}

	// What OnRequest does with the strings it took, which the tests call, since only macOS sends requests.
	internal static bool HandleRequest(int kind, string[] items) {
		try {
			switch ((RequestKind)kind) {
				case RequestKind.OpenFiles:
					OpenFilesRequested?.Invoke(Current, new FilesRequestedEventArgs(items));
					return true;
				case RequestKind.PrintFiles:
					PrintFilesRequested?.Invoke(Current, new FilesRequestedEventArgs(items));
					return true;
				case RequestKind.OpenUrl:
					OpenUrlRequested?.Invoke(Current, new UrlRequestedEventArgs(items[0]));
					return true;
				case RequestKind.NewFile:
					NewDocumentRequested?.Invoke(Current, EventArgs.Empty);
					return true;
				case RequestKind.Reopen:
					HandledEventArgs args = new();
					Reopened?.Invoke(Current, args);
					return args.Handled;
				default:
					return false;
			}
		} catch (Exception error) {
			ReportException(error);
			return true;
		}
	}
}

/// <summary>Files macOS asks the application to open or print. See <see cref="Application.OpenFilesRequested"/>.</summary>
public sealed class FilesRequestedEventArgs(IReadOnlyList<string> paths) : EventArgs {
	/// <summary>The files' full paths.</summary>
	public IReadOnlyList<string> Paths { get; } = paths;
}

/// <summary>A URL macOS asks the application to open. See <see cref="Application.OpenUrlRequested"/>.</summary>
public sealed class UrlRequestedEventArgs(string url) : EventArgs {
	/// <summary>The URL, as it was opened, which <see cref="Uri.TryCreate(string, UriKind, out Uri)"/> parses.</summary>
	public string Url { get; } = url;
}
