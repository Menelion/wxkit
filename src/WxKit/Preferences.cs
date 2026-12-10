using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using WxKit.Interop;

namespace WxKit;

/// <summary>One of the platform's own preferences pages, with its name and icon.</summary>
public enum StockPreferencesPage {
	/// <summary>The General page. Wraps wxStockPreferencesPage::Kind_General.</summary>
	General = 0,
	/// <summary>The Advanced page. Wraps wxStockPreferencesPage::Kind_Advanced.</summary>
	Advanced = 1,
}

/// <summary>
/// A page of a <see cref="PreferencesEditor"/>: its name and icon, and the window of controls it
/// shows, which <see cref="CreateWindow"/> makes. Wraps wxPreferencesPage.
/// </summary>
public abstract class PreferencesPage {
	/// <summary>
	/// A page with a name and an icon. macOS shows the icon above the name in the window's toolbar,
	/// and gives a page without one the General page's, a gear, so give each page its own, or an SF
	/// Symbol with <see cref="SymbolName"/>.
	/// </summary>
	protected PreferencesPage(string name, Bitmap? icon = null) {
		ArgumentNullException.ThrowIfNull(name);
		Name = name;
		Icon = icon;
	}

	/// <summary>One of the platform's own pages, General or Advanced, which has the platform's name and icon.</summary>
	protected PreferencesPage(StockPreferencesPage stock) {
		if (!Enum.IsDefined(stock)) throw new ArgumentOutOfRangeException(nameof(stock), stock, "There is no such page.");
		Stock = stock;
	}

	/// <summary>The page's name, or null for a stock page, which the platform names.</summary>
	public string? Name { get; }

	/// <summary>The page's icon, or null for none, or for a stock page's, which is the platform's.</summary>
	public Bitmap? Icon { get; }

	/// <summary>
	/// The name of an SF Symbol, such as "gearshape" or "paintbrush", for the page's icon on macOS,
	/// in place of <see cref="Icon"/>, which the other platforms show. It takes the size and color
	/// of the toolbar's icons, and VoiceOver reads the page's name for it. A name macOS has no symbol
	/// of leaves <see cref="Icon"/>. A stock page has the platform's icon, whatever this says.
	/// </summary>
	public string? SymbolName { get; init; }

	/// <summary>The platform's page this is, or null for one of the application's own.</summary>
	public StockPreferencesPage? Stock { get; }

	/// <summary>
	/// Makes the page's window, a child of <paramref name="parent"/>, such as a <see cref="Panel"/>
	/// with the page's controls, whenever the editor shows the page for the first time. Read the
	/// settings into the controls here. On macOS and Linux, where <see cref="PreferencesEditor.ShouldApplyChangesImmediately"/>
	/// is true, apply each change as the user makes it; on Windows apply them all when the dialog
	/// closes with OK, as its <see cref="Window.Validate"/> and <see cref="Window.TransferDataFromWindow"/>,
	/// and the page's validators, do.
	/// </summary>
	public abstract Window CreateWindow(Window parent);
}

/// <summary>
/// An application's preferences window, of the pages added to it: on macOS, the platform's own,
/// with a toolbar of pages, and on Linux a window of tabs, both of which apply each change at once,
/// and on Windows a dialog of tabs whose changes OK applies. Keep it, and show it again when the user asks, rather than making another.
/// Wraps wxPreferencesEditor.
/// </summary>
/// <example>
/// <code>
/// PreferencesEditor preferences = new();
/// preferences.AddPage(new GeneralPage());
/// preferences.Show(frame);
/// </code>
/// </example>
public sealed unsafe class PreferencesEditor : IDisposable {
	private static bool _callbacksSet;
	private WxkPreferencesEditor* _native;

