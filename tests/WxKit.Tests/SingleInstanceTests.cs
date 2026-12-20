using System.Diagnostics;

namespace WxKit.Tests;

// Other copies run as processes of their own, since on Linux and macOS wxWidgets ignores a lock its own process holds.
public class SingleInstanceTests {
	internal const string AnotherCopy = "--wxkit-another-copy";
	private const int Delivered = 10;
	private const int First = 11;
	private const int Running = 12;
	private const int NotRunning = 13;
	private const int Failed = 14;

	[Fact]
	public Task TellsWhetherAnotherCopyIsRunning() => Gui.Run(async () => {
		string name = UniqueName();
		string? folder = OperatingSystem.IsWindows() ? null : Directory.CreateTempSubdirectory("wxkit-checker-").FullName;
		try {
			using (SingleInstanceChecker first = new(name, folder)) {
				Assert.False(first.IsAnotherRunning);
				Assert.Equal(Running, await RunAnotherCopy("check", name, folder ?? string.Empty));
			}
			Assert.Equal(NotRunning, await RunAnotherCopy("check", name, folder ?? string.Empty));
		} finally {
			if (folder is not null) Directory.Delete(folder, true);
		}
	});

	[Fact]
	public Task HandsAMessageToTheFirstCopy() => Gui.Run(async () => {
		string name = UniqueName();
		using SingleInstance? first = SingleInstance.Claim(name, []);
		Assert.NotNull(first);
		TaskCompletionSource<(IReadOnlyList<string> Message, bool OnGuiThread)> received = new();
		first.MessageReceived += (_, e) => received.TrySetResult((e.Message, Application.IsGuiThread));
		Assert.Equal(Delivered, await RunAnotherCopy("claim", name, "one", "two three", "café", ""));
		(IReadOnlyList<string> message, bool onGuiThread) = await received.Task.WaitAsync(Gui.Timeout);
		Assert.Equal(["one", "two three", "café", ""], message);
		Assert.True(onGuiThread);
	});

	// The GUI thread takes a message without a handler, so the second copy exits at once.
	[Fact]
	public Task KeepsMessagesUntilThereIsAHandler() => Gui.Run(async () => {
		string name = UniqueName();
		using SingleInstance? first = SingleInstance.Claim(name, []);
		Assert.NotNull(first);
		Assert.Equal(Delivered, await RunAnotherCopy("claim", name, "early"));
		Assert.Equal(Delivered, await RunAnotherCopy("claim", name));
		List<IReadOnlyList<string>> messages = [];
		TaskCompletionSource both = new();
		first.MessageReceived += (_, e) => {
			messages.Add(e.Message);
			if (messages.Count == 2) both.TrySetResult();
		};
		await both.Task.WaitAsync(Gui.Timeout);
		Assert.Equal([["early"], []], messages);
		Assert.Equal(0, first.Refusals);
	});

	// Copies started while the GUI thread is busy, as when it opens a large file, all wait at once,
	// and are told their messages were taken once it's free.
	[Fact]
	public Task HearsCopiesStartedWhileTheGuiThreadIsBusy() => Gui.Run(async () => {
		string name = UniqueName();
		using SingleInstance? first = SingleInstance.Claim(name, []);
		Assert.NotNull(first);
		List<IReadOnlyList<string>> messages = [];
		first.MessageReceived += (_, e) => messages.Add(e.Message);
		Task<int> one = RunAnotherCopy("claim", name, "one");
		Task<int> two = RunAnotherCopy("claim", name, "two");
		Stopwatch busy = Stopwatch.StartNew();
		while (first.WaitingCount < 2 && busy.Elapsed < TimeSpan.FromMinutes(1)) Thread.Sleep(10);
		Assert.Equal(2, first.WaitingCount);
		Assert.Equal(Delivered, await one);
		Assert.Equal(Delivered, await two);
		Assert.Contains(["one"], messages);
		Assert.Contains(["two"], messages);
		return true;
	}, TimeSpan.FromMinutes(2));

	// The first copy's application has ended, as after its last window closed, but it still holds
	// the name, as while it saves its settings: it refuses the message, and the second copy becomes
	// the first once it lets go.
	[Fact]
	public async Task RefusesMessagesOnceTheApplicationHasEnded() {
		string name = UniqueName();
		string signals = Directory.CreateTempSubdirectory("wxkit-ending-").FullName;
		try {
			Task<(int ExitCode, string Output)> first = RunAnotherProcess("ending", name, signals, "after");
			await WaitForSignal(signals, "ended", first);
			Assert.Equal(First, await RunAnotherCopy("claim", name, "late"));
			Assert.Equal((Delivered, "refused: True, received: 0"), await first);
		} finally {
			Directory.Delete(signals, true);
		}
	}

