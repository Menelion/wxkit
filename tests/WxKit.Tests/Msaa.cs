using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace WxKit.Tests;

[SupportedOSPlatform("windows")]
internal static partial class Msaa {
	public const int RoleClient = 0x0A;
	public const int RoleTable = 0x18;
	public const int RoleCell = 0x1D;
	public const int RoleList = 0x21;
	public const int RoleListItem = 0x22;
	public const int RoleStaticText = 0x29;
	public const int StateFocused = 0x04;
	public const int StateSelected = 0x02;
	private const uint ObjectIdClient = 0xFFFFFFFC;

	public static IAccessible Of(Window window) {
		Guid accessibleId = typeof(IAccessible).GUID;
		Marshal.ThrowExceptionForHR(AccessibleObjectFromWindow(window.NativeHandle, ObjectIdClient, ref accessibleId, out nint unknown));
		try {
			return (IAccessible)Marshal.GetObjectForIUnknown(unknown);
		} finally {
			Marshal.Release(unknown);
		}
	}

	// Names the window through MSAA's dynamic annotation, as wxWidgets names a control that has an
	// accessible object of its own, and says whether a client reads the name, then takes it away.
	public static bool AnnotationNames(Window window, string name) {
		IAccPropServices services = (IAccPropServices)new AccPropServices();
		Guid nameProperty = NameProperty;
		services.SetHwndPropStr(window.NativeHandle, ObjectIdClient, 0, nameProperty, name);
		try {
			return Of(window).GetName(0) == name;
		} finally {
			services.ClearHwndProps(window.NativeHandle, ObjectIdClient, 0, ref nameProperty, 1);
		}
	}

	// PROPID_ACC_NAME.
	private static readonly Guid NameProperty = new("608d3df8-8128-4aa7-a428-f55e49267291");

	[LibraryImport("oleacc.dll")]
	private static partial int AccessibleObjectFromWindow(nint window, uint objectId, ref Guid interfaceId, out nint accessible);
}

// In vtable order. A child id of 0 is the object itself.
[ComImport]
[Guid("618736E0-3C3D-11CF-810C-00AA00389B71")]
[InterfaceType(ComInterfaceType.InterfaceIsDual)]
internal interface IAccessible {
	[return: MarshalAs(UnmanagedType.IDispatch)]
	object GetParent();

	int GetChildCount();

	[return: MarshalAs(UnmanagedType.IDispatch)]
	object GetChild([MarshalAs(UnmanagedType.Struct)] object child);

	[return: MarshalAs(UnmanagedType.BStr)]
	string GetName([MarshalAs(UnmanagedType.Struct)] object child);

	[return: MarshalAs(UnmanagedType.BStr)]
	string GetValue([MarshalAs(UnmanagedType.Struct)] object child);

	[return: MarshalAs(UnmanagedType.BStr)]
	string GetDescription([MarshalAs(UnmanagedType.Struct)] object child);

	[return: MarshalAs(UnmanagedType.Struct)]
	object GetRole([MarshalAs(UnmanagedType.Struct)] object child);

	[return: MarshalAs(UnmanagedType.Struct)]
	object GetState([MarshalAs(UnmanagedType.Struct)] object child);

	[return: MarshalAs(UnmanagedType.BStr)]
	string GetHelp([MarshalAs(UnmanagedType.Struct)] object child);

	int GetHelpTopic([MarshalAs(UnmanagedType.BStr)] out string helpFile, [MarshalAs(UnmanagedType.Struct)] object child);

	[return: MarshalAs(UnmanagedType.BStr)]
	string GetKeyboardShortcut([MarshalAs(UnmanagedType.Struct)] object child);

	[return: MarshalAs(UnmanagedType.Struct)]
	object GetFocus();

	[return: MarshalAs(UnmanagedType.Struct)]
	object GetSelection();

	[return: MarshalAs(UnmanagedType.BStr)]
	string GetDefaultAction([MarshalAs(UnmanagedType.Struct)] object child);

	void Select(int flags, [MarshalAs(UnmanagedType.Struct)] object child);

	void Location(out int left, out int top, out int width, out int height, [MarshalAs(UnmanagedType.Struct)] object child);

	[return: MarshalAs(UnmanagedType.Struct)]
	object Navigate(int direction, [MarshalAs(UnmanagedType.Struct)] object start);

	[return: MarshalAs(UnmanagedType.Struct)]
	object HitTest(int left, int top);

	void DoDefaultAction([MarshalAs(UnmanagedType.Struct)] object child);
}

// In vtable order, up to ClearHwndProps; the methods not called take no arguments here.
[ComImport]
[Guid("6E26E776-04F0-495D-80E4-3330352E3169")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IAccPropServices {
	void SetPropValue();

	void SetPropServer();

	void ClearProps();

	void SetHwndProp();

	void SetHwndPropStr(nint window, uint objectId, uint childId, Guid property, [MarshalAs(UnmanagedType.LPWStr)] string value);

	void SetHwndPropServer();

	void ClearHwndProps(nint window, uint objectId, uint childId, ref Guid properties, int count);
}

[ComImport]
[Guid("B5F8350B-0548-48B1-A6EE-88BD00B4A5E7")]
internal class AccPropServices {
}
