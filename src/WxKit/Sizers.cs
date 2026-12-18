using WxKit.Interop;

namespace WxKit;

/// <summary>
/// Lays out a window's children, so they move and resize with it. Wraps wxSizer. A sizer belongs
/// to the window it is set on, or the sizer it is added to, and is destroyed with it.
/// </summary>
public abstract unsafe class Sizer {
	private WxkSizer* _native;
	private object? _owner;
	private List<Sizer>? _children;

	private protected Sizer(WxkSizer* native) {
		Application.VerifyAccess();
		_native = native is not null ? native : throw new InvalidOperationException($"wxWidgets could not create the {GetType().Name}.");
	}

	/// <summary>Frees a sizer that never got an owner, on the GUI thread.</summary>
	~Sizer() {
		if (_native is null || _owner is not null) return;
		GuiThreadRelease.Free((WxkObject*)_native);
	}

	/// <summary>Whether wxWidgets has destroyed the sizer, along with the window or sizer that owned it.</summary>
	public bool IsDisposed => _native is null;

	internal WxkSizer* Native {
		get {
			Application.VerifyAccess();
			return _native is not null ? _native : throw new ObjectDisposedException(GetType().Name, "wxWidgets has destroyed this sizer, along with the window it belonged to.");
		}
	}

	/// <summary>
	/// Adds a window, laid out as <paramref name="flags"/> say, after the items already there.
	/// A window can be an item of one sizer at a time, so one in another sizer is refused with
	/// <see cref="InvalidOperationException"/>: <see cref="Detach(Window)"/> it first.
	/// </summary>
	public void Add(Window window, SizerFlags flags = default) {
		ArgumentNullException.ThrowIfNull(window);
		WxkSizer* native = Native;
		WxkWindow* item = window.Native;
		if (WxKitNative.WindowGetContainingSizer(item) is not null) throw new InvalidOperationException("The window is already in a sizer. Detach it from that one first.");
		WxKitNative.SizerAddWindowIntIntInt(native, item, flags.ProportionValue, flags.FlagsValue, Border(flags));
	}

	/// <summary>Adds a sizer inside this one, which then owns it.</summary>
	public void Add(Sizer sizer, SizerFlags flags = default) => WxKitNative.SizerAddSizerIntIntInt(Native, Adopt(sizer), flags.ProportionValue, flags.FlagsValue, Border(flags));

	/// <summary>Adds empty space of a fixed size.</summary>
	public void AddSpacer(int size) => WxKitNative.SizerAddSpacer(Native, size);

	/// <summary>Adds empty space that grows to take up room, in proportion to the other items.</summary>
	public void AddStretchSpacer(int proportion = 1) => WxKitNative.SizerAddStretchSpacer(Native, proportion);

	/// <summary>How many items the sizer has, counting windows, sizers, and spacers, but not the items of the sizers inside it. Wraps GetItemCount.</summary>
	public int ItemCount => checked((int)WxKitNative.SizerGetItemCount(Native));

	/// <summary>
	/// Shows or hides a window that is an item of the sizer, or with <paramref name="recursive"/>,
	/// of a sizer inside it, and returns false if it is none. A hidden item takes no room, and
	/// neither does its border, once the window the sizer lays out is laid out again with
	/// <see cref="Window.Layout"/>. Wraps Show.
	/// </summary>
	public bool Show(Window window, bool show = true, bool recursive = false) {
		ArgumentNullException.ThrowIfNull(window);
		return WxKitNative.SizerShowWindowBoolBool(Native, window.Native, show ? (byte)1 : (byte)0, recursive ? (byte)1 : (byte)0) != 0;
	}

	/// <summary>
	/// Shows or hides every item of a sizer that is an item of this one, or with
	/// <paramref name="recursive"/>, of a sizer inside it, and returns false if it is none. Its
	/// spacers are hidden too, which hiding its windows leaves, so a hidden sizer takes no room
	/// once <see cref="Window.Layout"/> lays the window out again. Wraps Show.
	/// </summary>
	public bool Show(Sizer sizer, bool show = true, bool recursive = false) {
		ArgumentNullException.ThrowIfNull(sizer);
		return WxKitNative.SizerShowSizerBoolBool(Native, sizer.Native, show ? (byte)1 : (byte)0, recursive ? (byte)1 : (byte)0) != 0;
	}