	// A message the first copy holds, not yet taken by its GUI thread, as its application ends is
	// refused right then, rather than lost with the event loop.
	[Fact]
	public async Task RefusesTheMessagesWaitingAsTheApplicationEnds() {
		string name = UniqueName();
		string signals = Directory.CreateTempSubdirectory("wxkit-ending-").FullName;
		try {
			Task<(int ExitCode, string Output)> first = RunAnotherProcess("ending", name, signals, "waiting");
			await WaitForSignal(signals, "running", first);
			Assert.Equal(First, await RunAnotherCopy("claim", name, "waiting"));
			Assert.Equal((Delivered, "refused: True, received: 0"), await first);
		} finally {
			Directory.Delete(signals, true);
		}
	}

	[Fact]
	public Task LetsTheNextCopyBeFirstOnceDisposed() => Gui.Run(async () => {
		string name = UniqueName();
		SingleInstance? first = SingleInstance.Claim(name, []);
		Assert.NotNull(first);
		// Before its listener may have started, and twice.
		first.Dispose();
		first.Dispose();
		Assert.Equal(First, await RunAnotherCopy("claim", name));
	});

	[Fact]
	public void ShortensASocketPathThatWouldBeTooLong() {
		string folder = "/var/folders/20/jp1_0n3n7kndh6rnbqb5344m0000gn/T/wxkit-runner";
		Assert.Equal($"{folder}/short.sock", SingleInstance.SocketPath(folder, "short").Replace(Path.DirectorySeparatorChar, '/'));
		string hashed = SingleInstance.SocketPath(folder, "wxkit-test-50ed0038d6ba4deb85a6bdac46c41f0b").Replace(Path.DirectorySeparatorChar, '/');
		Assert.StartsWith(folder + "/", hashed);
		Assert.True(hashed.Length <= 100, hashed);
		Assert.Equal(hashed, SingleInstance.SocketPath(folder, "wxkit-test-50ed0038d6ba4deb85a6bdac46c41f0b").Replace(Path.DirectorySeparatorChar, '/'));
		Assert.Throws<IOException>(() => SingleInstance.SocketPath(new string('x', 95), "name"));
	}

	[Fact]
	public void RejectsBadNamesAndMessages() {
		Assert.Throws<ArgumentException>(() => SingleInstance.Claim("my app", []));
		Assert.Throws<ArgumentException>(() => SingleInstance.Claim("../escape", []));
		Assert.Throws<ArgumentException>(() => SingleInstance.Claim(UniqueName(), [new string('x', SingleInstance.MaxMessageBytes)]));
	}

	[Fact]
	public void EncodesMessagesAndRejectsBrokenOnes() {
		string[] parts = [@"C:\My Books\one.epub", "", "https://example.org/two.pdf", "café"];
		byte[] frame = SingleInstance.Encode(parts);
		Assert.Equal(frame.Length - 4, BitConverter.ToInt32(frame, 0));
		byte[] body = frame[4..];
		Assert.Equal(parts, SingleInstance.Decode(body));
		Assert.Equal([], SingleInstance.Decode(SingleInstance.Encode([])[4..]));
		Assert.Null(SingleInstance.Decode(body[..^1]));
		Assert.Null(SingleInstance.Decode([.. body, (byte)'x']));
		Assert.Null(SingleInstance.Decode("GET / HTTP/1.1\r\n"u8));
		Assert.Null(SingleInstance.Decode([1, 0, 0, 0, 2, 0, 0, 0, 0xFF, 0xFE]));
		Assert.Null(SingleInstance.Decode([0xFF, 0xFF, 0xFF, 0x7F]));
	}

	internal static int RunAsAnotherCopy(string[] args) {
		try {
			if (args is ["translate", string language, string text]) {
				using Translations translations = Translations.Use("WxKit.Tests", language);
				Console.Out.Write(Translations.Translate(text));
				return Delivered;
			}
			if (args is ["best", string original]) {
				using Translations translations = Translations.Use("WxKit.Tests");
				Console.Out.Write($"{translations.GetBestTranslation("WxKit.Tests")}\n{Translations.Translate(original)}");
				return Delivered;
			}
			if (args is ["run", string scenario]) {
				Console.Out.Write(ApplicationTests.RunScenario(scenario));
				return Delivered;
			}
			if (args is ["check", string name, string folder]) {
				using SingleInstanceChecker checker = new(name, folder.Length == 0 ? null : folder);
				return checker.IsAnotherRunning ? Running : NotRunning;
			}
			if (args is ["ending", string ending, string signals, string when]) return RunAsEndingCopy(ending, signals, when);
			if (args is ["claim", string claimed, .. string[] message]) {
				using SingleInstance? instance = SingleInstance.Claim(claimed, message);
				return instance is null ? Delivered : First;
			}
		} catch (Exception error) {
			Console.Error.WriteLine(error);
		}
		return Failed;
	}

