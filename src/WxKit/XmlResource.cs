using System.Text;
using System.Text.RegularExpressions;
using WxKit.Interop;

namespace WxKit;

/// <summary>
/// XRC: windows, menus, and toolbars described in XML, as wxFormBuilder and other designers write
/// them, loaded and then made with their children by name. Wraps wxXmlResource. In C#, the
/// <see cref="XrcAttribute"/> makes a class that makes a resource and gives its named children as
/// typed properties, so there is no name to get wrong.
/// </summary>
/// <example>
/// <code>
/// XmlResource.LoadFile("MainFrame.xrc");
/// Frame frame = XmlResource.Create&lt;Frame&gt;("main_frame");
/// Button ok = (Button)frame.FindWindow("ok_button")!;
/// frame.FindWindow(XmlResource.Id("open"));
/// </code>
/// </example>
public static unsafe partial class XmlResource {
	private static readonly HashSet<string> Loaded = new(StringComparer.Ordinal);

	/// <summary>
	/// Loads the resources in the XRC document <paramref name="xml"/>, under <paramref name="name"/>,
	/// which replaces what was loaded under it before. Throws <see cref="FormatException"/> when the
	/// document isn't XRC.
	/// </summary>
	public static void Load(string name, string xml) {
		ArgumentNullException.ThrowIfNull(xml);
		// The document is given to wxWidgets as UTF-8, whatever its declaration says it was.
		Load(name, Encoding.UTF8.GetBytes(DeclaredEncoding().Replace(xml, "${start}UTF-8${end}", 1)));
	}

	/// <summary>Loads the resources in the XRC document <paramref name="xml"/>, as its bytes, in the encoding its declaration names, or UTF-8.</summary>
	public static void Load(string name, ReadOnlySpan<byte> xml) {
		ArgumentNullException.ThrowIfNull(name);
		Application.VerifyAccess();
		byte loaded;
		WxkString* error;
		fixed (char* nameText = name)
		fixed (byte* bytes = xml) loaded = WxKitNative.XmlResourceLoad(nameText, NativeString.Length(name), bytes, (nuint)xml.Length, &error);
		string why = NativeString.Take(error);
		if (loaded == 0) throw new FormatException($"'{name}' is not an XRC document wxWidgets could load.{(why.Length > 0 ? " " + why : "")}");
		Loaded.Add(name);
	}

	/// <summary>Loads the resources in the XRC file at <paramref name="path"/>, under its path.</summary>
	public static void LoadFile(string path) => Load(path, File.ReadAllBytes(path));

	/// <summary>Loads the document under <paramref name="name"/> unless it is already, as the classes <see cref="XrcAttribute"/> makes do before each object they make.</summary>
	public static void EnsureLoaded(string name, string xml) {
		Application.VerifyAccess();
		if (!Loaded.Contains(name)) Load(name, xml);
	}

	/// <summary>Unloads what was loaded under <paramref name="name"/>, which objects already made from it outlive. Gives false when nothing was.</summary>
	public static bool Unload(string name) {
		ArgumentNullException.ThrowIfNull(name);
		Application.VerifyAccess();
		Loaded.Remove(name);
		fixed (char* nameText = name) return WxKitNative.XmlResourceUnload(nameText, NativeString.Length(name)) != 0;
	}

	/// <summary>
	/// Makes the object the resource <paramref name="name"/> describes, with its children, such as
	/// a frame, a dialog, a panel, or a menu bar, from what was loaded. A window is made a child of
	/// <paramref name="parent"/>, which a panel needs. Throws <see cref="InvalidOperationException"/>
	/// when no resource is named so, and <see cref="InvalidCastException"/> when it is not a
	/// <typeparamref name="T"/>, which it destroys. Wraps LoadObject.
	/// </summary>
	public static T Create<T>(string name, Window? parent = null) where T : EvtHandler {
		ArgumentNullException.ThrowIfNull(name);
		WxkWindow* parentNative = parent is null ? null : parent.Native;
		WxkObject* native;
		WxkString* error;
		fixed (char* nameText = name) native = WxKitNative.XmlResourceLoadObject(parentNative, nameText, NativeString.Length(name), null, 0, &error);
		string why = NativeString.Take(error);
		if (native is null) throw new InvalidOperationException(why.Length > 0 ? why : $"No resource loaded is named '{name}', or wxWidgets could not make it.");
		EvtHandler? made = ObjectRegistry.Wrap<EvtHandler>(native);
		if (made is T typed) return typed;
		if (made is Window window) window.Destroy();
		else if (made is null || !made.IsDisposed) WxKitNative.ObjectFree(native);
		throw new InvalidCastException($"The resource '{name}' is a {made?.GetType().Name ?? "object WxKit doesn't bind"}, not a {typeof(T).Name}.");
	}

	/// <summary>The id XRC gives the menu items, tools, and windows named <paramref name="name"/>, the same each time, as XRCID does.</summary>
	public static int Id(string name) {
		ArgumentNullException.ThrowIfNull(name);
		Application.VerifyAccess();
		fixed (char* nameText = name) return WxKitNative.XmlResourceGetId(nameText, NativeString.Length(name));
	}

	// wxWidgets' resources go as the application ends.
	internal static void Forget() => Loaded.Clear();

	[GeneratedRegex("""^(?<start>\s*<\?xml[^?]*?encoding\s*=\s*["'])[^"']*(?<end>["'])""")]
	private static partial Regex DeclaredEncoding();
}

/// <summary>
/// Makes the class it is on, which must be partial, make the resource named
/// <paramref name="objectName"/> in the XRC file at <paramref name="path"/>, relative to the
/// project, with a <c>Create</c> method, and give the resource, and each child of it with a name,
/// as a property of its type: the window or menu bar it is, such as a <see cref="Frame"/>, as a
/// property named after its type, a named control as a property named after it, such as
/// <c>OkButton</c> for "ok_button" or "m_okButton", and a named menu item or tool as the id it
/// sends, such as <c>OpenId</c>. WxKit's source generator writes the class, which embeds the file,
/// so nothing ships beside the application. The file is one of the project's
/// <c>AdditionalFiles</c>, as WxKit makes every <c>.xrc</c> file in it.
/// </summary>
/// <example>
/// <code>
/// [Xrc("MainFrame.xrc", "main_frame")]
/// internal sealed partial class MainWindow;
///
/// MainWindow main = MainWindow.Create();
/// main.OkButton.Click += (_, _) =&gt; main.Frame.Close();
/// main.Frame.Show();
/// </code>
/// </example>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class XrcAttribute(string path, string objectName) : Attribute {
	/// <summary>The XRC file's path, relative to the project.</summary>
	public string Path { get; } = path;

	/// <summary>The name of the resource in it, its top-level object's name attribute.</summary>
	public string ObjectName { get; } = objectName;
}
