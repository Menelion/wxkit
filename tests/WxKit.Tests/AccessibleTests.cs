using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace WxKit.Tests;

[SupportedOSPlatform("windows")]
public class AccessibleTests {
	[Fact]
	public Task DescribesAControlAndItsParts() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Microsoft Active Accessibility is Windows's.");
		Panel board = new(frame);
		BoardAccessible accessible = new();
		board.Accessible = accessible;
		Assert.Same(accessible, board.Accessible);
		IAccessible msaa = Msaa.Of(board);
		Assert.Equal("Board", msaa.GetName(0));
		Assert.Equal(Msaa.RoleTable, msaa.GetRole(0));
		Assert.Equal(9, msaa.GetChildCount());
		Assert.Equal("Cell 5", msaa.GetName(5));
		Assert.Equal(Msaa.RoleCell, msaa.GetRole(5));
		Assert.Equal("X", msaa.GetValue(5));
		Assert.NotEqual(0, (int)msaa.GetState(5) & Msaa.StateFocused);
		Assert.Equal(0, (int)msaa.GetState(4) & Msaa.StateFocused);
		Assert.Equal("Mark", msaa.GetDefaultAction(3));
	});

	[Fact]
	public Task DoesAPartsDefaultAction() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Microsoft Active Accessibility is Windows's.");
		Panel board = new(frame);
		BoardAccessible accessible = new();
		board.Accessible = accessible;
		Msaa.Of(board).DoDefaultAction(7);
		Assert.Equal(7, accessible.Pressed);
	});

	[Fact]
	public Task ReportsTheFocusedPart() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Microsoft Active Accessibility is Windows's.");
		Panel board = new(frame);
		board.Accessible = new BoardAccessible();
		Assert.Equal(5, Msaa.Of(board).GetFocus());
	});

	[Fact]
	public Task AnswersWithTheWindowItself() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Microsoft Active Accessibility is Windows's.");
		Panel panel = new(frame);
		panel.Accessible = new SelfAccessible();
		Point inside = panel.ClientToScreen(new Point(1, 1));
		Assert.Equal(0, Msaa.Of(panel).HitTest(inside.X, inside.Y));
		// wxWidgets gives navigation's answer as the object, which is the window's own.
		Assert.True(Msaa.Of(panel).Navigate(5, 0) is IAccessible);
	});

	[Fact]
	public Task LeavesWhatItDoesNotAnswerToWindows() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Microsoft Active Accessibility is Windows's.");
		Panel panel = new(frame);
		panel.Accessible = new NameOnly();
		IAccessible msaa = Msaa.Of(panel);
		Assert.Equal("Only a name", msaa.GetName(0));
		Assert.Equal(Msaa.RoleClient, msaa.GetRole(0));
	});

	[Fact]
	public Task TellsTheScreenReaderAPartDoesNotExist() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Microsoft Active Accessibility is Windows's.");
		Panel board = new(frame);
		board.Accessible = new BoardAccessible();
		Assert.ThrowsAny<ArgumentException>(() => Msaa.Of(board).GetName(42));
		Assert.Empty(Gui.TakeUnhandled());
	});

	[Fact]
	public Task ReportsAnExceptionAndFails() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Microsoft Active Accessibility is Windows's.");
		Panel panel = new(frame);
		panel.Accessible = new Throwing();
		Assert.ThrowsAny<COMException>(() => Msaa.Of(panel).GetName(0));
		Exception error = Assert.Single(Gui.TakeUnhandled());
		Assert.IsType<InvalidOperationException>(error);
	});

	[Fact]
	public Task ReplacesAWindowsAccessibleObject() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Microsoft Active Accessibility is Windows's.");
		Panel panel = new(frame);
		panel.Accessible = new NameOnly();
		BoardAccessible second = new();
		panel.Accessible = second;
		Assert.Same(second, panel.Accessible);
		Assert.Equal("Board", Msaa.Of(panel).GetName(0));
	});

	[Fact]
	public Task LetsGoWhenTheWindowIsDestroyed() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Microsoft Active Accessibility is Windows's.");
		Panel panel = new(frame);
		NameOnly described = new();
		Assert.Throws<InvalidOperationException>(() => described.Window);
		panel.Accessible = described;
		Assert.Same(panel, described.Window);
		Assert.Throws<InvalidOperationException>(() => new Panel(frame).Accessible = described);
		panel.SetAccessibleName("Kept");
		panel.Accessible = null;
		Assert.Null(panel.Accessible);
		Assert.Throws<InvalidOperationException>(() => described.Window);
		Assert.Equal("Kept", Msaa.Of(panel).GetName(0));
		panel.Accessible = described;
		panel.Destroy();
		Assert.Null(panel.Accessible);
		Assert.Throws<InvalidOperationException>(() => described.Window);
	});

	[Fact]
	public Task NotifiesScreenReaders() => Gui.WithFrame(frame => {
		Panel board = new(frame);
		board.Accessible = new BoardAccessible();
		Accessible.NotifyEvent(AccessibleEvent.ObjectFocus, board, AccessibleObjectId.Client, 5);
		Accessible.NotifyEvent(AccessibleEvent.ObjectNameChange, board, 5);
	});

	private sealed class BoardAccessible : Accessible {
		public int Pressed { get; private set; }

		protected override string? GetName(int childId) => childId switch {
			0 => "Board",
			>= 1 and <= 9 => $"Cell {childId}",
			_ => throw new ArgumentOutOfRangeException(nameof(childId)),
		};

		protected override AccessibleRole? GetRole(int childId) => childId == 0 ? AccessibleRole.Table : AccessibleRole.Cell;

		protected override string? GetValue(int childId) => childId == 5 ? "X" : null;

		protected override AccessibleStates? GetState(int childId) => childId == 5 ? AccessibleStates.Focusable | AccessibleStates.Focused : AccessibleStates.Focusable;

		protected override int? GetChildCount() => 9;

		protected override AccessibleElement? GetChild(int childId) => childId is >= 1 and <= 9 ? AccessibleElement.Child(childId) : AccessibleElement.None;

		protected override AccessibleElement? GetFocus() => AccessibleElement.Child(5);

		protected override string? GetDefaultAction(int childId) => childId == 0 ? string.Empty : "Mark";

		protected override bool? DoDefaultAction(int childId) {
			if (childId == 0) return false;
			Pressed = childId;
			return true;
		}
	}

	private sealed class SelfAccessible : Accessible {
		protected override AccessibleElement? HitTest(Point point) => AccessibleElement.Self;

		protected override AccessibleElement? Navigate(NavigationDirection direction, int fromId) => AccessibleElement.Self;
	}

	private sealed class NameOnly : Accessible {
		protected override string? GetName(int childId) => childId == 0 ? "Only a name" : null;
	}

	private sealed class Throwing : Accessible {
		protected override string? GetName(int childId) => throw new InvalidOperationException("No name.");
	}
}
