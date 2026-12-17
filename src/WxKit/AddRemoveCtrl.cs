using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using WxKit.Interop;

namespace WxKit;

/// <remarks>
/// Make the control that shows the items, such as a <see cref="ListBox"/>, with this control as its
/// parent, and give it to <see cref="SetItemsControl"/>. The buttons are named Add and Remove, in the
/// user's language, for screen readers and as their tooltips, until
/// <see cref="SetButtonsToolTips"/> names them otherwise.
/// </remarks>
public unsafe partial class AddRemoveCtrl {
	private static bool _callbacksSet;
	private bool _hasItems;

	/// <summary>
	/// Sets the control that shows the items, a child of this one, and what the buttons do. It can be
	/// set once. Wraps SetAdaptor.
	/// </summary>
	/// <param name="items">The control that shows the items, made with this control as its parent.</param>
	/// <param name="add">Adds an item, such as by asking the user for it, when the add button is pressed.</param>
	/// <param name="remove">Removes the selected item, when the remove button is pressed.</param>
	/// <param name="canAdd">Whether an item can be added now, which enables the add button, or null for always.</param>
	/// <param name="canRemove">Whether the selected item can be removed now, such as whether there is one, or null for always.</param>
	public void SetItemsControl(Window items, Action add, Action remove, Func<bool>? canAdd = null, Func<bool>? canRemove = null) {
		ArgumentNullException.ThrowIfNull(items);
		ArgumentNullException.ThrowIfNull(add);
		ArgumentNullException.ThrowIfNull(remove);
		if (_hasItems) throw new InvalidOperationException("The control already has the control that shows its items.");
		if (!ReferenceEquals(items.Parent, this)) throw new ArgumentException("The control that shows the items must be a child of this one.", nameof(items));
		SetCallbacks();
		GCHandle handle = GCHandle.Alloc(new Adaptor(add, remove, canAdd, canRemove));
		if (WxKitNative.AddRemoveCtrlSetAdaptor(Native, items.Native, (void*)GCHandle.ToIntPtr(handle)) == 0) {
			handle.Free();
			throw new InvalidOperationException("The control did not take the control that shows its items.");
		}
		_hasItems = true;
	}

	/// <summary>
	/// Sets the buttons' tooltips, which are also their names for screen readers, as for a list
	/// whose items are of a kind, such as "Add account" and "Remove account". Can be called once
	/// <see cref="SetItemsControl"/> has been.
	/// </summary>
	public void SetButtonsToolTips(string add, string remove) {
		ArgumentException.ThrowIfNullOrEmpty(add);
		ArgumentException.ThrowIfNullOrEmpty(remove);
		WxkWindow* native = Native;
		if (!_hasItems) throw new InvalidOperationException("The buttons are made by SetItemsControl.");
		fixed (char* addText = add)
		fixed (char* removeText = remove) WxKitNative.AddRemoveCtrlSetButtonsToolTips(native, addText, NativeString.Length(add), removeText, NativeString.Length(remove));
	}

	private static void SetCallbacks() {
		if (_callbacksSet) return;
		_callbacksSet = true;
		WxKitNative.AddRemoveCtrlSetCallbacks(&Can, &Act, &Free);
	}

	private static Adaptor? Of(void* userdata) => GCHandle.FromIntPtr((nint)userdata).Target as Adaptor;

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	private static byte Can(void* userdata, byte add) {
		try {
			if (Of(userdata) is not Adaptor adaptor) return 0;
			Func<bool>? can = add != 0 ? adaptor.CanAdd : adaptor.CanRemove;
			return can is null || can() ? (byte)1 : (byte)0;
		} catch (Exception error) {
			Application.ReportException(error);
			return 0;
		}
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	private static void Act(void* userdata, byte add) {
		try {
			if (Of(userdata) is not Adaptor adaptor) return;
			if (add != 0) adaptor.Add();
			else adaptor.Remove();
		} catch (Exception error) {
			Application.ReportException(error);
		}
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	private static void Free(void* userdata) => GCHandle.FromIntPtr((nint)userdata).Free();

	private sealed record Adaptor(Action Add, Action Remove, Func<bool>? CanAdd, Func<bool>? CanRemove);
}
