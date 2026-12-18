using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using WxKit.Interop;

namespace WxKit;

// A completer's function, which the native completer keeps alive until wxWidgets deletes it.
internal static unsafe class TextCompletion {
	public static bool Start(WxkWindow* entry, Func<string, IEnumerable<string>> complete) {
		ArgumentNullException.ThrowIfNull(complete);
		GCHandle handle = GCHandle.Alloc(complete);
		return WxKitNative.TextEntryAutoCompleteWith(entry, &Complete, &Free, (void*)GCHandle.ToIntPtr(handle)) != 0;
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	private static void Complete(void* userdata, WxkString* prefix, WxkStringArray* completions) {
		try {
			string typed = NativeString.Take(prefix);
			if (GCHandle.FromIntPtr((nint)userdata).Target is not Func<string, IEnumerable<string>> complete) return;
			foreach (string completion in complete(typed)) {
				if (completion is null) continue;
				fixed (char* text = completion) WxKitNative.StringArrayAdd(completions, text, NativeString.Length(completion));
			}
		} catch (Exception error) {
			// On Windows this runs on wxWidgets' worker thread, and UnhandledException is the GUI thread's.
			if (Application.IsGuiThread || !Application.TryPost(() => Application.ReportException(error))) Application.ReportException(error);
		}
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	private static void Free(void* userdata) => GCHandle.FromIntPtr((nint)userdata).Free();
}

public unsafe partial class TextCtrl {
	/// <summary>
	/// Completes what the user types with the strings <paramref name="complete"/> gives for the
	/// text typed so far, which each should start with. It is asked again as the text changes, so it
	/// can look the completions up, as in a database, rather than list them all at once, as
	/// <see cref="AutoComplete(IEnumerable{string})"/> does. It replaces any completion set before.
	/// Wraps AutoComplete with a wxTextCompleter.
	/// </summary>
	/// <remarks>
	/// On Windows, wxWidgets calls <paramref name="complete"/> on a worker thread, so it mustn't use
	/// WxKit objects, and data it shares with the GUI thread needs a lock. An exception in it goes to
	/// <see cref="Application.UnhandledException"/> on the GUI thread, and no completions show.
	/// </remarks>
	/// <returns>False where the platform can't complete text.</returns>
	public bool AutoComplete(Func<string, IEnumerable<string>> complete) => TextCompletion.Start(Native, complete);
}

public unsafe partial class ComboBox {
	/// <inheritdoc cref="TextCtrl.AutoComplete(Func{string, IEnumerable{string}})"/>
	public bool AutoComplete(Func<string, IEnumerable<string>> complete) => TextCompletion.Start(Native, complete);
}

public unsafe partial class SearchCtrl {
	/// <inheritdoc cref="TextCtrl.AutoComplete(Func{string, IEnumerable{string}})"/>
	public bool AutoComplete(Func<string, IEnumerable<string>> complete) => TextCompletion.Start(Native, complete);
}
