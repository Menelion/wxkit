using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using WxKit.Interop;

namespace WxKit;

/// <summary>The state a cell of a <see cref="DataViewCtrl"/> is drawn in. Wraps wxDataViewCellRenderState.</summary>
[Flags]
public enum DataViewCellRenderState {
	/// <summary>None of the others.</summary>
	None = 0,

	/// <summary>The cell's row is selected. Wraps wxDATAVIEW_CELL_SELECTED.</summary>
	Selected = 1,

	/// <summary>The pointer is over the cell. Wraps wxDATAVIEW_CELL_PRELIT.</summary>
	Hot = 2,

	/// <summary>The cell is disabled, as the model's IsEnabled says. Wraps wxDATAVIEW_CELL_INSENSITIVE.</summary>
	Disabled = 4,

	/// <summary>The cell's row has the keyboard focus. Wraps wxDATAVIEW_CELL_FOCUSED.</summary>
	Focused = 8,
}

/// <summary>
/// Draws the cells of one <see cref="DataViewCtrl"/> column, which
/// <see cref="DataViewCtrl.AppendColumn"/> or <see cref="DataViewCtrl.PrependColumn"/> adds, with
/// what the model gives as their values. It can also do something when the user activates a cell,
/// and give an editor for it. Wraps wxDataViewCustomRenderer.
/// </summary>
/// <remarks>
/// <para>
/// A renderer draws one column, and the column keeps it alive until the column is deleted. The
/// control sets <see cref="Value"/> to a cell's value before each call it makes for that cell, and
/// the value can be of any type <see cref="DataViewModel"/> takes.
/// </para>
/// <para>
/// Screen readers can't see what <see cref="Render"/> draws, so they read
/// <see cref="GetAccessibleDescription"/> instead, on Windows and macOS. By default it's the
/// value's text, which a renderer that draws a value as something else, such as a rating as stars,
/// should override with words.
/// </para>
/// <para>An exception in a member the control calls goes to <see cref="Application.UnhandledException"/>.</para>
/// </remarks>
public abstract unsafe class DataViewCustomRenderer {
	private static bool _callbacksSet;
	private WxkObject* _native;

	/// <summary>Whether a column shows the renderer, from when it's added until it's deleted.</summary>
	public bool IsInColumn => _native is not null;

	/// <summary>
	/// The value of the cell the control is drawing, measuring, describing, or editing, as the model
	/// gave it, or null for a cell without one. Only valid in a member the control calls.
	/// </summary>
	protected object? Value {
		get {
			WxkObject* native = NativeOrThrow;
			using NativeVariant value = new(null);
			WxKitNative.ManagedRendererGetValue(native, value.Handle);
			return NativeVariant.Get(value.Handle);
		}
	}

	/// <summary>
	/// The style the model's GetCellStyle gave the cell being drawn, or null for none, for a renderer
	/// that draws in its colors. <see cref="RenderText"/> already uses it.
	/// </summary>
	protected DataViewCellStyle? CellStyle {
		get {
			WxkObject* native = NativeOrThrow;
			WxkColor foreground;
			WxkColor background;
			byte bold;
			byte italic;
			byte strikethrough;
			if (WxKitNative.ManagedRendererGetStyle(native, &foreground, &background, &bold, &italic, &strikethrough) == 0) return null;
			return new DataViewCellStyle {
				ForegroundColor = Color.FromNative(foreground),
				BackgroundColor = Color.FromNative(background),
				IsBold = bold != 0,
				IsItalic = italic != 0,
				IsStrikethrough = strikethrough != 0,
			};
		}
	}

	private WxkObject* NativeOrThrow => _native is not null ? _native : throw new InvalidOperationException("Only a renderer that a column shows has a cell to read.");

	/// <summary>Draws the cell's <see cref="Value"/> in <paramref name="cell"/>, which the control has filled with its background.</summary>
	protected abstract void Render(DC dc, Rect cell, DataViewCellRenderState state);

	/// <summary>The size the cell's <see cref="Value"/> needs, which the control uses for the row's height and to fit the column.</summary>
	protected abstract Size GetSize();

	/// <summary>
	/// What screen readers read for the cell's <see cref="Value"/>. The default is its text: a
	/// string as it is, a number in the current culture, true or false, or a
	/// <see cref="DataViewIconText"/>'s text.
	/// </summary>
	protected virtual string GetAccessibleDescription() => Value switch {
		null => "",
		DataViewIconText iconText => iconText.Text,
		object value => Convert.ToString(value, CultureInfo.CurrentCulture) ?? "",
	};