	/// <summary>
	/// Shows or hides the item at <paramref name="index"/>, a window, a sizer, or a spacer. The
	/// index is from 0 to <see cref="ItemCount"/> - 1, or it throws
	/// <see cref="ArgumentOutOfRangeException"/>. Call <see cref="Window.Layout"/> afterwards, as
	/// for a window. Wraps Show.
	/// </summary>
	public void Show(int index, bool show = true) {
		WxkSizer* native = CheckIndex(index);
		WxKitNative.SizerShowSizeTBool(native, (nuint)index, show ? (byte)1 : (byte)0);
	}

	/// <summary>Hides a window as <see cref="Show(Window, bool, bool)"/> does, and returns false if it is no item. Wraps Hide.</summary>
	public bool Hide(Window window, bool recursive = false) => Show(window, false, recursive);

	/// <summary>Hides a sizer's items as <see cref="Show(Sizer, bool, bool)"/> does, and returns false if it is no item. Wraps Hide.</summary>
	public bool Hide(Sizer sizer, bool recursive = false) => Show(sizer, false, recursive);

	/// <summary>Hides the item at <paramref name="index"/>, as <see cref="Show(int, bool)"/> does. Wraps Hide.</summary>
	public void Hide(int index) => Show(index, false);

	/// <summary>
	/// Whether a window that is an item of the sizer, not of a sizer inside it, is shown. A window
	/// that isn't one is refused with <see cref="ArgumentException"/>. Wraps IsShown.
	/// </summary>
	public bool IsShown(Window window) {
		ArgumentNullException.ThrowIfNull(window);
		WxkSizer* native = Native;
		WxkWindow* item = window.Native;
		if (WxKitNative.WindowGetContainingSizer(item) != native) throw new ArgumentException("The window is not an item of this sizer.", nameof(window));
		return WxKitNative.SizerIsShownWindow(native, item) != 0;
	}

	/// <summary>
	/// Whether a sizer that is an item of this one, not of a sizer inside it, is shown, which it is
	/// while any of its items is. A sizer that isn't one is refused with
	/// <see cref="ArgumentException"/>. Wraps IsShown.
	/// </summary>
	public bool IsShown(Sizer sizer) {
		WxkSizer* native = Native;
		WxkSizer* item = Child(sizer);
		return WxKitNative.SizerIsShownSizer(native, item) != 0;
	}

	/// <summary>
	/// Whether the item at <paramref name="index"/> is shown, which a sizer is while any of its
	/// items is. The index is from 0 to <see cref="ItemCount"/> - 1, or it throws
	/// <see cref="ArgumentOutOfRangeException"/>. Wraps IsShown.
	/// </summary>
	public bool IsShown(int index) => WxKitNative.SizerIsShownSizeT(CheckIndex(index), (nuint)index) != 0;

	/// <summary>
	/// Takes a window out of the sizer without destroying it, and returns false if it isn't an item
	/// of the sizer itself. The window stays a child of its parent, where it was, and can be added
	/// to this sizer or another one again. Wraps Detach.
	/// </summary>
	public bool Detach(Window window) {
		ArgumentNullException.ThrowIfNull(window);
		return WxKitNative.SizerDetachWindow(Native, window.Native) != 0;
	}

	/// <summary>
	/// Takes a sizer out of this one without destroying it, and returns false if it isn't an item
	/// of this sizer itself. The sizer then belongs to no one, as a new one does, and can be added
	/// to a sizer or set on a window again, and its items go with it. Wraps Detach.
	/// </summary>
	public bool Detach(Sizer sizer) {
		ArgumentNullException.ThrowIfNull(sizer);
		WxkSizer* native = Native;
		WxkSizer* item = sizer.Native;
		if (!ReferenceEquals(sizer._owner, this) || WxKitNative.SizerDetachSizer(native, item) == 0) return false;
		Release(sizer);
		return true;
	}

