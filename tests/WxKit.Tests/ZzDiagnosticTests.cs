using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace WxKit.Tests;

[System.Runtime.Versioning.SupportedOSPlatform("windows")]
public partial class ZzDiagnosticTests {
	private const uint ObjectIdClient = 0xFFFFFFFC;
	private const uint GetObjectMessage = 0x003D;

	[LibraryImport("user32.dll", EntryPoint = "SendMessageW")]
	private static partial nint Send(nint window, uint message, nint wParam, nint lParam);

	[LibraryImport("oleacc.dll")]
	private static partial int AccessibleObjectFromWindow(nint window, uint objectId, ref Guid interfaceId, out nint accessible);

	[LibraryImport("ole32.dll")]
	private static partial int CoCreateInstance(ref Guid classId, nint outer, uint context, ref Guid interfaceId, out nint instance);

	[LibraryImport("user32.dll", EntryPoint = "GetClassNameW", StringMarshalling = StringMarshalling.Utf16)]
	private static partial int GetClassName(nint window, [Out] char[] name, int length);

	private static readonly Guid AccPropServicesClass = new("b5f8350b-0548-48b1-a6ee-88bd00b4a5e7");
	private static readonly Guid AccPropServicesInterface = new("6e26e776-04f0-495d-80e4-3330352e3169");
	private static readonly Guid NameProperty = new("608d3df8-8128-4aa7-a428-f55e49267291");

	[UnmanagedFunctionPointer(CallingConvention.StdCall, CharSet = CharSet.Unicode)]
	private delegate int SetHwndPropStrMethod(nint services, nint window, uint objectId, uint childId, Guid property, string value);

	// IAccPropServices::SetHwndPropStr is the fifth method after IUnknown's three: slot 7.
	private static int SetHwndPropStr(nint services, nint window, string name) {
		nint vtable = Marshal.ReadIntPtr(services);
		var method = Marshal.GetDelegateForFunctionPointer<SetHwndPropStrMethod>(Marshal.ReadIntPtr(vtable, 7 * nint.Size));
		return method(services, window, ObjectIdClient, 0, NameProperty, name);
	}

	private static string ModuleVersion(string name) {
		foreach (ProcessModule module in Process.GetCurrentProcess().Modules) {
			if (string.Equals(module.ModuleName, name, StringComparison.OrdinalIgnoreCase)) return $"{module.FileName} {module.FileVersionInfo.FileVersion}";
		}
		string path = Path.Combine(Environment.SystemDirectory, name);
		return File.Exists(path) ? $"{path} (not loaded) {FileVersionInfo.GetVersionInfo(path).FileVersion}" : $"{name} missing";
	}

	private static IAccessible AccessibleOf(nint window) {
		Guid accessibleId = typeof(IAccessible).GUID;
		Marshal.ThrowExceptionForHR(AccessibleObjectFromWindow(window, ObjectIdClient, ref accessibleId, out nint unknown));
		try {
			return (IAccessible)Marshal.GetObjectForIUnknown(unknown);
		} finally {
			Marshal.Release(unknown);
		}
	}

	private static string Describe(nint window) {
		try {
			IAccessible accessible = AccessibleOf(window);
			string value;
			try { value = accessible.GetValue(0) ?? "(null)"; } catch (Exception error) { value = error.GetType().Name; }
			if (value.Length > 20) value = value[..20];
			return $"role {accessible.GetRole(0)}, name '{accessible.GetName(0)}', value '{value}', type {accessible.GetType().Name}";
		} catch (Exception error) {
			return $"failed: {error.Message}";
		}
	}

	private static string ClassName(nint window) {
		char[] name = new char[256];
		int length = GetClassName(window, name, name.Length);
		return new string(name, 0, length);
	}

	[LibraryImport("uiautomationcore.dll")]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static partial bool UiaClientsAreListening();

	[Fact]
	public Task ReportsNativeAccessibleNameDetails() => Gui.WithFrame(frame => Report(frame, "plain"));

	[Fact]
	public Task ReportsNativeAccessibleNameDetailsAfterAWebView() => Gui.WithFrame(async frame => {
		Frame other = new(null, "Web");
		WebView view = new(other);
		TaskCompletionSource loaded = new(TaskCreationOptions.RunContinuationsAsynchronously);
		view.Loaded += (_, _) => loaded.TrySetResult();
		other.Show();
		view.NavigateToString("<html><body>Page</body></html>");
		await loaded.Task.WaitAsync(TimeSpan.FromSeconds(30));
		await Report(frame, "after a web view");
	}, TimeSpan.FromMinutes(1));

