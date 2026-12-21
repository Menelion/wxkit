using WxKit.Interop;

namespace WxKit.Tests;

public class WindowTests {
	[Fact]
	public Task FreezesUntilDisposed() => Gui.WithFrame(frame => {
		WindowFreeze outer = frame.Freeze();
		using (frame.Freeze()) Assert.True(frame.IsFrozen);
		Assert.True(frame.IsFrozen);
		outer.Dispose();
		outer.Dispose();
		Assert.False(frame.IsFrozen);
		Panel panel = new(frame);
		using (panel.Freeze()) panel.Destroy();
	});

	[Fact]
	public Task BelongsToTheExecutable() => Gui.Run(() => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows' windows belong to a module.");
		Frame frame = new(null, "Module");
		Button button = new(frame, "Button");
		Assert.Equal(Win32.ExecutableModule, Win32.ModuleOf(frame));
		Assert.Equal(Win32.ExecutableModule, Win32.ModuleOf(button));
		using Cursor cursor = new(StockCursor.Pencil);
		Assert.True(cursor.IsOk);
		frame.Destroy();
	});

	[Fact]
	public Task KeepsUnicodeTextIntact() => Gui.WithFrame(frame => {
		const string Title = "Ünïcödé ✓ 日本語 🎉";
		frame.Title = Title;
		Assert.Equal(Title, frame.Title);
		Button button = new(frame, Title);
		Assert.Equal(Title, button.Label);
	});

	[Fact]
	public Task KeepsTextWithNullCharactersWhole() => Gui.WithFrame(frame => {
		StaticText text = new(frame, "before\0after");
		Assert.Equal("before\0after", text.Label);
	});

	[Fact]
	public Task ReturnsTheSameObjectForTheSameWindow() => Gui.WithFrame(frame => {
		Panel panel = new(frame);
		Button button = new(panel, "&Go");
		Assert.Same(panel, button.Parent);
		Assert.Same(frame, panel.Parent);
		Assert.Null(frame.Parent);
	});

	[Fact]
	public unsafe Task WrapsWindowsItDidNotCreateInTheirOwnClass() => Gui.WithFrame(frame => {
		fixed (char* label = "Native") {
			WxkWindow* native = WxKitNative.ButtonNew(frame.Native, StandardId.Any, label, 6, Point.Default, Size.Default, 0);
			Button? button = ObjectRegistry.Wrap<Button>(native);
			Assert.NotNull(button);
			Assert.Equal("Native", button.Label);
			Assert.Same(button, ObjectRegistry.Wrap<Window>(native));
			Assert.Same(frame, button.Parent);
		}
	});

	[Fact]
	public Task ShowsHidesEnablesAndDisables() => Gui.WithFrame(frame => {
		Button button = new(frame, "&Go");
		Assert.True(button.IsShown);
		Assert.True(button.Hide());
		Assert.False(button.IsShown);
		button.IsEnabled = false;
		Assert.False(button.IsEnabled);
		button.IsEnabled = true;
		Assert.True(button.IsEnabled);
	});

	[Fact]
	public Task GivesEachWindowAnId() => Gui.WithFrame(frame => {
		Button ok = new(frame, id: StandardId.Ok);
		Assert.Equal(StandardId.Ok, ok.Id);
		Assert.NotEqual(StandardId.Any, new Button(frame, "&Other").Id);
	});

	[Fact]
	public Task GivesAStandardButtonItsStandardLabel() => Gui.WithFrame(frame => {
		Button ok = new(frame, id: StandardId.Ok);
		Assert.NotEqual(string.Empty, ok.Label);
	});

	[Fact]
	public Task HasANativeHandle() => Gui.WithFrame(frame => Assert.NotEqual(0, frame.NativeHandle));

	[Fact]
	public Task DestroysChildrenWithTheirParent() => Gui.Run(async () => {
		Frame frame = new(null, "Parent");
		Panel panel = new(frame);
		Button button = new(panel, "&Go");
		TextCtrl text = new(panel);
		frame.Destroy();
		await Gui.WaitUntil(() => frame.IsDisposed);
		Assert.True(panel.IsDisposed);
		Assert.True(button.IsDisposed);
		Assert.True(text.IsDisposed);
	});

	[Fact]
	public Task RaisesDisposedOnceForEachWindowDestroyed() => Gui.Run(async () => {
		Frame frame = new(null, "Disposed");
		Panel panel = new(frame);
		Button button = new(panel, "&Go");
		List<(object? Sender, bool IsDisposed)> raised = [];
		frame.Disposed += (sender, _) => raised.Add((sender, frame.IsDisposed));
		button.Disposed += (sender, _) => raised.Add((sender, button.IsDisposed));
		EventHandler removed = (_, _) => raised.Add((null, false));
		panel.Disposed += removed;
		panel.Disposed -= removed;
		frame.Destroy();
		await Gui.WaitUntil(() => frame.IsDisposed);
		Assert.Equal([(button, true), (frame, true)], raised);
		Frame other = new(null, "Another");
		Button child = new(other, "&Stop");
		int count = 0;
		child.Disposed += (_, _) => count++;
		Assert.True(child.Destroy());
		Assert.Equal(1, count);
		other.Destroy();
		await Gui.WaitUntil(() => other.IsDisposed);
		Assert.Equal(1, count);
	});

	[Fact]
	public Task RaisesDestroyingOnceWhileTheNativeWindowExists() => Gui.WithFrame(frame => {
		Panel panel = new(frame);
		nint handle = panel.NativeHandle;
		List<string> raised = [];
		panel.Destroying += (sender, _) => {
			Assert.Same(panel, sender);
			Assert.False(panel.IsDisposed);
			Assert.Equal(handle, panel.NativeHandle);
			if (OperatingSystem.IsWindows()) Assert.True(Win32.IsWindow(handle));
			raised.Add("Destroying");
		};
		panel.Disposed += (_, _) => raised.Add("Disposed");
		EventHandler removed = (_, _) => raised.Add("removed");
		panel.Destroying += removed;
		panel.Destroying -= removed;
		Assert.True(panel.Destroy());
		Assert.Equal(["Destroying", "Disposed"], raised);
		if (OperatingSystem.IsWindows()) Assert.False(Win32.IsWindow(handle));
	});

	[Fact]
	public Task RaisesDestroyingOnceForEachWindowDestroyedWithItsParent() => Gui.Run(async () => {
		Frame frame = new(null, "Destroying");
		Panel panel = new(frame);
		Button button = new(panel, "&Go");
		nint buttonHandle = button.NativeHandle;
		List<(object? Sender, bool HasWindow)> raised = [];
		bool HasWindow(Window window, nint handle) => !window.IsDisposed && window.NativeHandle == handle && (!OperatingSystem.IsWindows() || Win32.IsWindow(handle));
		nint frameHandle = frame.NativeHandle;
		nint panelHandle = panel.NativeHandle;
		frame.Destroying += (sender, _) => raised.Add((sender, HasWindow(frame, frameHandle)));
		panel.Destroying += (sender, _) => raised.Add((sender, HasWindow(panel, panelHandle)));
		button.Destroying += (sender, _) => raised.Add((sender, HasWindow(button, buttonHandle)));
		frame.Destroy();
		await Gui.WaitUntil(() => frame.IsDisposed);
		Assert.Equal([(frame, true), (panel, true), (button, true)], raised);
	});

	[Fact]
	public Task RaisesDestroyingOnlyForTheWindowItself() => Gui.WithFrame(frame => {
		Panel panel = new(frame);
		Button button = new(panel, "&Go");
		int panelDestroying = 0;
		List<EvtHandler?> propagated = [];
		panel.Destroying += (_, _) => panelDestroying++;
		panel.Bind(EventType.Destroying, (_, e) => {
			propagated.Add(e.EventObject);
			e.Skip();
		});
		Assert.True(button.Destroy());
		Assert.Equal([button], propagated);
		Assert.Equal(0, panelDestroying);
		Assert.True(panel.Destroy());
		Assert.Equal(1, panelDestroying);
	});

	[Fact]
	public Task DoesNothingWhenDestroyedWhileDestroying() => Gui.WithFrame(frame => {
		Panel panel = new(frame);
		Button button = new(panel, "&Go");
		bool? destroyedAgain = null;
		bool? childDestroyed = null;
		panel.Destroying += (_, _) => {
			destroyedAgain = panel.Destroy();
			childDestroyed = button.Destroy();
		};
		Assert.True(panel.Destroy());
		Assert.False(destroyedAgain);
		Assert.False(childDestroyed);
		Assert.True(panel.IsDisposed);
		Assert.True(button.IsDisposed);
	});

	[Fact]
	public Task ReportsAnExceptionFromADestroyingHandler() => Gui.WithFrame(frame => {
		Gui.TakeUnhandled();
		Button button = new(frame, "&Go");
		int disposed = 0;
		button.Destroying += (_, _) => throw new InvalidOperationException("from Destroying");
		button.Disposed += (_, _) => disposed++;
		Assert.True(button.Destroy());
		Assert.Contains(Gui.TakeUnhandled(), static error => error.Message == "from Destroying");
		Assert.Equal(1, disposed);
	});

	[Fact]
	public Task ReportsAnExceptionFromADisposedHandler() => Gui.Run(() => {
		Gui.TakeUnhandled();
		Frame frame = new(null, "Throws");
		Button button = new(frame, "&Go");
		button.Disposed += (_, _) => throw new InvalidOperationException("from Disposed");
		Assert.True(button.Destroy());
		Assert.Contains(Gui.TakeUnhandled(), static error => error.Message == "from Disposed");
		frame.Destroy();
	});

	[Fact]
	public Task ThrowsObjectDisposedExceptionOnceDestroyed() => Gui.Run(async () => {
		Frame frame = new(null, "Destroyed");
		Button button = new(frame, "&Go");
		frame.Destroy();
		await Gui.WaitUntil(() => frame.IsDisposed);
		Assert.Throws<ObjectDisposedException>(() => button.Label);
		Assert.Throws<ObjectDisposedException>(() => frame.Title);
		Assert.Throws<ObjectDisposedException>(() => button.Click += (_, _) => { });
	});

	[Fact]
	public Task DestroysAChildAtOnce() => Gui.WithFrame(frame => {
		Button button = new(frame, "&Go");
		Assert.True(button.Destroy());
		Assert.True(button.IsDisposed);
		Assert.False(frame.IsDisposed);
	});

	[Fact]
	public Task KeepsADerivedWindowAlive() => Gui.Run(async () => {
		WeakReference<LabeledFrame> weak = Create();
		GC.Collect();
		GC.WaitForPendingFinalizers();
		Assert.True(weak.TryGetTarget(out LabeledFrame? frame));
		Assert.Equal("kept", frame.Note);
		frame.Destroy();
		await Gui.WaitUntil(() => frame.IsDisposed);
		static WeakReference<LabeledFrame> Create() => new(new LabeledFrame { Note = "kept" });
	});

	private sealed class LabeledFrame() : Frame(null, "Derived") {
		public string Note { get; set; } = string.Empty;
	}

	[Fact]
	public Task NamesTypesFromInsideAControl() => Gui.WithFrame(frame => {
		Board board = new(frame);
		Assert.True(board.Check());
		Assert.NotNull(new Tools(frame).MakeMenu());
	});

	private sealed class Board(Window parent) : Panel(parent) {
		public bool Check() {
			Accessible.NotifyEvent(AccessibleEvent.ObjectFocus, this, AccessibleObjectId.Client, 0);
			HitTestResult result = HitTest(new Point(1, 1));
			// Char, not char, since a member named Char would hide the type.
#pragma warning disable IDE0049
			return Enum.IsDefined(result) && Char.IsDigit('1');
#pragma warning restore IDE0049
		}
	}

	private sealed class Tools(Window parent) : ToolBar(parent) {
		public Menu MakeMenu() => new();
	}
}