	/// <summary>
	/// Takes the item at <paramref name="index"/> out of the sizer: a window or a sizer without
	/// destroying it, as <see cref="Detach(Window)"/> and <see cref="Detach(Sizer)"/> do, and a
	/// spacer. The index is from 0 to <see cref="ItemCount"/> - 1, or it throws
	/// <see cref="ArgumentOutOfRangeException"/>. Wraps Detach.
	/// </summary>
	public void Detach(int index) {
		WxkSizer* native = CheckIndex(index);
		Sizer? sizer = ChildAt(index);
		WxKitNative.SizerDetachInt(native, index);
		if (sizer is not null) Release(sizer);
	}

	/// <summary>
	/// Takes a sizer out of this one and destroys it, with the sizers inside it, and returns false
	/// if it isn't an item of this sizer itself. Its windows are not destroyed: they stay children
	/// of their parent, in no sizer. Wraps Remove.
	/// </summary>
	public bool Remove(Sizer sizer) {
		ArgumentNullException.ThrowIfNull(sizer);
		WxkSizer* native = Native;
		WxkSizer* item = sizer.Native;
		if (!ReferenceEquals(sizer._owner, this) || WxKitNative.SizerRemoveSizer(native, item) == 0) return false;
		Forget(sizer);
		return true;
	}

	/// <summary>
	/// Takes the item at <paramref name="index"/> out of the sizer and destroys it if it is a sizer
	/// or a spacer, as <see cref="Remove(Sizer)"/> does. A window is taken out but not destroyed,
	/// as <see cref="Detach(Window)"/> does. The index is from 0 to <see cref="ItemCount"/> - 1, or
	/// it throws <see cref="ArgumentOutOfRangeException"/>. Wraps Remove.
	/// </summary>
	public void Remove(int index) {
		WxkSizer* native = CheckIndex(index);
		Sizer? sizer = ChildAt(index);
		WxKitNative.SizerRemoveInt(native, index);
		if (sizer is not null) Forget(sizer);
	}

	/// <summary>
	/// Puts <paramref name="newWindow"/> where <paramref name="oldWindow"/> is, in this sizer or,
	/// with <paramref name="recursive"/>, in a sizer inside it, laid out the same way, and returns
	/// false if the old window is in neither. The old window is taken out without being destroyed,
	/// as <see cref="Detach(Window)"/> does. A new window that is in a sizer already is refused with
	/// <see cref="InvalidOperationException"/>. Wraps Replace.
	/// </summary>
	public bool Replace(Window oldWindow, Window newWindow, bool recursive = false) {
		ArgumentNullException.ThrowIfNull(oldWindow);
		ArgumentNullException.ThrowIfNull(newWindow);
		WxkSizer* native = Native;
		WxkWindow* old = oldWindow.Native;
		WxkWindow* replacement = newWindow.Native;
		if (WxKitNative.WindowGetContainingSizer(replacement) is not null) throw new InvalidOperationException("The new window is already in a sizer. Detach it from that one first.");
		return WxKitNative.SizerReplaceWindowWindowBool(native, old, replacement, recursive ? (byte)1 : (byte)0) != 0;
	}

	/// <summary>
	/// Puts <paramref name="newSizer"/> where <paramref name="oldSizer"/> is, in this sizer or, with
	/// <paramref name="recursive"/>, in a sizer inside it, laid out the same way, and returns false
	/// if the old sizer is in neither. The old sizer is destroyed, as <see cref="Remove(Sizer)"/>
	/// does, and the new one belongs to the sizer the old one was in. A new sizer that already
	/// belongs to a window or a sizer is refused with <see cref="InvalidOperationException"/>, and
	/// one this sizer is in with <see cref="ArgumentException"/>. Wraps Replace.
	/// </summary>
	public bool Replace(Sizer oldSizer, Sizer newSizer, bool recursive = false) {
		ArgumentNullException.ThrowIfNull(oldSizer);
		ArgumentNullException.ThrowIfNull(newSizer);
		_ = Native;
		WxkSizer* old = oldSizer.Native;
		_ = newSizer.Native;
		if (oldSizer._owner is not Sizer owner || !(ReferenceEquals(owner, this) || (recursive && owner.IsWithin(this)))) return false;
		WxkSizer* ownerNative = owner.Native;
		WxkSizer* replacement = owner.Adopt(newSizer);
		if (WxKitNative.SizerReplaceSizerSizerBool(ownerNative, old, replacement, 0) == 0) {
			owner.Release(newSizer);
			return false;
		}
		// wxWidgets gives the new sizer the item, but not the window it lays out, as Add does.
		WxKitNative.SizerSetContainingWindow(replacement, WxKitNative.SizerGetContainingWindow(ownerNative));
		owner.Forget(oldSizer);
		return true;
	}