	// A first copy whose application ends, and which holds the name half a second longer once a
	// message has been refused. With "after", the message comes once the application has ended, and
	// with "waiting", the application gives up at start-up as soon as a message waits, before its
	// event loop runs to take it.
	private static int RunAsEndingCopy(string name, string signals, string when) {
		using SingleInstance? first = SingleInstance.Claim(name, []);
		if (first is null) throw new InvalidOperationException("Another copy has the name.");
		int received = 0;
		first.MessageReceived += (_, _) => received++;
		if (when == "after") {
			Application.Run(() => {
				_ = new Frame(null, "Never seen");
				Application.Post(Application.Exit);
			});
		} else {
			new GivesUpOnceAMessageWaits(first, Path.Combine(signals, "running")).Run();
		}
		bool refusedAsItEnded = first.Refusals > 0;
		File.WriteAllText(Path.Combine(signals, "ended"), "");
		Stopwatch waited = Stopwatch.StartNew();
		while (first.Refusals == 0 && waited.Elapsed < TimeSpan.FromSeconds(30)) Thread.Sleep(20);
		Thread.Sleep(500);
		bool refused = when == "after" ? first.Refusals > 0 : refusedAsItEnded;
		Console.Out.Write($"refused: {refused}, received: {received}");
		return Delivered;
	}

	private sealed class GivesUpOnceAMessageWaits(SingleInstance first, string signal) : Application {
		protected override bool OnInit() {
			File.WriteAllText(signal, "");
			Stopwatch waited = Stopwatch.StartNew();
			while (first.WaitingCount == 0 && waited.Elapsed < TimeSpan.FromSeconds(30)) Thread.Sleep(10);
			return false;
		}
	}

	// Child processes can take a while to start, as GTK can.
	private static async Task WaitForSignal(string signals, string signal, Task copy) {
		Stopwatch waited = Stopwatch.StartNew();
		while (!File.Exists(Path.Combine(signals, signal))) {
			if (copy.IsCompleted) {
				await copy;
				Assert.Fail($"The other copy exited before it signaled {signal}.");
			}
			Assert.True(waited.Elapsed < TimeSpan.FromMinutes(1), $"The other copy didn't signal {signal}.");
			await Task.Delay(20);
		}
	}

	private static async Task<int> RunAnotherCopy(params string[] args) => (await RunAnotherProcess(args)).ExitCode;

	internal static Task<(int ExitCode, string Output)> RunAnotherProcess(params string[] args) => RunAnotherProcess(new Dictionary<string, string?>(), args);

	// Set in the other process only: on Linux and macOS, SetEnvironmentVariable doesn't reach native code.
	internal static async Task<(int ExitCode, string Output)> RunAnotherProcess(IReadOnlyDictionary<string, string?> environment, params string[] args) {
		string path = Environment.ProcessPath!;
		ProcessStartInfo start = new(path) { RedirectStandardError = true, RedirectStandardOutput = true, StandardOutputEncoding = System.Text.Encoding.UTF8 };
		foreach ((string name, string? value) in environment) start.Environment[name] = value;
		if (Path.GetFileNameWithoutExtension(path) == "dotnet") start.ArgumentList.Add(typeof(SingleInstanceTests).Assembly.Location);
		start.ArgumentList.Add(AnotherCopy);
		foreach (string arg in args) start.ArgumentList.Add(arg);
		using Process process = Process.Start(start)!;
		Task<string> errors = process.StandardError.ReadToEndAsync();
		Task<string> output = process.StandardOutput.ReadToEndAsync();
		// GTK can wait 25 seconds at start-up for a desktop service that doesn't answer.
		await process.WaitForExitAsync().WaitAsync(TimeSpan.FromMinutes(1));
		Assert.True(process.ExitCode != Failed, await errors);
		return (process.ExitCode, await output);
	}

	private static string UniqueName() => $"wxkit-test-{Guid.NewGuid():N}";
}