	/// <summary>An editor with no pages, whose window has the title, or the platform's when it is empty.</summary>
	public PreferencesEditor(string title = "") {
		ArgumentNullException.ThrowIfNull(title);
		Application.VerifyAccess();
		SetUp();
		fixed (char* text = title) _native = WxKitNative.PreferencesEditorNew(text, NativeString.Length(title));
		if (_native is null) throw new InvalidOperationException("wxWidgets could not make the preferences editor.");
	}

	/// <summary>Whether a change applies at once, as on macOS and Linux, rather than when the dialog closes with OK, as on Windows. Wraps ShouldApplyChangesImmediately.</summary>
	public static bool ShouldApplyChangesImmediately {
		get {
			Application.VerifyAccess();
			return WxKitNative.PreferencesEditorShouldApplyChangesImmediately() != 0;
		}
	}

	/// <summary>Whether <see cref="Show"/> shows a modal dialog, which returns when it closes, as on Windows, rather than a window that stays as the application goes on, as on macOS and Linux. Wraps ShownModally.</summary>
	public static bool ShownModally {
		get {
			Application.VerifyAccess();
			return WxKitNative.PreferencesEditorShownModally() != 0;
		}
	}

	private WxkPreferencesEditor* Native {
		get {
			ObjectDisposedException.ThrowIf(_native is null, this);
			Application.VerifyAccess();
			return _native;
		}
	}

	/// <summary>Adds a page, after those added before. Add every page before the first <see cref="Show"/>.</summary>
	public void AddPage(PreferencesPage page) {
		ArgumentNullException.ThrowIfNull(page);
		WxkPreferencesEditor* native = Native;
		// The page's native one frees the handle once the editor deletes it.
		void* userdata = (void*)GCHandle.ToIntPtr(GCHandle.Alloc(page));
		if (page.Stock is StockPreferencesPage stock) {
			WxKitNative.PreferencesEditorAddStockPage(native, userdata, (int)stock);
			return;
		}
		string name = page.Name!;
		string symbol = page.SymbolName ?? "";
		fixed (char* text = name)
		fixed (char* symbolText = symbol) {
			WxKitNative.PreferencesEditorAddPage(native, userdata, text, NativeString.Length(name), page.Icon is null ? null : page.Icon.Native, symbolText, NativeString.Length(symbol));
		}
	}

	/// <summary>
	/// Shows the window, centered on <paramref name="parent"/>, or brings it to the front if it is
	/// shown. Where <see cref="ShownModally"/> is true, it returns once the dialog closes.
	/// </summary>
	public void Show(Window parent) {
		ArgumentNullException.ThrowIfNull(parent);
		WxKitNative.PreferencesEditorShow(Native, parent.Native);
	}

	/// <summary>Closes the window, if it is shown, as before the application closes the window it was shown for.</summary>
	public void Dismiss() => WxKitNative.PreferencesEditorDismiss(Native);

	/// <summary>Closes the window, if it is shown, and frees the editor and its pages.</summary>
	public void Dispose() {
		if (_native is null) return;
		Application.VerifyAccess();
		WxKitNative.PreferencesEditorDismiss(_native);
		WxKitNative.PreferencesEditorDelete(_native);
		_native = null;
	}

	private static void SetUp() {
		if (_callbacksSet) return;
		_callbacksSet = true;
		WxkPreferencesPageCallbacks callbacks = new() {
			CreateWindow = &CreatePageWindow,
			OnFree = &OnFree,
		};
		WxKitNative.PreferencesPageSetCallbacks(&callbacks);
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	private static WxkWindow* CreatePageWindow(void* userdata, WxkWindow* parent) {
		try {
			if (GCHandle.FromIntPtr((nint)userdata).Target is not PreferencesPage page || ObjectRegistry.Wrap<Window>(parent) is not Window owner) return null;
			return page.CreateWindow(owner).Native;
		} catch (Exception error) {
			// The shim gives the page an empty panel instead.
			Application.ReportException(error);
			return null;
		}
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	private static void OnFree(void* userdata) => GCHandle.FromIntPtr((nint)userdata).Free();
}