	/// <summary>
	/// Takes every item out of the sizer, destroying the sizers and spacers. Windows are destroyed
	/// with <paramref name="destroyWindows"/>, those of the sizers inside it included, and are
	/// otherwise left as <see cref="Detach(Window)"/> leaves them. Wraps Clear.
	/// </summary>
	public void Clear(bool destroyWindows = false) {
		WxKitNative.SizerClear(Native, destroyWindows ? (byte)1 : (byte)0);
		if (_children is null) return;
		foreach (Sizer child in _children) child.MarkDestroyed();
		_children = null;
	}

	private protected static int Border(SizerFlags flags) => flags.BorderValue < 0 ? WxKitNative.SizerFlagsGetDefaultBorder() : flags.BorderValue;

	private protected WxkSizer* Adopt(Sizer sizer) {
		ArgumentNullException.ThrowIfNull(sizer);
		_ = Native;
		if (ReferenceEquals(sizer, this) || IsWithin(sizer)) throw new ArgumentException("A sizer cannot contain itself, or a sizer it is in.", nameof(sizer));
		sizer.Claim(this);
		(_children ??= []).Add(sizer);
		return sizer.Native;
	}

	// Whether the sizer is inside ancestor, at any depth.
	private bool IsWithin(Sizer ancestor) {
		for (object? owner = _owner; owner is Sizer sizer; owner = sizer._owner) {
			if (ReferenceEquals(sizer, ancestor)) return true;
		}
		return false;
	}

	private WxkSizer* CheckIndex(int index) {
		WxkSizer* native = Native;
		ArgumentOutOfRangeException.ThrowIfNegative(index);
		ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, checked((int)WxKitNative.SizerGetItemCount(native)));
		return native;
	}

	private WxkSizer* Child(Sizer sizer) {
		ArgumentNullException.ThrowIfNull(sizer);
		WxkSizer* item = sizer.Native;
		if (!ReferenceEquals(sizer._owner, this)) throw new ArgumentException("The sizer is not an item of this sizer.", nameof(sizer));
		return item;
	}

	// The sizer of the item at index, if it is one WxKit made.
	private Sizer? ChildAt(int index) {
		WxkSizer* item = WxKitNative.SizerGetItemSizer(Native, (nuint)index);
		if (item is null || _children is null) return null;
		foreach (Sizer child in _children) {
			if (child._native == item) return child;
		}
		return null;
	}

	// The sizer is out of this one, and belongs to no one.
	private void Release(Sizer child) {
		_children?.Remove(child);
		child._owner = null;
	}

	// wxWidgets destroyed the sizer, as an item of this one.
	private void Forget(Sizer child) {
		_children?.Remove(child);
		child.MarkDestroyed();
	}

	internal void MarkDestroyed() {
		_native = null;
		if (_children is not null) {
			foreach (Sizer child in _children) child.MarkDestroyed();
		}
		_children = null;
		GC.SuppressFinalize(this);
	}

	internal void Claim(object owner) {
		_ = Native;
		if (_owner is not null) throw new InvalidOperationException("The sizer already belongs to a window or another sizer.");
		_owner = owner;
	}
}