	/// <summary>
	/// Draws text in the cell as the control's text renderer does, in the cell's style and in the
	/// selected text's color when its row is selected. Call it from <see cref="Render"/>.
	/// </summary>
	/// <param name="dc">The DC <see cref="Render"/> was given.</param>
	/// <param name="text">The text.</param>
	/// <param name="cell">The cell <see cref="Render"/> was given.</param>
	/// <param name="state">The state <see cref="Render"/> was given.</param>
	/// <param name="xOffset">How far from the cell's left the text starts, as after an icon.</param>
	protected void RenderText(DC dc, string text, Rect cell, DataViewCellRenderState state, int xOffset = 0) {
		ArgumentNullException.ThrowIfNull(dc);
		ArgumentNullException.ThrowIfNull(text);
		WxkObject* native = NativeOrThrow;
		fixed (char* data = text) WxKitNative.ManagedRendererRenderText(native, data, NativeString.Length(text), xOffset, cell, dc.Native, (int)state);
	}

	/// <summary>
	/// Does what activating the cell does, as the user double-clicks it, clicks it, or presses Enter
	/// or Space on it, in a column added with <see cref="DataViewCellMode.Activatable"/>. Returns
	/// whether it did something. The default does nothing.
	/// </summary>
	/// <param name="item">The cell's item.</param>
	/// <param name="column">The cell's column in the model.</param>
	/// <param name="cell">Where the cell is.</param>
	/// <param name="mousePosition">Where the user clicked, relative to the cell, or null for the keyboard.</param>
	protected virtual bool ActivateCell(DataViewItem item, int column, Rect cell, Point? mousePosition) => false;

	/// <summary>
	/// Whether the renderer gives an editor, through <see cref="CreateEditor"/>, in a column added
	/// with <see cref="DataViewCellMode.Editable"/>. The default is false. Windows and Linux edit
	/// with it; macOS doesn't.
	/// </summary>
	protected virtual bool HasEditor => false;

	/// <summary>
	/// Creates a control in <paramref name="parent"/>, at <paramref name="cell"/>, to edit
	/// <paramref name="value"/> in, which the data view destroys once editing ends. The control
	/// wants Enter to end editing and Escape to cancel it, as a single-line <see cref="TextCtrl"/>
	/// made with <see cref="TextCtrlStyle.ProcessEnter"/> does.
	/// </summary>
	protected virtual Control? CreateEditor(Window parent, Rect cell, object? value) => null;

	/// <summary>
	/// Reads the edited value out of the control <see cref="CreateEditor"/> made, for the model's
	/// SetValue. Returns false to discard the edit.
	/// </summary>
	protected virtual bool TryGetEditorValue(Control editor, out object? value) {
		value = null;
		return false;
	}

	internal DataViewColumn AddTo(DataViewCtrl view, bool prepend, string label, int modelColumn, DataViewCellMode mode, int width, Alignment alignment, DataViewColumnFlags flags) {
		ArgumentNullException.ThrowIfNull(label);
		ArgumentOutOfRangeException.ThrowIfNegative(modelColumn);
		if (_native is not null) throw new InvalidOperationException("The renderer already draws a column. Give each column a renderer of its own.");
		WxkWindow* viewNative = view.Native;
		SetCallbacks();
		GCHandle handle = GCHandle.Alloc(this);
		WxkObject* native = WxKitNative.ManagedRendererNew((void*)GCHandle.ToIntPtr(handle), (int)mode);
		if (native is null) {
			handle.Free();
			throw new InvalidOperationException("wxWidgets could not create the renderer.");
		}
		_native = native;
		fixed (char* text = label) return ObjectRegistry.Created(DataViewColumn.Wrap(WxKitNative.DataViewCtrlAddCustomColumn(viewNative, prepend ? (byte)1 : (byte)0, text, NativeString.Length(label), native, modelColumn, width, (int)alignment, (int)flags)));
	}

	private static void SetCallbacks() {
		if (_callbacksSet) return;
		_callbacksSet = true;
		WxKitNative.ManagedRendererSetCallbacks(&CallRender, &CallGetSize, &CallDescribe, &CallActivate, &CallHasEditor, &CallCreateEditor, &CallGetEditorValue, &Free);
	}

