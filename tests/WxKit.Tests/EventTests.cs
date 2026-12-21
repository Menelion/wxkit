namespace WxKit.Tests;

public class EventTests {
	[Fact]
	public Task RaisesTextChangedWhenTheValueIsSet() => Gui.WithFrame(frame => {
		TextCtrl text = new(frame);
		List<(object? Sender, string Value)> changes = [];
		text.TextChanged += (sender, e) => changes.Add((sender, e.Text));
		text.Value = "hello";
		var change = Assert.Single(changes);
		Assert.Same(text, change.Sender);
		Assert.Equal("hello", change.Value);
	});

	[Fact]
	public Task RaisesASearchControlsTextChanged() => Gui.WithFrame(frame => {
		SearchCtrl search = new(frame);
		List<(object? Sender, string Value)> changes = [];
		search.TextChanged += (sender, e) => changes.Add((sender, e.Text));
		search.Value = "books";
		var change = Assert.Single(changes);
		Assert.Same(search, change.Sender);
		Assert.Equal("books", change.Value);
	});

	[Fact]
	public Task DoesNotRaiseTextChangedForChangeValue() => Gui.WithFrame(frame => {
		TextCtrl text = new(frame);
		int changes = 0;
		text.TextChanged += (_, _) => changes++;
		text.ChangeValue("quiet");
		Assert.Equal(0, changes);
		Assert.Equal("quiet", text.Value);
	});

	[Fact]
	public Task CallsEveryHandlerAndStopsCallingRemovedOnes() => Gui.WithFrame(frame => {
		TextCtrl text = new(frame);
		List<string> calls = [];
		EventHandler<CommandEventArgs> first = (_, _) => calls.Add("first");
		EventHandler<CommandEventArgs> second = (_, _) => calls.Add("second");
		text.TextChanged += first;
		text.TextChanged += second;
		text.Value = "one";
		text.TextChanged -= first;
		text.Value = "two";
		text.TextChanged -= second;
		text.Value = "three";
		Assert.Equal(["first", "second", "second"], calls);
	});

	[Fact]
	public Task MakesEventsUnusableAfterTheirHandlersReturn() => Gui.WithFrame(frame => {
		TextCtrl text = new(frame);
		CommandEventArgs? kept = null;
		text.TextChanged += (_, e) => kept = e;
		text.Value = "kept";
		Assert.NotNull(kept);
		Assert.Throws<ObjectDisposedException>(() => kept.Text);
	});

	[Fact]
	public Task ReportsTheObjectAnEventCameFrom() => Gui.WithFrame(frame => {
		TextCtrl text = new(frame);
		EvtHandler? source = null;
		text.TextChanged += (_, e) => source = e.EventObject;
		text.Value = "source";
		Assert.Same(text, source);
	});

	[Fact]
	public Task LetsSkippedCommandEventsReachTheParent() => Gui.WithFrame(frame => {
		Panel panel = new(frame);
		TextCtrl text = new(panel);
		List<string> calls = [];
		text.TextChanged += (_, e) => {
			calls.Add("text");
			if (text.Value == "skip") e.Skip();
		};
		panel.Bind(EventType.TextChanged, (_, _) => calls.Add("panel"));
		text.Value = "keep";
		text.Value = "skip";
		Assert.Equal(["text", "text", "panel"], calls);
	});

