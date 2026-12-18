namespace WxKit.Tests;

public class ApplicationTests {
	[Fact]
	public void ReportsTheWxWidgetsVersion() => Assert.StartsWith("wxWidgets 3.", Application.WxWidgetsVersion);

	[Fact]
	public async Task RunsTheGuiInASingleThreadedApartmentOnWindows() {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Apartments only exist on Windows.");
		ApartmentState state = await Gui.Run(() => Thread.CurrentThread.GetApartmentState());
		Assert.Equal(ApartmentState.STA, state);
	}

	[Fact]
	public async Task RunsOnlyOnTheMainThreadOnMacOS() {
		Assert.True(await Gui.Run(() => WxKit.Interop.WxKitNative.AppCanRunOnThisThread() != 0));
		bool elsewhere = await Task.Run(() => WxKit.Interop.WxKitNative.AppCanRunOnThisThread() != 0);
		Assert.Equal(!OperatingSystem.IsMacOS(), elsewhere);
	}

	// Nothing may await before the direction is set back, or other tests' windows would see it.
	[Fact]
	public async Task LaysOutWindowsWithNoParentInItsDirection() {
		Assert.SkipWhen(OperatingSystem.IsMacOS(), "Cocoa takes its direction from the application's localization.");
		(LayoutDirection frame, LayoutDirection child, LayoutDirection after) = await Gui.Run(() => {
			Application.LayoutDirection = LayoutDirection.RightToLeft;
			try {
				Frame mirrored = new(null, "Mirrored");
				Dialog owned = new(mirrored, "Owned");
				LayoutDirection directions = mirrored.LayoutDirection;
				LayoutDirection ownedDirection = owned.LayoutDirection;
				owned.Destroy();
				mirrored.Destroy();
				Application.LayoutDirection = LayoutDirection.Default;
				Frame plain = new(null, "Plain");
				LayoutDirection plainDirection = plain.LayoutDirection;
				plain.Destroy();
				return (directions, ownedDirection, plainDirection);
			} finally {
				Application.LayoutDirection = LayoutDirection.Default;
			}
		});
		Assert.Equal(LayoutDirection.RightToLeft, frame);
		Assert.Equal(LayoutDirection.RightToLeft, child);
		Assert.NotEqual(LayoutDirection.RightToLeft, after);
		Assert.Equal(LayoutDirection.Default, Application.LayoutDirection);
	}

	[Fact]
	public void RefusesADirectionThatIsNotOne() => Assert.Throws<ArgumentOutOfRangeException>(() => Application.LayoutDirection = (LayoutDirection)7);

	[Fact]
	public Task ReportsAFailedAssertion() => Gui.WithFrame(frame => {
		// A minimum above the maximum, which wxWidgets' common code checks on every port.
		new Panel(frame).SetSizeHints(new Size(200, 200), new Size(100, 100));
		AssertFailedEventArgs failure = Assert.Single(Gui.TakeAssertions());
		Assert.Contains("minW <= maxW", failure.Condition);
		Assert.Contains("must be less than", failure.Message);
		Assert.True(failure.Line > 0);
		Assert.NotEmpty(failure.File);
		Assert.NotEmpty(failure.Function);
		Assert.Contains(failure.Condition, failure.ToString());
	});

	[Fact]
	public async Task KnowsWhichThreadIsTheGuiThread() {
		Assert.False(Application.IsGuiThread);
		Assert.True(await Gui.Run(() => Application.IsGuiThread));
	}

	[Fact]
	public async Task ResumesAwaitsOnTheGuiThread() {
		CancellationToken cancellation = TestContext.Current.CancellationToken;
		bool onGuiThread = await Gui.Run(async () => {
			await Task.Delay(10, cancellation);
			return Application.IsGuiThread;
		});
		Assert.True(onGuiThread);
	}

	[Fact]
	public async Task RunsPostedActionsOnTheGuiThread() {
		TaskCompletionSource<bool> ran = new(TaskCreationOptions.RunContinuationsAsynchronously);
		Application.Post(() => ran.SetResult(Application.IsGuiThread));
		Assert.True(await ran.Task.WaitAsync(Gui.Timeout, TestContext.Current.CancellationToken));
	}