	private static DataViewCustomRenderer? Of(void* userdata) => (DataViewCustomRenderer?)GCHandle.FromIntPtr((nint)userdata).Target;

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	private static byte CallRender(void* userdata, WxkObject* dc, Rect cell, int state) {
		try {
			if (Of(userdata) is not DataViewCustomRenderer renderer) return 0;
			using DC lent = DC.Lend(dc);
			renderer.Render(lent, cell, (DataViewCellRenderState)state);
			return 1;
		} catch (Exception error) {
			Application.ReportException(error);
			return 0;
		}
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	private static Size CallGetSize(void* userdata) {
		try {
			return Of(userdata)?.GetSize() ?? default;
		} catch (Exception error) {
			Application.ReportException(error);
			return default;
		}
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	private static WxkString* CallDescribe(void* userdata) {
		try {
			return NativeString.Create(Of(userdata)?.GetAccessibleDescription());
		} catch (Exception error) {
			Application.ReportException(error);
			return null;
		}
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	private static byte CallActivate(void* userdata, Rect cell, void* item, uint column, byte byMouse, Point mouse) {
		try {
			return Of(userdata) is DataViewCustomRenderer renderer && renderer.ActivateCell(new DataViewItem((nint)item), (int)column, cell, byMouse != 0 ? mouse : null) ? (byte)1 : (byte)0;
		} catch (Exception error) {
			Application.ReportException(error);
			return 0;
		}
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	private static byte CallHasEditor(void* userdata) {
		try {
			return Of(userdata)?.HasEditor == true ? (byte)1 : (byte)0;
		} catch (Exception error) {
			Application.ReportException(error);
			return 0;
		}
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	private static WxkWindow* CallCreateEditor(void* userdata, WxkWindow* parent, Rect cell, WxkVariant* value) {
		try {
			if (Of(userdata) is not DataViewCustomRenderer renderer || ObjectRegistry.Wrap<Window>(parent) is not Window owner) return null;
			return Window.NativeOf(renderer.CreateEditor(owner, cell, NativeVariant.Get(value)));
		} catch (Exception error) {
			Application.ReportException(error);
			return null;
		}
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	private static byte CallGetEditorValue(void* userdata, WxkWindow* editor, WxkVariant* value) {
		try {
			if (Of(userdata) is not DataViewCustomRenderer renderer || ObjectRegistry.Wrap<Control>(editor) is not Control control) return 0;
			if (!renderer.TryGetEditorValue(control, out object? edited)) return 0;
			NativeVariant.Set(value, edited);
			return 1;
		} catch (Exception error) {
			Application.ReportException(error);
			return 0;
		}
	}

	// The column deleted the renderer, with itself or as the control went.
	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	private static void Free(void* userdata) {
		GCHandle handle = GCHandle.FromIntPtr((nint)userdata);
		if (handle.Target is DataViewCustomRenderer renderer) renderer._native = null;
		handle.Free();
	}
}

public unsafe partial class DataViewCtrl {
	/// <summary>
	/// Appends a column whose cells <paramref name="renderer"/> draws, with the model's values in
	/// <paramref name="modelColumn"/>. Returns null when the control didn't add it. Wraps
	/// AppendColumn with a wxDataViewColumn of a wxDataViewCustomRenderer.
	/// </summary>
	/// <exception cref="InvalidOperationException">The renderer already draws a column.</exception>
	public DataViewColumn AppendColumn(string label, DataViewCustomRenderer renderer, int modelColumn, DataViewCellMode mode = DataViewCellMode.Inert, int width = ColumnWidth.Default, Alignment alignment = Alignment.Left, DataViewColumnFlags flags = DataViewColumnFlags.Resizable) {
		ArgumentNullException.ThrowIfNull(renderer);
		return renderer.AddTo(this, prepend: false, label, modelColumn, mode, width, alignment, flags);
	}

	/// <summary>
	/// Puts a column whose cells <paramref name="renderer"/> draws before the others, as
	/// <see cref="AppendColumn"/> does after them. Wraps PrependColumn.
	/// </summary>
	/// <exception cref="InvalidOperationException">The renderer already draws a column.</exception>
	public DataViewColumn PrependColumn(string label, DataViewCustomRenderer renderer, int modelColumn, DataViewCellMode mode = DataViewCellMode.Inert, int width = ColumnWidth.Default, Alignment alignment = Alignment.Left, DataViewColumnFlags flags = DataViewColumnFlags.Resizable) {
		ArgumentNullException.ThrowIfNull(renderer);
		return renderer.AddTo(this, prepend: true, label, modelColumn, mode, width, alignment, flags);
	}
}