	[Fact]
	public Task RaisesClickWhenAButtonIsClicked() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Clicks are sent as Windows messages.");
		Button button = new(frame, "&Go");
		object? sender = null;
		button.Click += (s, _) => sender = s;
		Win32.Click(button);
		Assert.Same(button, sender);
	});

	[Fact]
	public Task RaisesClickWhenAMenuItemIsChosen() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Menu commands are sent as Windows messages.");
		Menu menu = new();
		MenuItem item = menu.Append(StandardId.Any, "&Custom");
		MenuBar bar = new();
		bar.Append(menu, "&File");
		frame.MenuBar = bar;
		object? sender = null;
		int id = 0;
		item.Click += (s, e) => {
			sender = s;
			id = e.Id;
		};
		Win32.ChooseMenuItem(frame, item);
		Assert.Same(item, sender);
		Assert.Equal(item.Id, id);
	});

	[Fact]
	public Task GivesKeyEventsTheirKey() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Keys are sent as Windows messages.");
		TextCtrl text = new(frame);
		KeyCode? keyCode = null;
		text.KeyDown += (_, e) => keyCode = e.KeyCode;
		Win32.PressKey(text, 'A');
		// A letter's code is its character, which KeyCode has no name for.
		Assert.Equal((KeyCode)'A', keyCode);
	});

	// A combination nothing else is likely to have registered.
	[Fact]
	public Task RaisesHotKeyPressedWithTheHotKeysId() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Hot keys are sent as Windows messages.");
		const int id = 0x2A17;
		Assert.True(frame.RegisterHotKey(id, KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Shift, KeyCode.F23));
		try {
			List<(object? Sender, int Id, KeyCode KeyCode, KeyModifiers Modifiers)> presses = [];
			frame.HotKeyPressed += (sender, e) => presses.Add((sender, e.Id, e.KeyCode, e.Modifiers));
			// MOD_ALT, MOD_CONTROL, and MOD_SHIFT, and VK_F23.
			Win32.PressHotKey(frame, id, 0x0001 | 0x0002 | 0x0004, 0x86);
			var press = Assert.Single(presses);
			Assert.Same(frame, press.Sender);
			Assert.Equal(id, press.Id);
			Assert.Equal(KeyCode.F23, press.KeyCode);
			Assert.Equal(KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Shift, press.Modifiers);
		} finally {
			Assert.True(frame.UnregisterHotKey(id));
		}
	});

	[Fact]
	public Task RaisesPowerSuspendedAndResumed() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Power events are sent as Windows messages.");
		List<(object? Sender, string Name)> raised = [];
		frame.PowerSuspended += (sender, _) => raised.Add((sender, "suspended"));
		frame.PowerResumed += (sender, _) => raised.Add((sender, "resumed"));
		Win32.Suspend(frame);
		Win32.Resume(frame);
		Assert.Equal([(frame, "suspended"), (frame, "resumed")], raised);
	});

	// Linux only keeps the system awake, and only with systemd's logind, which a runner may not have.
	[Fact]
	public Task KeepsTheScreenOnWhileHeld() => Gui.Run(() => {
		Assert.SkipWhen(OperatingSystem.IsLinux(), "Linux can't keep the screen on.");
		Assert.True(PowerResource.Acquire(PowerResourceKind.Screen, "WxKit's tests"));
		PowerResource.Release(PowerResourceKind.Screen);
	});

	[Fact]
	public Task RaisesDisplayChanged() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Display changes are sent as Windows messages.");
		List<object?> senders = [];
		frame.DisplayChanged += (sender, _) => senders.Add(sender);
		Win32.ChangeDisplay(frame, 1920, 1080);
		Assert.Same(frame, Assert.Single(senders));
	});

	[Fact]
	public Task RaisesSystemMetricChangedInTheWindowAndItsChildren() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "System metric changes are sent as Windows messages.");
		Panel panel = new(frame);
		List<(object? Sender, ChangedSystemMetric Metric)> changes = [];
		frame.SystemMetricChanged += (sender, e) => changes.Add((sender, e.Metric));
		panel.SystemMetricChanged += (sender, e) => changes.Add((sender, e.Metric));
		Win32.ChangeCursorSize(frame);
		Assert.Equal([(frame, ChangedSystemMetric.CursorSize), (panel, ChangedSystemMetric.CursorSize)], changes);
	});

	[Fact]
	public Task LetsSizeChangingChangeTheNewBounds() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Resizing is sent as a Windows message.");
		List<(object? Sender, Rect Bounds)> resizes = [];
		frame.SizeChanging += (sender, e) => {
			resizes.Add((sender, e.Rect));
			e.Rect = new Rect(10, 20, 400, 300);
		};
		Win32.NativeRect given = Win32.Resize(frame, new Win32.NativeRect(10, 20, 310, 220));
		var resize = Assert.Single(resizes);
		Assert.Same(frame, resize.Sender);
		Assert.Equal(new Rect(10, 20, 300, 200), resize.Bounds);
		Assert.Equal(new Win32.NativeRect(10, 20, 410, 320), given);
	});

	[Fact]
	public Task RaisesScrollEventsWhenATextControlsScrollBarIsUsed() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Scroll bars are used through Windows messages.");
		TextCtrl text = LongText(frame);
		List<(object? Sender, string Event, Orientation Orientation, int Position, int FirstLine)> scrolls = [];
		void Record(object? sender, string name, ScrollWinEventArgs e) {
			scrolls.Add((sender, name, e.Orientation, e.Position, Win32.FirstVisibleLine(text)));
			e.Skip();
		}
		text.ScrollWinLineDown += (sender, e) => Record(sender, "LineDown", e);
		text.ScrollWinPageDown += (sender, e) => Record(sender, "PageDown", e);
		text.ScrollWinThumbTrack += (sender, e) => Record(sender, "ThumbTrack", e);
		text.ScrollWinThumbRelease += (sender, e) => Record(sender, "ThumbRelease", e);
		text.ScrollWinBottom += (sender, e) => Record(sender, "Bottom", e);
		text.ScrollWinTop += (sender, e) => Record(sender, "Top", e);
		Win32.UseScrollBar(text, Win32.ScrollRequest.LineDown);
		Assert.Equal(1, Win32.FirstVisibleLine(text));
		Win32.UseScrollBar(text, Win32.ScrollRequest.PageDown);
		Assert.True(Win32.FirstVisibleLine(text) > 1);
		Win32.UseScrollBar(text, Win32.ScrollRequest.ThumbTrack, 50);
		Win32.UseScrollBar(text, Win32.ScrollRequest.ThumbPosition, 50);
		Win32.UseScrollBar(text, Win32.ScrollRequest.Bottom);
		Assert.True(Win32.FirstVisibleLine(text) > 200);
		Win32.UseScrollBar(text, Win32.ScrollRequest.Top);
		Assert.Equal(0, Win32.FirstVisibleLine(text));
		Assert.Equal(["LineDown", "PageDown", "ThumbTrack", "ThumbRelease", "Bottom", "Top"], scrolls.Select(static scroll => scroll.Event));
		Assert.All(scrolls, scroll => {
			Assert.Same(text, scroll.Sender);
			Assert.Equal(Orientation.Vertical, scroll.Orientation);
		});
		// The event comes before the control scrolls, so the first line is still the top.
		Assert.True(scrolls[2].Position > 0);
		Assert.Equal(0, scrolls[0].FirstLine);
	});

	// AppendText scrolls a Rich2 control to its end with a Bottom.
	[Fact]
	public Task RaisesScrollEventsWhenATextControlIsScrolledAsItsScrollBarWould() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Scrolling a text control is a Windows message.");
		TextCtrl text = LongText(frame);
		List<string> scrolls = [];
		text.ScrollWinLineDown += (_, e) => {
			scrolls.Add("LineDown");
			e.Skip();
		};
		text.ScrollWinPageDown += (_, e) => {
			scrolls.Add("PageDown");
			e.Skip();
		};
		text.ScrollWinBottom += (_, e) => {
			scrolls.Add("Bottom");
			e.Skip();
		};
		Assert.True(text.ScrollLines(2));
		Assert.True(text.ScrollPages(1));
		text.AppendText("\nThe end");
		Assert.Equal(["LineDown", "LineDown", "PageDown", "Bottom"], scrolls);
	});

	// RichEdit scrolls itself for these without a WM_VSCROLL.
	[Fact]
	public Task RaisesNoScrollEventWhenATextControlScrollsItself() => Gui.WithFrame(async frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Scrolling a text control is a Windows message.");
		TextCtrl text = LongText(frame);
		int scrolls = 0;
		void Count(object? sender, ScrollWinEventArgs e) {
			scrolls++;
			e.Skip();
		}
		text.ScrollWinTop += Count;
		text.ScrollWinBottom += Count;
		text.ScrollWinLineUp += Count;
		text.ScrollWinLineDown += Count;
		text.ScrollWinPageUp += Count;
		text.ScrollWinPageDown += Count;
		text.ScrollWinThumbTrack += Count;
		text.ScrollWinThumbRelease += Count;
		Win32.ScrollLinesOf(text, 10);
		Assert.Equal(10, Win32.FirstVisibleLine(text));
		// RichEdit scrolls for the wheel smoothly, over the next moments.
		Win32.TurnWheelDown(text);
		try {
			await Gui.WaitUntil(() => Win32.FirstVisibleLine(text) > 10, TimeSpan.FromSeconds(3));
		} catch (TimeoutException) {
			Assert.Equal(0, scrolls);
			Assert.Skip("RichEdit did not scroll for the wheel in time.");
		}
		int beforeKey = Win32.FirstVisibleLine(text);
		Win32.PressPageDown(text);
		Assert.True(Win32.FirstVisibleLine(text) > beforeKey);
		text.ShowPosition(0);
		Assert.Equal(0, Win32.FirstVisibleLine(text));
		Assert.Equal(0, scrolls);
	});

	[Fact]
	public Task KeepsATextControlFromScrollingUnlessTheScrollEventIsSkipped() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Scroll bars are used through Windows messages.");
		TextCtrl text = LongText(frame);
		int scrolls = 0;
		text.ScrollWinLineDown += (_, _) => scrolls++;
		Win32.UseScrollBar(text, Win32.ScrollRequest.LineDown);
		Assert.Equal(1, scrolls);
		Assert.Equal(0, Win32.FirstVisibleLine(text));
	});

	// wxGTK keeps a text control's scroll bar only for ScrollLines and ScrollPages.
	[Fact]
	public Task RaisesNoScrollEventForATextControlOnLinuxOrMacOS() => Gui.WithFrame(async frame => {
		Assert.SkipWhen(OperatingSystem.IsWindows(), "On Windows, a text control's scroll bar raises the scroll events.");
		TextCtrl text = LongText(frame);
		List<string> scrolls = RecordScrolls(text);
		if (OperatingSystem.IsLinux()) {
			// GTK lays out the text's lines over the next moments, and its scroll bar has a range once it has.
			await Gui.WaitUntil(() => text.GetScrollRange(Orientation.Vertical) > text.GetScrollThumb(Orientation.Vertical));
			Assert.True(text.ScrollLines(3));
			Assert.True(text.ScrollPages(1));
		} else {
			text.ScrollLines(3);
			text.ScrollPages(1);
		}
		text.AppendText("\nThe end");
		text.ShowPosition(0);
		await Task.Delay(100);
		Assert.Empty(scrolls);
	});

	// Windows sends a WM_VSCROLL per line, and wxGTK one event per move: a thumb track unless it moved by one.
	[Fact]
	public Task RaisesScrollEventsAsAScrolledWindowScrolls() => Gui.WithFrame(frame => {
		ScrolledWindow window = LongPanel(frame);
		List<string> scrolls = RecordScrolls(window);
		window.ScrollLines(1);
		Assert.SkipWhen(OperatingSystem.IsMacOS(), "macOS raises no scroll event for ScrollLines.");
		Assert.Equal(["LineDown"], scrolls);
		Assert.Equal(1, window.ViewStart.Y);
		Assert.True(window.ScrollPages(1));
		Assert.Equal(["LineDown", "PageDown"], scrolls);
		Assert.True(window.ViewStart.Y > 1);
		scrolls.Clear();
		Assert.True(window.ScrollLines(3));
		Assert.Equal(OperatingSystem.IsWindows() ? ["LineDown", "LineDown", "LineDown"] : ["ThumbTrack"], scrolls);
	});

	// GTK moves the scroll bar before wxWidgets raises the event.
	[Fact]
	public Task KeepsAScrolledWindowFromScrollingUnlessTheScrollEventIsSkipped() => Gui.WithFrame(frame => {
		Assert.SkipWhen(OperatingSystem.IsMacOS(), "macOS raises no scroll event for ScrollLines.");
		ScrolledWindow window = LongPanel(frame);
		List<string> scrolls = RecordScrolls(window, skip: false);
		window.ScrollLines(1);
		Assert.Equal(["LineDown"], scrolls);
		Assert.Equal(0, window.ViewStart.Y);
		Assert.Equal(OperatingSystem.IsLinux() ? 1 : 0, window.GetScrollPosition(Orientation.Vertical));
	});

	internal static ScrolledWindow LongPanel(Frame frame) {
		frame.ClientSize = new Size(400, 300);
		ScrolledWindow window = new(frame);
		window.SetScrollRate(10, 10);
		window.VirtualSize = new Size(400, 3000);
		frame.Layout();
		frame.Show();
		return window;
	}

	internal static List<string> RecordScrolls(Window window, bool skip = true) {
		List<string> scrolls = [];
		void Record(string name, ScrollWinEventArgs e) {
			scrolls.Add(name);
			if (skip) e.Skip();
		}
		window.ScrollWinTop += (_, e) => Record("Top", e);
		window.ScrollWinBottom += (_, e) => Record("Bottom", e);
		window.ScrollWinLineUp += (_, e) => Record("LineUp", e);
		window.ScrollWinLineDown += (_, e) => Record("LineDown", e);
		window.ScrollWinPageUp += (_, e) => Record("PageUp", e);
		window.ScrollWinPageDown += (_, e) => Record("PageDown", e);
		window.ScrollWinThumbTrack += (_, e) => Record("ThumbTrack", e);
		window.ScrollWinThumbRelease += (_, e) => Record("ThumbRelease", e);
		return scrolls;
	}

	internal static TextCtrl LongText(Frame frame) {
		frame.ClientSize = new Size(400, 300);
		TextCtrl text = new(frame, string.Join("\n", Enumerable.Range(1, 300).Select(static line => $"Line {line}")), style: TextCtrlStyle.MultiLine | TextCtrlStyle.Rich2 | TextCtrlStyle.DontWrap);
		frame.Layout();
		frame.Show();
		// RichEdit lays out lines lazily and scrolls only as far as it has, so this lays them all out.
		text.ShowPosition(text.LastPosition);
		text.ShowPosition(0);
		return text;
	}

	// No test can send WM_GESTURE, whose handle only the system makes, so this only takes and lets go of handlers.
	[Fact]
	public Task TakesAHandlerForEachGesture() => Gui.WithFrame(frame => {
		Panel panel = new(frame);
		int gestures = 0;
		EventHandler<PanGestureEventArgs> pan = (_, e) => gestures += e.Delta.X;
		EventHandler<ZoomGestureEventArgs> zoom = (_, e) => gestures += (int)e.ZoomFactor;
		EventHandler<RotateGestureEventArgs> rotate = (_, e) => gestures += (int)e.RotationAngle;
		EventHandler<TwoFingerTapEventArgs> twoFingerTap = (_, e) => gestures += e.Position.X;
		EventHandler<LongPressEventArgs> longPress = (_, e) => gestures += e.IsGestureStart ? 1 : 0;
		EventHandler<PressAndTapEventArgs> pressAndTap = (_, e) => gestures += e.IsGestureEnd ? 1 : 0;
		panel.Panned += pan;
		panel.Pinched += zoom;
		panel.Rotated += rotate;
		panel.TwoFingerTapped += twoFingerTap;
		panel.LongPressed += longPress;
		panel.PressedAndTapped += pressAndTap;
		bool enabled = panel.EnableTouchEvents(TouchEvents.AllGestures);
		if (OperatingSystem.IsWindows()) Assert.True(enabled);
		panel.Panned -= pan;
		panel.Pinched -= zoom;
		panel.Rotated -= rotate;
		panel.TwoFingerTapped -= twoFingerTap;
		panel.LongPressed -= longPress;
		panel.PressedAndTapped -= pressAndTap;
		Assert.True(panel.EnableTouchEvents(TouchEvents.None) || !OperatingSystem.IsWindows());
		Assert.Equal(0, gestures);
	});

	[Fact]
	public Task GivesSizeEventsTheNewSize() => Gui.WithFrame(frame => {
		Size? reported = null;
		frame.SizeChanged += (_, e) => {
			reported = e.Size;
			e.Skip();
		};
		frame.Size = new Size(300, 200);
		Assert.Equal(new Size(300, 200), reported);
	});

	[Fact]
	public Task ReportsExceptionsFromHandlers() => Gui.WithFrame(frame => {
		TextCtrl text = new(frame);
		text.TextChanged += (_, _) => throw new InvalidOperationException("handler");
		text.Value = "throw";
		Exception error = Assert.Single(Gui.TakeUnhandled());
		Assert.Equal("handler", error.Message);
	});

	[Fact]
	public Task BindsEventsFromAnIdRange() => Gui.WithFrame(frame => {
		Panel panel = new(frame);
		TextCtrl first = new(panel, id: 100);
		TextCtrl second = new(panel, id: 101);
		TextCtrl outside = new(panel, id: 200);
		List<int> ids = [];
		panel.Bind(EventType.TextChanged, 100, 101, (_, e) => ids.Add(e.Id));
		first.Value = "a";
		second.Value = "b";
		outside.Value = "c";
		Assert.Equal([100, 101], ids);
	});
}