	[Fact]
	public async Task RunsActionsPostedWithTryPostOnTheGuiThread() {
		TaskCompletionSource<bool> ran = new(TaskCreationOptions.RunContinuationsAsynchronously);
		Assert.True(Application.TryPost(() => ran.SetResult(Application.IsGuiThread)));
		Assert.True(await ran.Task.WaitAsync(Gui.Timeout, TestContext.Current.CancellationToken));
		Assert.Throws<ArgumentNullException>(() => Application.TryPost(null!));
	}

	[Fact]
	public async Task VerifiesAccessOnlyOnTheGuiThread() {
		InvalidOperationException error = Assert.Throws<InvalidOperationException>(Application.VerifyAccess);
		Assert.Contains("GUI thread", error.Message);
		await Gui.Run(Application.VerifyAccess);
	}

	[Fact]
	public Task PostsOnlyWhileTheApplicationRuns() => Scenario("stopped", "before: False, True, True; running: True; after: False, True, True");

	// The answer's bits: 1 vetoes, and 2 leaves out wxWidgets' own handler.
	[Fact]
	public Task RaisesTheSessionEventsWithTheirAnswers() => Gui.Run(() => {
		Assert.Equal(0, Application.HandleSession(0, true, false));
		Assert.Equal(0, Application.HandleSession(1, false, false));
		List<string> seen = [];
		bool veto = false;
		bool handled = false;
		bool takeBack = false;
		EventHandler<SessionEndingEventArgs> ending = (sender, e) => {
			seen.Add($"ending {e.CanVeto} {e.IsLoggingOff} {sender == Application.Current}");
			if (veto) e.Veto();
			e.Handled = handled;
		};
		EventHandler<SessionEndingEventArgs> second = (_, e) => {
			if (takeBack) e.Veto(false);
			seen.Add($"vetoed {e.IsVetoed}");
		};
		EventHandler<SessionEndedEventArgs> ended = (sender, e) => seen.Add($"ended {e.IsLoggingOff} {sender == Application.Current}");
		Application.SessionEnding += ending;
		Application.SessionEnding += second;
		Application.SessionEnded += ended;
		try {
			Assert.Equal(0, Application.HandleSession(0, true, true));
			veto = true;
			Assert.Equal(1, Application.HandleSession(0, true, false));
			handled = true;
			Assert.Equal(3, Application.HandleSession(0, true, false));
			takeBack = true;
			Assert.Equal(2, Application.HandleSession(0, true, false));
			Assert.Equal(0, Application.HandleSession(1, false, true));
			Assert.Equal(["ending True True True", "vetoed False", "ending True False True", "vetoed True", "ending True False True", "vetoed True", "ending True False True", "vetoed False", "ended True True"], seen);
			// Veto throws when the session can't be kept from ending, and the exception is reported.
			seen.Clear();
			takeBack = false;
			Assert.Equal(0, Application.HandleSession(0, false, false));
			Assert.Equal(["ending False False True"], seen);
			Assert.IsType<InvalidOperationException>(Assert.Single(Gui.TakeUnhandled()));
		} finally {
			Application.SessionEnding -= ending;
			Application.SessionEnding -= second;
			Application.SessionEnded -= ended;
		}
		Assert.Equal(0, Application.HandleSession(0, true, false));
	});

	// In a process of its own, since wxWidgets' answer would close this one's windows, and it remembers the session's state.
	[Fact]
	public async Task RaisesSessionEndingForTheWindowsMessageOnWindows() {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Windows asks each top-level window whether the session may end; macOS asks the application.");
		await Scenario("session-ending", "vetoed: False, True True True True, 0; handled: True, True; left alone: False, closed 1 times, could veto True; not subscribed: False, closed 2 times; ended 0 times");
	}

	// wxWidgets ends the process from WM_ENDSESSION's handler, with the exit code OnExit gives.
	[Fact]
	public async Task RaisesSessionEndedAndEndsTheProcessOnWindows() {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Windows tells each top-level window that the session ends; macOS tells the application.");
		Assert.Equal((0, "ended: True True True"), await SingleInstanceTests.RunAnotherProcess("run", "session-ended"));
	}

