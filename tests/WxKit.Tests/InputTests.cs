namespace WxKit.Tests;

public partial class InputTests {
	// The waits add up to less than a test's own timeout, so a test fails at the wait that did not hold.
	private static readonly TimeSpan ActivateWait = TimeSpan.FromSeconds(2);
	private static readonly TimeSpan ProbeWait = TimeSpan.FromSeconds(2);
	private static readonly TimeSpan Wait = TimeSpan.FromSeconds(5);

	[Fact]
	public Task ClicksAButton() => Gui.WithFrame(async frame => {
		Panel panel = new(frame);
		Button button = new(panel, "&Press me", position: new Point(20, 20), size: new Size(120, 40));
		int clicks = 0;
		bool moved = false;
		button.Click += (_, _) => clicks++;
		button.MouseMoved += (_, e) => {
			moved = true;
			e.Skip();
		};
		await Activate(frame, button);
		Size size = button.ClientSize;
		Assert.True(UIActionSimulator.MouseMove(button.ClientToScreen(new Point(size.Width / 2, size.Height / 2))));
		await Probe(() => moved);
		Assert.True(UIActionSimulator.MouseClick());
		await Gui.WaitUntil(() => clicks == 1, Wait);
	});

	[Fact]
	public Task TypesIntoATextControl() => Gui.WithFrame(async frame => {
		TextCtrl text = new(frame);
		List<KeyCode> keys = [];
		text.KeyDown += (_, e) => {
			keys.Add(e.KeyCode);
			e.Skip();
		};
		await Activate(frame, text);
		Assert.True(UIActionSimulator.Text("hello"));
		await Probe(() => keys.Count > 0);
		// Caps Lock, which some screen readers use, can be left on and give HELLO.
		try {
			await Gui.WaitUntil(() => string.Equals(text.Value, "hello", StringComparison.OrdinalIgnoreCase), Wait);
		} catch (TimeoutException) {
			Assert.Fail($"The text control has \"{text.Value}\", after keys {string.Join(", ", keys)}.");
		}
		Assert.Equal((KeyCode)'H', keys[0]);
	});

	[Fact]
	public Task ChoosesAMenuItemByItsShortcut() => Gui.WithFrame(async frame => {
		Menu menu = new();
		int chosen = 0;
		menu.Append(6100, "&Mark\tCtrl+M").Click += (_, _) => chosen++;
		MenuBar menuBar = new();
		menuBar.Append(menu, "&Edit");
		frame.MenuBar = menuBar;
		TextCtrl text = new(frame);
		bool typed = false;
		text.KeyDown += (_, e) => {
			typed |= e.KeyCode == KeyCode.Right && e.Modifiers.HasFlag(KeyModifiers.Control);
			e.Skip();
		};
		await Activate(frame, text);
		// Probes with a key the control gets, since the menu bar takes the shortcut first, and WSLg drops modifiers.
		Assert.True(UIActionSimulator.Char(KeyCode.Right, KeyModifiers.Control));
		await Probe(() => typed);
		Assert.True(UIActionSimulator.Char((KeyCode)'M', KeyModifiers.Control));
		await Gui.WaitUntil(() => chosen == 1, Wait);
	});

	[Fact]
	public Task StopsAnsweringTheShortcutOfADeletedMenuItem() => Gui.WithFrame(async frame => {
		Menu menu = new();
		int marked = 0;
		int kept = 0;
		MenuItem mark = menu.Append(6110, "&Mark\tCtrl+M");
		// On the frame, which the command reaches whether or not the item is still there to handle it.
		frame.Bind(EventType.MenuItemClick, 6110, (_, _) => marked++);
		MenuBar menuBar = new();
		menuBar.Append(menu, "&Edit");
		frame.MenuBar = menuBar;
		menu.Delete(mark);
		menu.Insert(0, 6111, "&Keep\tCtrl+K").Click += (_, _) => kept++;
		TextCtrl text = new(frame);
		bool typed = false;
		text.KeyDown += (_, e) => {
			typed |= e.KeyCode == KeyCode.Right && e.Modifiers.HasFlag(KeyModifiers.Control);
			e.Skip();
		};
		await Activate(frame, text);
		Assert.True(UIActionSimulator.Char(KeyCode.Right, KeyModifiers.Control));
		await Probe(() => typed);
		Assert.True(UIActionSimulator.Char((KeyCode)'M', KeyModifiers.Control));
		// The inserted item's shortcut comes after, so once it has arrived, Ctrl+M has been handled.
		Assert.True(UIActionSimulator.Char((KeyCode)'K', KeyModifiers.Control));
		await Gui.WaitUntil(() => kept == 1, Wait);
		Assert.Equal(0, marked);
	});

	[Fact]
	public Task SendsAnAcceleratorsMenuEvent() => Gui.WithFrame(async frame => {
		int chosen = 0;
		frame.Bind(EventType.MenuItemClick, 6200, (_, _) => chosen++);
		frame.Accelerators = [new Accelerator(KeyModifiers.Control, 'k', 6200)];
		TextCtrl text = new(frame);
		bool typed = false;
		text.KeyDown += (_, e) => {
			typed |= e.KeyCode == KeyCode.Right && e.Modifiers.HasFlag(KeyModifiers.Control);
			e.Skip();
		};
		await Activate(frame, text);
		Assert.True(UIActionSimulator.Char(KeyCode.Right, KeyModifiers.Control));
		await Probe(() => typed);
		Assert.True(UIActionSimulator.Char((KeyCode)'K', KeyModifiers.Control));
		await Gui.WaitUntil(() => chosen == 1, Wait);
	});