public class CloseTests {
	[Fact]
	public Task ClosesAndDestroysWhenNothingCancels() => Gui.Run(async () => {
		Frame frame = new(null, "Close");
		int closings = 0;
		frame.Closing += (_, _) => closings++;
		Assert.True(frame.Close());
		await Gui.WaitUntil(() => frame.IsDisposed);
		Assert.Equal(1, closings);
	});

	[Fact]
	public Task StaysOpenWhenAHandlerCancels() => Gui.WithFrame(async frame => {
		frame.Closing += (_, e) => e.Cancel = true;
		Assert.False(frame.Close());
		await Task.Delay(20);
		Assert.False(frame.IsDisposed);
	});

	[Fact]
	public Task KeepsAPageWhenAHandlerCancels() => Gui.WithFrame(frame => {
		Notebook book = new(frame);
		book.AddPage(new Panel(book), "One");
		book.AddPage(new Panel(book), "Two");
		bool cancel = true;
		book.PageChanging += (_, e) => {
			Assert.False(e.Cancel);
			e.Cancel = true;
			Assert.True(e.Cancel);
			e.Cancel = cancel;
		};
		book.Selection = 1;
		Assert.Equal(0, book.Selection);
		cancel = false;
		book.Selection = 1;
		Assert.Equal(1, book.Selection);
	});

	[Fact]
	public Task CannotCancelAForcedClose() => Gui.Run(async () => {
		Frame frame = new(null, "Forced");
		bool? canCancel = null;
		frame.Closing += (_, e) => {
			canCancel = e.CanCancel;
			Assert.Throws<InvalidOperationException>(() => e.Cancel = true);
		};
		frame.Close(force: true);
		await Gui.WaitUntil(() => frame.IsDisposed);
		Assert.False(canCancel);
	});

	[Fact]
	public Task ClosesWhenTheLastHandlerIsRemoved() => Gui.Run(async () => {
		Frame frame = new(null, "Removed");
		EventHandler<CloseEventArgs> cancel = (_, e) => e.Cancel = true;
		frame.Closing += cancel;
		Assert.False(frame.Close());
		frame.Closing -= cancel;
		Assert.True(frame.Close());
		await Gui.WaitUntil(() => frame.IsDisposed);
	});
}
