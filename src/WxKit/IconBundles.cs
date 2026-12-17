using WxKit.Interop;

namespace WxKit;

internal static unsafe class IconBundle {
	// Frees the bundle.
	internal static IReadOnlyList<Icon> Take(WxkObject* bundle) {
		if (bundle is null) return [];
		try {
			int count = checked((int)WxKitNative.IconBundleGetCount(bundle));
			List<Icon> icons = new(count);
			for (int index = 0; index < count; index++) {
				if (Icon.Take(WxKitNative.IconBundleGetIcon(bundle, (nuint)index)) is Icon icon) icons.Add(icon);
			}
			return icons.AsReadOnly();
		} finally {
			WxKitNative.ObjectFree(bundle);
		}
	}
}

public unsafe partial class TopLevelWindow {
	/// <summary>
	/// The window's icon in each size it has, from which each place that shows it, such as the
	/// title bar, the taskbar, and the task switcher, takes the size that fits. Setting
	/// <see cref="Icon"/> gives it one. Wraps GetIcons and SetIcons.
	/// </summary>
	public IReadOnlyList<Icon> Icons {
		get => IconBundle.Take(WxKitNative.TopLevelWindowGetIcons(Native));
		set {
			ArgumentNullException.ThrowIfNull(value);
			Icon[] icons = [.. value];
			nint[] handles = new nint[icons.Length];
			for (int index = 0; index < icons.Length; index++) handles[index] = (nint)(icons[index] ?? throw new ArgumentNullException(nameof(value), "A list of icons cannot hold null.")).Native;
			fixed (nint* pointer = handles) WxKitNative.TopLevelWindowSetIcons(Native, (WxkObject**)pointer, (nuint)handles.Length);
			GC.KeepAlive(icons);
		}
	}
}

public static unsafe partial class ArtProvider {
	/// <summary>
	/// The icon an art provider has for an ID in each size it has, as for a window's
	/// <see cref="TopLevelWindow.Icons"/>, or none when no provider has it.
	/// </summary>
	public static IReadOnlyList<Icon> GetIconBundle(string id, string client = ArtClient.Other) {
		ArgumentNullException.ThrowIfNull(id);
		ArgumentNullException.ThrowIfNull(client);
		Application.VerifyAccess();
		fixed (char* idText = id)
		fixed (char* clientText = client) return IconBundle.Take(WxKitNative.ArtProviderGetIconBundle(idText, NativeString.Length(id), clientText, NativeString.Length(client)));
	}
}
