using Xunit.MicrosoftTestingPlatform;
using Xunit.Runner.InProc.SystemConsole;

// macOS needs the GUI on the main thread, so the test runner gets a thread of its own.

namespace WxKit.Tests;

internal static class Program {
	public static int Main(string[] args) {
		if (args is [SingleInstanceTests.AnotherCopy, ..]) return SingleInstanceTests.RunAsAnotherCopy(args[1..]);
		int result = 1;
		int exitCode = Application.Run(() => {
			Gui.Start();
			Thread runner = new(() => {
				try {
					result = RunTests(args);
				} finally {
					Gui.Stop();
				}
			}) {
				Name = "xUnit runner"
			};
			runner.Start();
		});
		return result != 0 ? result : exitCode;
	}

	private static int RunTests(string[] args) {
		if (args.Any(static arg => arg is "--server" or "--internal-msbuild-node")) return TestPlatformTestFramework.RunAsync(args, SelfRegisteredExtensions.AddSelfRegisteredExtensions).GetAwaiter().GetResult();
		return ConsoleRunner.Run(args).GetAwaiter().GetResult();
	}
}