	[Fact]
	public async Task RefusesWindowsFromOtherThreads() {
		Frame frame = await Gui.Run(() => new Frame(null, "Other thread"));
		try {
			Assert.Throws<InvalidOperationException>(() => frame.Title);
			Assert.Throws<InvalidOperationException>(() => new Frame(null, "Not on the GUI thread"));
			Assert.Throws<InvalidOperationException>(() => new MessageDialog(null, "Not on the GUI thread"));
			Assert.Throws<InvalidOperationException>(() => new MenuBar());
			Assert.Throws<InvalidOperationException>(() => new Menu());
			Assert.Throws<InvalidOperationException>(() => new Timer());
			Assert.Throws<InvalidOperationException>(() => new BoxSizer(Orientation.Vertical));
			Assert.Throws<InvalidOperationException>(() => new Button(frame, "Not on the GUI thread"));
		} finally {
			await Gui.Run(() => frame.Destroy());
		}
	}

	[Fact]
	public async Task ReportsExceptionsFromPostedActions() {
		await Gui.Run(async () => {
			Application.Post(() => throw new InvalidOperationException("posted"));
			await Task.Delay(20);
			Exception error = Assert.Single(Gui.TakeUnhandled());
			Assert.Equal("posted", error.Message);
		});
	}

	// wxMSW raised none until a native message came, which nothing here brings.
	[Fact]
	public async Task RaisesIdleAfterEachActionPostedFromAnotherThread() {
		CancellationToken cancellation = TestContext.Current.CancellationToken;
		int idles = 0;
		Frame frame = await Gui.Run(() => {
			Frame shown = new(null, "Idle after posts");
			shown.Idle += (_, _) => Interlocked.Increment(ref idles);
			shown.ShowWithoutActivating();
			return shown;
		});
		try {
			await Task.Delay(200, cancellation);
			for (int post = 1; post <= 3; post++) {
				TaskCompletionSource<int> ran = new(TaskCreationOptions.RunContinuationsAsynchronously);
				Application.Post(() => ran.SetResult(Volatile.Read(ref idles)));
				int before = await ran.Task.WaitAsync(Gui.Timeout, cancellation);
				DateTime deadline = DateTime.UtcNow + TimeSpan.FromSeconds(2);
				while (Volatile.Read(ref idles) == before && DateTime.UtcNow < deadline) await Task.Delay(10, cancellation);
				Assert.True(Volatile.Read(ref idles) > before, $"No idle event followed posted action {post}.");
			}
		} finally {
			await Gui.Run(() => frame.Destroy());
		}
	}

	[Fact]
	public Task EndsWhenStartUpExits() => Scenario("exit", "0");

	[Fact]
	public Task EndsWhenADialogsHandlerThrowsDuringStartUp() => Scenario("throw", "Thrown in a dialog");

	[Fact]
	public Task ForgetsTheTranslationsWxWidgetsDeletes() => Scenario("translations", "True, then True");

	[Fact]
	public Task MakesXrcObjectsInALaterRun() {
		Assert.SkipWhen(OperatingSystem.IsMacOS(), "wxWidgets starts only once in a process on macOS.");
		return Scenario("xrc", "first, then second");
	}

	[Fact]
	public Task ExitsAsAProgressDialogCloses() => Scenario("progress", "0");

	// In a process of its own, since this one's application is already running.
	private static async Task Scenario(string name, string expected) => Assert.Equal((10, expected), await SingleInstanceTests.RunAnotherProcess("run", name));

	internal static string RunScenario(string name) => name switch {
		"exit" => Application.Run(() => {
			new Frame(null, "Never seen").Show();
			Application.Exit();
		}).ToString(),
		"throw" => Assert.Throws<InvalidOperationException>(() => Application.Run(() => {
			new Frame(null, "Never seen").Show();
			using Dialog dialog = new(null, "Throws");
			Application.Post(() => throw new InvalidOperationException("Thrown in a dialog"));
			Application.Post(() => dialog.EndModal(StandardId.Ok));
			dialog.ShowModal();
		})).Message,
		"progress" => Application.Run(() => {
			Frame frame = new(null, "Never seen");
			frame.Show();
			Application.Post(() => {
				new ProgressDialog("Copying", "Starting", 100, frame).Dispose();
				Application.Exit();
			});
		}).ToString(),
		"stopped" => RunAndStop(),
		"session-ending" => RunSessionEnding(),
		"session-ended" => RunSessionEnded(),
		"translations" => RunWithTranslations(),
		"xrc" => $"{RunWithXrc("first")}, then {RunWithXrc("second")}",
		_ => throw new ArgumentException(name)
	};