	private static async Task Report(Frame frame, string title) {
		StringBuilder report = new();
		report.AppendLine($"--- {title}: UIAutomationCore {ModuleVersion("UIAutomationCore.dll")}, clients listening {UiaClientsAreListening()}");
		report.AppendLine($"OS {Environment.OSVersion} {RuntimeInformation.OSDescription} {RuntimeInformation.ProcessArchitecture}");
		Panel panel = new(frame);
		TextCtrl named = new(panel, "abc", style: TextCtrlStyle.MultiLine | TextCtrlStyle.Rich2);
		TextCtrl probe = new(panel, "def", style: TextCtrlStyle.MultiLine | TextCtrlStyle.Rich2);
		TextCtrl direct = new(panel, "ghi", style: TextCtrlStyle.MultiLine | TextCtrlStyle.Rich2);
		TextCtrl plain = new(panel, "jkl", style: TextCtrlStyle.MultiLine);
		TextCtrl plainDirect = new(panel, "mno", style: TextCtrlStyle.MultiLine);
		BoxSizer sizer = new(Orientation.Vertical);
		foreach (Window window in new Window[] { named, probe, direct, plain, plainDirect }) sizer.Add(window, new SizerFlags(1).Expand());
		panel.Sizer = sizer;
		frame.Show();
		await Task.Delay(200);
		report.AppendLine(ModuleVersion("msftedit.dll"));
		report.AppendLine(ModuleVersion("oleacc.dll"));
		report.AppendLine(ModuleVersion("riched20.dll"));
		report.AppendLine($"rich class '{ClassName(named.NativeHandle)}', plain class '{ClassName(plain.NativeHandle)}'");
		report.AppendLine($"before naming: named {Describe(named.NativeHandle)}");
		nint result = Send(probe.NativeHandle, GetObjectMessage, 0, unchecked((nint)ObjectIdClient));
		report.AppendLine($"WM_GETOBJECT OBJID_CLIENT on a rich control: 0x{result:X}");
		nint plainResult = Send(plain.NativeHandle, GetObjectMessage, 0, unchecked((nint)ObjectIdClient));
		report.AppendLine($"WM_GETOBJECT OBJID_CLIENT on a plain control: 0x{plainResult:X}");
		named.SetAccessibleName("Code");
		plain.SetAccessibleName("Plain");
		report.AppendLine($"after SetAccessibleName: named {Describe(named.NativeHandle)}");
		report.AppendLine($"after SetAccessibleName: plain {Describe(plain.NativeHandle)}");
		Guid classId = AccPropServicesClass;
		Guid interfaceId = AccPropServicesInterface;
		int created = CoCreateInstance(ref classId, 0, 1, ref interfaceId, out nint services);
		report.AppendLine($"CoCreateInstance(CLSID_AccPropServices): 0x{created:X8}");
		if (created == 0) {
			report.AppendLine($"SetHwndPropStr on a rich control: 0x{SetHwndPropStr(services, direct.NativeHandle, "Direct"):X8}");
			report.AppendLine($"SetHwndPropStr on a plain control: 0x{SetHwndPropStr(services, plainDirect.NativeHandle, "PlainDirect"):X8}");
			Marshal.Release(services);
		}
		report.AppendLine($"direct rich, same thread: {Describe(direct.NativeHandle)}");
		report.AppendLine($"direct plain, same thread: {Describe(plainDirect.NativeHandle)}");
		nint namedHandle = named.NativeHandle;
		nint directHandle = direct.NativeHandle;
		nint plainDirectHandle = plainDirect.NativeHandle;
		string other = await Task.Run(() => $"named {Describe(namedHandle)}; direct {Describe(directHandle)}; plain direct {Describe(plainDirectHandle)}");
		report.AppendLine($"from another thread: {other}");
		report.AppendLine($"at the end: UIAutomationCore {ModuleVersion("UIAutomationCore.dll")}, clients listening {UiaClientsAreListening()}");
		Assert.Fail(report.ToString());
	}
}
