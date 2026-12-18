namespace WxKit.Tests;

public class TextCompletionTests {
	private static readonly string[] Fruits = ["apple", "apricot", "banana", "blueberry"];

	private static IEnumerable<string> FruitsStartingWith(string prefix) => Fruits.Where(fruit => fruit.StartsWith(prefix, StringComparison.Ordinal));

	[Fact]
	public Task CompletesATextCtrlWithWhatTheFunctionGives() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsMacOS(), "This asks the text field for its completions as AppKit does.");
		TextCtrl text = new(frame);
		List<string> asked = [];
		Assert.True(text.AutoComplete(prefix => {
			asked.Add(prefix);
			return FruitsStartingWith(prefix);
		}));
		text.Value = "ap";
		Assert.Equal(["apple", "apricot"], Cocoa.CompletionsOf(text.NativeHandle));
		Assert.Equal(["ap"], asked);
		text.Value = "b";
		Assert.Equal(["banana", "blueberry"], Cocoa.CompletionsOf(text.NativeHandle));
	});

	[Fact]
	public Task ReplacesTheCompletionsSetBefore() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsMacOS(), "This asks the text field for its completions as AppKit does.");
		TextCtrl text = new(frame);
		Assert.True(text.AutoComplete(FruitsStartingWith));
		Assert.True(text.AutoComplete(static prefix => [prefix + "!"]));
		text.Value = "ap";
		Assert.Equal(["ap!"], Cocoa.CompletionsOf(text.NativeHandle));
	});

	[Fact]
	public Task ReportsAnExceptionInTheFunction() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsMacOS(), "This asks the text field for its completions as AppKit does.");
		TextCtrl text = new(frame);
		Assert.True(text.AutoComplete(static _ => throw new InvalidOperationException("No completions.")));
		text.Value = "ap";
		Assert.Empty(Cocoa.CompletionsOf(text.NativeHandle));
		Assert.IsType<InvalidOperationException>(Assert.Single(Gui.TakeUnhandled()));
	});

	[Fact]
	public Task LetsTheFunctionGoOnceReplacedOrDestroyed() => Gui.WithFrame(async frame => {
		TextCtrl text = new(frame);
		ComboBox combo = new(frame);
		SearchCtrl search = new(frame);
		WeakReference[] functions = [Complete(text), Complete(combo), Complete(search)];
		_ = text.AutoComplete(FruitsStartingWith);
		_ = combo.AutoComplete(FruitsStartingWith);
		search.Destroy();
		for (int i = 0; i < 5 && functions.Any(static function => function.IsAlive); i++) {
			GC.Collect();
			GC.WaitForPendingFinalizers();
			await Task.Delay(50);
		}
		Assert.All(functions, static function => Assert.False(function.IsAlive));
	});

	// Returns a weak reference to a function the control holds, made here so nothing else does.
	private static WeakReference Complete(Window entry) {
		// It captures a list so the compiler doesn't keep one shared instance for good.
		List<string> fruits = [.. Fruits];
		Func<string, IEnumerable<string>> complete = prefix => fruits.Where(fruit => fruit.StartsWith(prefix, StringComparison.Ordinal));
		_ = entry switch {
			TextCtrl text => text.AutoComplete(complete),
			ComboBox combo => combo.AutoComplete(complete),
			SearchCtrl search => search.AutoComplete(complete),
			_ => throw new ArgumentException("Not a text entry.", nameof(entry)),
		};
		return new WeakReference(complete);
	}
}