	// Whether TryPost posts, Post throws, and VerifyAccess throws, before, during, and after a run.
	private static string RunAndStop() {
		static string Outside() {
			bool posted = Application.TryPost(() => { });
			bool postThrows = Record.Exception(() => Application.Post(() => { })) is InvalidOperationException;
			bool verifyThrows = Record.Exception(Application.VerifyAccess) is InvalidOperationException;
			return $"{posted}, {postThrows}, {verifyThrows}";
		}
		string before = Outside();
		bool running = false;
		Application.Run(() => {
			_ = new Frame(null, "Never seen");
			running = Application.TryPost(Application.Exit);
		});
		return $"before: {before}; running: {running}; after: {Outside()}";
	}

	// Each WM_QUERYENDSESSION is followed by WM_ENDSESSION saying the session goes on, as Windows
	// sends it, which has wxWidgets ask again next time.
	private static string RunSessionEnding() {
		string result = "nothing";
		Application.Run(() => {
			Frame frame = new(null, "Never shown");
			int closings = 0;
			bool couldVeto = false;
			frame.Closing += (_, e) => {
				closings++;
				couldVeto = e.CanVeto;
				e.Veto();
			};
			int endings = 0;
			Application.SessionEnded += (_, _) => endings++;
			string asked = string.Empty;
			Action<SessionEndingEventArgs> answer = _ => { };
			EventHandler<SessionEndingEventArgs> ending = (sender, e) => {
				asked = $"{e.CanVeto} {e.IsLoggingOff} {Application.IsGuiThread} {sender == Application.Current}";
				answer(e);
			};
			bool Ask(bool loggingOff) {
				bool mayEnd = Win32.QueryEndSession(frame, loggingOff);
				Win32.EndSession(frame, false, loggingOff);
				return mayEnd;
			}
			Application.Post(() => {
				Application.SessionEnding += ending;
				answer = e => e.Veto();
				string vetoed = $"{Ask(true)}, {asked}, {closings}";
				answer = e => e.Handled = true;
				string handled = $"{Ask(false)}, {closings == 0}";
				answer = _ => { };
				string leftAlone = $"{Ask(false)}, closed {closings} times, could veto {couldVeto}";
				Application.SessionEnding -= ending;
				string notSubscribed = $"{Ask(false)}, closed {closings} times";
				result = $"vetoed: {vetoed}; handled: {handled}; left alone: {leftAlone}; not subscribed: {notSubscribed}; ended {endings} times";
				frame.Destroy();
				Application.Exit();
			});
		});
		return result;
	}

	// wxWidgets ends the process in WM_ENDSESSION's handler, so what comes after is never written.
	private static string RunSessionEnded() {
		Application.Run(() => {
			Frame frame = new(null, "Never shown");
			Application.SessionEnded += (sender, e) => Console.Out.Write($"ended: {e.IsLoggingOff} {Application.IsGuiThread} {sender == Application.Current}");
			Application.Post(() => {
				Win32.EndSession(frame, true, true);
				Console.Out.Write("; went on");
				Application.Exit();
			});
		});
		return "; Run returned";
	}

	private static string RunWithTranslations() {
		Translations? translations = null;
		Application.Run(() => {
			translations = Translations.Use("WxKit.Tests", "fr");
			Application.Exit();
			Application.Post(Application.Exit);
			_ = new Frame(null, "Never seen");
		});
		bool forgotten = Translations.Current is null;
		translations!.Dispose();
		return $"{forgotten}, then {Translations.Translate("Untranslated") == "Untranslated"}";
	}

	private static string RunWithXrc(string name) {
		string made = "nothing";
		Application.Run(() => {
			XmlResource.Load("run", $"""<resource><object class="wxFrame" name="{name}"/></resource>""");
			Frame frame = XmlResource.Create<Frame>(name);
			made = frame.Name;
			Application.Post(Application.Exit);
		});
		return made;
	}
}
