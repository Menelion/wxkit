namespace WxKit.Tests;

// Real input, sent through the system as a user's is, so these check that events really arrive,
// not only that a handler can be added. The input goes to the active window, and some machines do
// not deliver simulated input at all, as GitHub's Windows runners do not, so each test first sends
// a probe and is skipped, rather than failed, when nothing arrives. Once input is shown to arrive,
// the event the test is for must too. macOS only lets an application send input with a permission
// CI does not have.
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
		// Caps Lock, which some screen readers use as their key, can leave it on, and makes it HELLO.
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
		// A key with Ctrl held, which the text control receives, shows that input arrives with its
		// modifiers, as it does not under WSLg, before the shortcut, which the menu bar takes before
		// the control sees it.
		Assert.True(UIActionSimulator.Char(KeyCode.Right, KeyModifiers.Control));
		await Probe(() => typed);
		Assert.True(UIActionSimulator.Char((KeyCode)'M', KeyModifiers.Control));
		await Gui.WaitUntil(() => chosen == 1, Wait);
	});

	// A shortcut with no menu item sends its menu event to the frame it is set on, from a control
	// inside it.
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

	// A key assigned a command by Scintilla's code for it runs the command, where KeyCode's code for
	// the same key assigned none.
	[Fact]
	public Task RunsTheCommandAssignedToAKey() => Gui.WithFrame(async frame => {
		StyledTextCtrl editor = new(frame) { Value = "one\ntwo\nthree\nfour" };
		bool typed = false;
		editor.KeyDown += (_, e) => {
			typed = true;
			e.Skip();
		};
		editor.CmdKeyAssign(StyledTextKey.Down, StyledTextKeyModifiers.None, StyledTextCommand.DocumentEnd);
		editor.GoToPosition(0);
		await Activate(frame, editor);
		Assert.True(UIActionSimulator.Char(KeyCode.Down));
		await Probe(() => typed);
		await Gui.WaitUntil(() => editor.InsertionPoint == editor.LastPosition, Wait);
	});

	// A click on the down arrow of a multi-line text control's scroll bar, which on Windows is
	// RichEdit's own, scrolls the control a line, and raises ScrollWinLineDown first.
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
		// The vertical scroll bar is just right of the client area, and its down arrow at the bottom,
		// above the horizontal one.
		int barWidth = SystemSettings.GetMetric(SystemMetric.VerticalScrollBarX, text);
		int arrowHeight = SystemSettings.GetMetric(SystemMetric.VerticalScrollBarArrowY, text);
		Assert.True(UIActionSimulator.MouseMove(text.ClientToScreen(new Point(size.Width + barWidth / 2, size.Height - arrowHeight / 2))));
		Assert.True(UIActionSimulator.MouseClick());
		await Gui.WaitUntil(() => lineDowns == 1, Wait);
	});

	// Page Down scrolls a multi-line text control, which scrolls itself for the keyboard without
	// a scroll event: RichEdit on Windows, and GtkTextView on Linux, whose scroll bar wxGTK raises
	// none for.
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

	// A ScrolledWindow scrolls for the keyboard itself, and raises the scroll event for the key first.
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

	// Shows the frame and focuses the window the input is for, or skips the test when the system
	// will not make the frame active, as it only lets the foreground application take it.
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

	// Simulated input goes to the foreground window, whichever application's it is, so a test
	// sends none unless that is its own. On Windows, a window can be its thread's active one while
	// another application's is in front, which IsActive alone cannot tell.
	private static bool IsInFront(Frame frame) => !OperatingSystem.IsWindows() || GetForegroundWindow() == frame.NativeHandle;

	[System.Runtime.InteropServices.LibraryImport("user32.dll")]
	private static partial nint GetForegroundWindow();

	// Skips the test when no simulated input arrived at all, as on a machine that does not deliver it.
	private static async Task Probe(Func<bool> arrived) {
		try {
			await Gui.WaitUntil(arrived, ProbeWait);
		} catch (TimeoutException) {
			Assert.Skip("The system did not deliver simulated input to the test's window.");
		}
	}
}
