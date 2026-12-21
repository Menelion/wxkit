using System.Runtime.CompilerServices;

namespace WxKit.Tests;

public class PrintingTests {
	[Fact]
	public Task KeepsPrintSettings() => Gui.Run(() => {
		using PrintData print = new() { Orientation = PrintOrientation.Landscape, Copies = 2, PaperKind = PaperKind.A4, Quality = PrintQuality.Draft };
		Assert.Equal(PrintOrientation.Landscape, print.Orientation);
		Assert.Equal(2, print.Copies);
		Assert.Equal(PaperKind.A4, print.PaperKind);
		Assert.Equal(PrintQuality.Draft, print.Quality);
		using PrintDialogData dialog = new() { MinPage = 1, MaxPage = 9, FromPage = 2, ToPage = 4 };
		dialog.PrintData = print;
		Assert.Equal((2, 4), (dialog.FromPage, dialog.ToPage));
		dialog.EnableSelection = true;
		dialog.EnablePageNumbers = false;
		Assert.True(dialog.EnableSelection);
		Assert.False(dialog.EnablePageNumbers);
		Assert.Equal(PrintRange.AllPages, dialog.PrintRange);
		dialog.PrintRange = PrintRange.Selection;
		Assert.Equal(PrintRange.Selection, dialog.PrintRange);
		dialog.PrintRange = PrintRange.SomePages;
		Assert.Equal(PrintRange.SomePages, dialog.PrintRange);
		Assert.Equal(PrintOrientation.Landscape, dialog.PrintData?.Orientation);
		using PageSetupDialogData setup = new() { EnableHelp = false };
		Assert.False(setup.EnableHelp);
		using Printer printer = new(dialog);
		Assert.Equal(9, printer.PrintDialogData?.MaxPage);
	});

	[Fact]
	public Task KeepsACustomPaperSize() => Gui.Run(() => {
		using PrintData print = new() { PaperSize = new Size(100, 150) };
		Assert.Equal(new Size(100, 150), print.PaperSize);
	});

	[Fact]
	public Task FreesAPrintoutItsOwnerDisposes() => Gui.Run(() => {
		Pages printout = new(3);
		Assert.Equal("Three pages", printout.Title);
		Assert.False(printout.IsPreview);
		printout.Dispose();
		Assert.True(printout.IsDisposed);
	});

	[Fact]
	public Task DrawsPagesInAPreview() => Gui.WithFrame(async frame => {
		Pages shown = new(3);
		Pages printing = new(3);
		Assert.Throws<ArgumentException>(() => PrintPreview.Show(shown, shown));
		Frame? preview = PrintPreview.Show(shown, printing, frame, "Preview", size: new Size(500, 600));
		// Without a printer, some platforms cannot make a preview, which then frees the printouts at once.
		if (preview is null) {
			Assert.True(shown.IsDisposed);
			Assert.True(printing.IsDisposed);
			return;
		}
		Assert.False(shown.IsDisposed);
		await Gui.WaitUntil(() => shown.Drawn.Count > 0);
		Assert.Contains(1, shown.Drawn);
		preview.Close(force: true);
		await Gui.WaitUntil(() => shown.IsDisposed && printing.IsDisposed);
	});

	private sealed class Pages(int count) : Printout("Three pages") {
		public List<int> Drawn { get; } = [];

		protected override PageRange GetPageInfo() => PageRange.All(count);

		protected override bool OnPrintPage(int page, DC dc) {
			Drawn.Add(page);
			dc.DrawText($"Page {page} of {count}", new Point(10, 10));
			return true;
		}
	}

	[Fact]
	public Task KeepsAPrinterWhileItPrints() => Gui.WithFrame(frame => {
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Printing without a dialog still shows one elsewhere.");
		using EmptyDocument document = new();
		Print(document, frame);
		Assert.SkipWhen(document.WasPrinterKept is null, "There is no printer.");
		Assert.True(document.WasPrinterKept);
		Assert.All(Gui.TakeAssertions(), assertion => Assert.Contains("Invalid page range", assertion.Message));
	});

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void Print(EmptyDocument document, Frame frame) => Assert.Throws<InvalidOperationException>(() => MakePrinter(document).Print(frame, document, prompt: false));

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static Printer MakePrinter(EmptyDocument document) {
		Printer printer = new();
		document.Printer = new WeakReference(printer);
		return printer;
	}

	private sealed class EmptyDocument : Printout {
		public WeakReference? Printer { get; set; }

		public bool? WasPrinterKept { get; private set; }

		protected override void OnPreparePrinting() {
			GC.Collect();
			WasPrinterKept = Printer!.IsAlive;
		}

		protected override PageRange GetPageInfo() => new(0, 0, 0, 0);

		protected override bool OnPrintPage(int page, DC dc) => false;
	}
}
