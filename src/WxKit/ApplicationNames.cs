using WxKit.Interop;

namespace WxKit;

// The application's names, which wxWidgets and the desktop go by.
public unsafe partial class Application {
	private enum NameKind {
		Name = 0,
		DisplayName = 1,
		VendorName = 2,
		VendorDisplayName = 3,
		Id = 4,
	}

	/// <summary>
	/// The application's ID, such as "com.example.TextEditor", which the system groups its windows
	/// by, or empty, the default, for its executable's. On Windows it is the AppUserModelID, which
	/// the taskbar groups windows by, and toasts and the <see cref="JumpList"/> belong to, so set
	/// it before the application runs. Windows then no longer keeps the shell's recent files of the
	/// application itself, though <see cref="JumpList.AddToRecent"/> still adds to them. On Linux it
	/// is Wayland's app_id and X11's window class, which the desktop matches to the application's
	/// <c>.desktop</c> file, named the same with <c>.desktop</c> after it, for its icon and to group
	/// its windows. Set it before the application makes its first window. macOS goes by its
	/// bundle's identifier, whatever this says. Wraps SetClassName.
	/// </summary>
	public static string Id {
		get => GetName(NameKind.Id);
		set => SetName(NameKind.Id, value);
	}

	/// <summary>
	/// The application's name, without spaces, such as "TextEditor", which wxWidgets goes by, and
	/// on Linux X11 names the application's windows after, unless <see cref="Id"/> is set. Set it
	/// before the application makes its first window. Defaults to the executable's name. macOS
	/// names the application from its bundle, whatever this says.
	/// </summary>
	public static string Name {
		get => GetName(NameKind.Name) is { Length: > 0 } name ? name : Path.GetFileNameWithoutExtension(Environment.ProcessPath) ?? "";
		set => SetName(NameKind.Name, value);
	}

	/// <summary>
	/// The application's name as the user reads it, such as "Text Editor". GTK shows it as the
	/// application's name, and wxWidgets uses it as the title of message boxes with none, and for
	/// X11's WM_CLASS. Set it before the application makes its first window. Defaults to
	/// <see cref="Name"/> with its first letter capitalized and the rest lowercased.
	/// </summary>
	public static string DisplayName {
		get {
			if (GetName(NameKind.DisplayName) is { Length: > 0 } name) return name;
			string fallback = Name;
			// As wxWidgets' default, which capitalizes the name and lowercases the rest of it.
			return fallback.Length > 0 ? char.ToUpperInvariant(fallback[0]) + fallback[1..].ToLowerInvariant() : fallback;
		}
		set => SetName(NameKind.DisplayName, value);
	}

	/// <summary>
	/// The name of the application's vendor, without spaces, such as "Example". Empty by default.
	/// </summary>
	public static string VendorName {
		get => GetName(NameKind.VendorName);
		set => SetName(NameKind.VendorName, value);
	}

	/// <summary>The vendor's name as the user reads it, such as "Example Inc.". Defaults to <see cref="VendorName"/>.</summary>
	public static string VendorDisplayName {
		get => GetName(NameKind.VendorDisplayName) is { Length: > 0 } name ? name : VendorName;
		set => SetName(NameKind.VendorDisplayName, value);
	}

	private static string GetName(NameKind kind) {
		VerifyAccessOrNotRunning();
		return NativeString.Take(WxKitNative.AppGetName((int)kind));
	}

	private static void SetName(NameKind kind, string value) {
		ArgumentNullException.ThrowIfNull(value);
		VerifyAccessOrNotRunning();
		fixed (char* text = value) WxKitNative.AppSetName((int)kind, text, NativeString.Length(value));
	}
}