/// <summary>
/// How a sizer lays out one item: how much it grows, how it aligns, and its border. Wraps
/// wxSizerFlags. Each method returns a copy with the change, so calls chain:
/// <c>new SizerFlags(1).Expand().Border()</c>.
/// </summary>
public readonly struct SizerFlags {
	private const int ExpandFlag = 0x2000;
	private const int ShapedFlag = 0x4000;
	private const int AlignCenterHorizontal = 0x0100;
	private const int AlignRight = 0x0200;
	private const int AlignBottom = 0x0400;
	private const int AlignCenterVertical = 0x0800;
	private const int HorizontalAlignment = AlignCenterHorizontal | AlignRight;
	private const int VerticalAlignment = AlignCenterVertical | AlignBottom;

	private readonly int _proportion;
	private readonly int _flags;
	private readonly int _border;
	private readonly bool _defaultBorder;

	/// <summary>Flags for an item that grows by <paramref name="proportion"/> shares of the spare room, or not at all for 0.</summary>
	public SizerFlags(int proportion) : this(proportion, 0, 0, false) {
	}

	private SizerFlags(int proportion, int flags, int border, bool defaultBorder) {
		_proportion = proportion;
		_flags = flags;
		_border = border;
		_defaultBorder = defaultBorder;
	}

	/// <summary>An item that does not grow, with no border.</summary>
	public static SizerFlags Default => default;

	internal int ProportionValue => _proportion;

	internal int FlagsValue => _flags;

	internal int BorderValue => _defaultBorder ? -1 : _border;

	/// <summary>How much of the space left over in the sizer's direction the item gets, in proportion to the others', or 0 to keep its own size.</summary>
	public SizerFlags Proportion(int proportion) => new(proportion, _flags, _border, _defaultBorder);

	/// <summary>Fills the space the sizer gives the item across its direction.</summary>
	public SizerFlags Expand() => WithFlags(_flags | ExpandFlag);

	/// <summary>Grows the item while keeping its shape.</summary>
	public SizerFlags Shaped() => WithFlags(_flags | ShapedFlag);

	/// <summary>Centers the item in the space the sizer gives it, both ways.</summary>
	public SizerFlags Center() => WithFlags((_flags & ~(HorizontalAlignment | VerticalAlignment)) | AlignCenterHorizontal | AlignCenterVertical);

	/// <summary>Centers the item horizontally in the space the sizer gives it.</summary>
	public SizerFlags CenterHorizontal() => WithFlags((_flags & ~HorizontalAlignment) | AlignCenterHorizontal);

	/// <summary>Centers the item vertically in the space the sizer gives it.</summary>
	public SizerFlags CenterVertical() => WithFlags((_flags & ~VerticalAlignment) | AlignCenterVertical);

	/// <summary>Puts the item at the left of the space the sizer gives it, as it is by default.</summary>
	public SizerFlags Left() => WithFlags(_flags & ~HorizontalAlignment);

	/// <summary>Puts the item at the right of the space the sizer gives it.</summary>
	public SizerFlags Right() => WithFlags((_flags & ~HorizontalAlignment) | AlignRight);

	/// <summary>Puts the item at the top of the space the sizer gives it, as it is by default.</summary>
	public SizerFlags Top() => WithFlags(_flags & ~VerticalAlignment);

	/// <summary>Puts the item at the bottom of the space the sizer gives it.</summary>
	public SizerFlags Bottom() => WithFlags((_flags & ~VerticalAlignment) | AlignBottom);

	/// <summary>Adds the platform's standard border on the given sides, scaled for the display.</summary>
	public SizerFlags Border(Direction direction = Direction.All) => new(_proportion, (_flags & ~(int)Direction.All) | (int)direction, 0, true);

	/// <summary>Adds a border of <paramref name="pixels"/> on the given sides.</summary>
	public SizerFlags Border(Direction direction, int pixels) {
		ArgumentOutOfRangeException.ThrowIfNegative(pixels);
		return new(_proportion, (_flags & ~(int)Direction.All) | (int)direction, pixels, false);
	}

	private SizerFlags WithFlags(int flags) => new(_proportion, flags, _border, _defaultBorder);
}
