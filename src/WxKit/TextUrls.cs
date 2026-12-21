using WxKit.Interop;

namespace WxKit;

public unsafe partial class TextUrlEventArgs {
	/// <summary>The link's text, as the control shows it, or empty when the event isn't from a <see cref="TextCtrl"/>.</summary>
	public string Url => EventObject is TextCtrl text ? text.GetRange(UrlStart..UrlEnd) : string.Empty;

	/// <summary>The position in the control's text where the link starts.</summary>
	public int UrlStart => Range.Start;

	/// <summary>The position in the control's text just after the link.</summary>
	public int UrlEnd => Range.End;

	/// <summary>Whether the left button clicked the link, rather than the pointer moving over it or another button being used.</summary>
	public bool IsClick => WxKitNative.TextUrlEventIsClick(Handle) != 0;

	private (int Start, int End) Range {
		get {
			int start, end;
			WxKitNative.TextUrlEventGetRange(Handle, &start, &end);
			return (start, end);
		}
	}
}

public unsafe partial class TextCtrl {
	private EventHandler<TextUrlEventArgs>? _urlClicked;
	private bool _urlsBound;

	/// <summary>
	/// Raised when a link in the text is clicked, for a multi-line control with
	/// <see cref="TextCtrlStyle.AutoUrl"/>, which on Windows has to be a rich one too. For every
	/// mouse event over a link, such as the pointer moving over it, <see cref="EvtHandler.Bind{TEventArgs}(EventType{TEventArgs}, EventHandler{TEventArgs})"/>
	/// <see cref="EventType.TextCtrlUrl"/>. Wraps wxEVT_TEXT_URL.
	/// </summary>
	public event EventHandler<TextUrlEventArgs>? UrlClicked {
		add {
			if (value is null) return;
			if (!_urlsBound) {
				AddHandler(EventType.TextCtrlUrl, StandardId.Any, StandardId.Any, OnUrl, this);
				_urlsBound = true;
			}
			_urlClicked += value;
		}
		remove {
			if (IsDisposed) return;
			Application.VerifyAccess();
			_urlClicked -= value;
		}
	}

	private void OnUrl(object? sender, TextUrlEventArgs e) {
		if (_urlClicked is EventHandler<TextUrlEventArgs> clicked && e.IsClick) clicked(this, e);
		else e.Skip();
	}
}