	[Fact]
	public Task RunsTheCommandAssignedToAKey() => Gui.WithFrame(async frame => {
		StyledTextCtrl editor = new(frame) { Value = "one\ntwo\nthree\nfour" };
		bool typed = false;
		editor.KeyDown += (_, e) => {
			typed = true;
			e.Skip();
		};
		editor.AssignCommandKey(StyledTextKey.Down, StyledTextKeyModifiers.None, StyledTextCommand.DocumentEnd);
		editor.GoToPosition(0);
		await Activate(frame, editor);
		Assert.True(UIActionSimulator.Char(KeyCode.Down));
		await Probe(() => typed);
		await Gui.WaitUntil(() => editor.InsertionPoint == editor.LastPosition, Wait);
	});

	[Fact]
	public Task ScrollsATextControlFromItsScrollBar() => Gui.WithFrame(async frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "The scroll bar's arrow is placed as Windows places it.");
		frame.ClientSize = new Size(400, 300);
		TextCtrl text = new(frame, string.Join("\n", Enumerable.Range(1, 300).Select(static line => $"Line {line}")), style: TextCtrlStyle.MultiLine | TextCtrlStyle.Rich2 | TextCtrlStyle.DontWrap);
		frame.Layout();
		bool moved = false;
		text.MouseMoved += (_, e) => {
			moved = true;
			e.Skip();
		};
		int lineDowns = 0;
		text.ScrollWinLineDown += (_, e) => {
			lineDowns++;
			e.Skip();
		};
		await Activate(frame, text);
		Size size = text.ClientSize;
		Assert.True(UIActionSimulator.MouseMove(text.ClientToScreen(new Point(size.Width / 2, size.Height / 2))));
		await Probe(() => moved);
		int barWidth = SystemSettings.GetMetric(SystemMetric.VerticalScrollBarX, text)!.Value;
		int arrowHeight = SystemSettings.GetMetric(SystemMetric.VerticalScrollBarArrowY, text)!.Value;
		Assert.True(UIActionSimulator.MouseMove(text.ClientToScreen(new Point(size.Width + barWidth / 2, size.Height - arrowHeight / 2))));
		Assert.True(UIActionSimulator.MouseClick());
		await Gui.WaitUntil(() => lineDowns == 1, Wait);
	});

	[Fact]
	public Task ScrollsATextControlFromTheKeyboardWithoutAScrollEvent() => Gui.WithFrame(async frame => {
		TextCtrl text = EventTests.LongText(frame);
		List<string> scrolls = EventTests.RecordScrolls(text);
		bool pressed = false;
		text.KeyDown += (_, e) => {
			pressed = true;
			e.Skip();
		};
		await Activate(frame, text);
		// GTK lays out the text's lines over the next moments, and its scroll bar has a range once it has.
		await Gui.WaitUntil(() => text.GetScrollRange(Orientation.Vertical) > text.GetScrollThumb(Orientation.Vertical), Wait);
		Assert.True(UIActionSimulator.Char(KeyCode.PageDown));
		await Probe(() => pressed);
		await Gui.WaitUntil(() => text.GetScrollPosition(Orientation.Vertical) > 0, Wait);
		Assert.Empty(scrolls);
	});

	[Fact]
	public Task ScrollsAScrolledWindowFromTheKeyboard() => Gui.WithFrame(async frame => {
		ScrolledWindow window = EventTests.LongPanel(frame);
		List<string> scrolls = EventTests.RecordScrolls(window);
		bool pressed = false;
		window.KeyDown += (_, e) => {
			pressed = true;
			e.Skip();
		};
		await Activate(frame, window);
		Assert.True(UIActionSimulator.Char(KeyCode.PageDown));
		await Probe(() => pressed);
		await Gui.WaitUntil(() => window.ViewStart.Y > 0, Wait);
		Assert.Equal(["PageDown"], scrolls);
	});

	private static async Task Activate(Frame frame, Window focus) {
		Assert.SkipWhen(OperatingSystem.IsMacOS(), "macOS only lets an application send input with the accessibility permission, which the test run does not have.");
		frame.Show();
		frame.Raise();
		focus.SetFocus();
		try {
			await Gui.WaitUntil(() => frame.IsActive && Window.FindFocus() == focus && IsInFront(frame), ActivateWait);
		} catch (TimeoutException) {
			Assert.Skip("The system did not make the test's window active, so input would go elsewhere.");
		}
	}

	// On Windows, a window can be its thread's active one while another application's is in front.
	private static bool IsInFront(Frame frame) => !OperatingSystem.IsWindows() || GetForegroundWindow() == frame.NativeHandle;

	[System.Runtime.InteropServices.LibraryImport("user32.dll")]
	private static partial nint GetForegroundWindow();

	private static async Task Probe(Func<bool> arrived) {
		try {
			await Gui.WaitUntil(arrived, ProbeWait);
		} catch (TimeoutException) {
			Assert.Skip("The system did not deliver simulated input to the test's window.");
		}
	}
}
