using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;
using WxKit.SourceGenerator;

namespace WxKit.Generator.Tests;

// The source generator that writes the classes XrcAttribute asks for, run on a small stand-in for WxKit.
public class XrcGeneratorTests {
	private const string WxKit = """
		namespace WxKit {
			public abstract class EvtHandler { }
			public class Window : EvtHandler { public Window? FindWindow(string name) => null; public void Destroy() { } }
			public class Frame : Window { }
			public class Panel : Window { }
			public class Button : Window { }
			public class TextCtrl : Window { }
			public class Notebook : Window { }
			public sealed class Menu : EvtHandler { }
			public static class XmlResource {
				public static void EnsureLoaded(string name, string xml) { }
				public static T Create<T>(string name, Window? parent = null) where T : EvtHandler => throw null!;
				public static int Id(string name) => 0;
			}
			[System.AttributeUsage(System.AttributeTargets.Class)]
			public sealed class XrcAttribute(string path, string objectName) : System.Attribute { }
		}
		""";

	private const string Xrc = """
		<?xml version="1.0"?>
		<resource xmlns="http://www.wxwidgets.org/wxxrc">
			<object class="wxFrame" name="main_frame">
				<object class="wxMenuBar">
					<object class="wxMenu" name="file">
						<object class="wxMenuItem" name="open_item"><label>Open</label></object>
					</object>
				</object>
				<object class="wxBoxSizer" name="sizer">
					<object class="sizeritem"><object class="wxButton" name="ok_button"/></object>
					<object class="sizeritem"><object class="wxTextCtrl" name="m_name"/></object>
					<object class="sizeritem"><object class="wxGauge" name="progress"/></object>
					<object class="sizeritem"><object class="wxHtmlWindow" name="help"/></object>
					<object class="sizeritem"><object class="wxButton" name="wxID_OK"/></object>
					<object class="spacer" name="gap"/>
					<object class="sizeritem"><object class="unknown" name="chart"/></object>
					<object class="sizeritem"><object class="ColorWheel" name="wheel"/></object>
					<object class="sizeritem">
						<object class="wxNotebook" name="tabs">
							<object class="notebookpage" name="general_page"><object class="wxPanel" name="general"/></object>
						</object>
					</object>
				</object>
			</object>
			<object class="wxMenu" name="popup">
				<object class="wxMenuItem" name="copy"/>
			</object>
		</resource>
		""";

	private static CSharpCompilation Compile(string code) => CSharpCompilation.Create("App",
		[CSharpSyntaxTree.ParseText(WxKit), CSharpSyntaxTree.ParseText(code)],
		[MetadataReference.CreateFromFile(typeof(object).Assembly.Location), MetadataReference.CreateFromFile(Path.Combine(Path.GetDirectoryName(typeof(object).Assembly.Location)!, "System.Runtime.dll"))],
		new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

	private static (ImmutableArray<Diagnostic> Diagnostics, string[] Sources, ImmutableArray<Diagnostic> CompileErrors) Run(string code, string path = "/project/Ui/Main.xrc", string xrc = Xrc) {
		CSharpCompilation compilation = Compile(code);
		GeneratorDriver driver = CSharpGeneratorDriver.Create([new XrcGenerator().AsSourceGenerator()], [new Text(path, xrc)]);
		driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out Compilation output, out ImmutableArray<Diagnostic> diagnostics, TestContext.Current.CancellationToken);
		GeneratorDriverRunResult result = driver.GetRunResult();
		return (diagnostics, [.. result.GeneratedTrees.Select(tree => tree.ToString())], [.. output.GetDiagnostics(TestContext.Current.CancellationToken).Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)]);
	}

	[Fact]
	public void WritesTypedChildrenAndIds() {
		(ImmutableArray<Diagnostic> diagnostics, string[] sources, ImmutableArray<Diagnostic> errors) = Run("""
			namespace App;
			[WxKit.Xrc("Ui/Main.xrc", "main_frame")]
			internal sealed partial class MainWindow;
			[WxKit.Xrc("Ui/Main.xrc", "popup")]
			internal sealed partial class Popup;
			""");
		Assert.Empty(diagnostics);
		Assert.Empty(errors);
		string main = Assert.Single(sources, source => source.Contains("class MainWindow"));
		Assert.Contains("public global::WxKit.Frame Frame { get; }", main);
		Assert.Contains("public global::WxKit.Button OkButton { get; }", main);
		Assert.Contains("public global::WxKit.TextCtrl Name { get; }", main);
		// A window WxKit doesn't bind is a plain window, and one it doesn't know isn't given.
		Assert.Contains("public global::WxKit.Window Help { get; }", main);
		Assert.DoesNotContain(" Progress {", main);
		Assert.Contains("public static int OpenItemId => global::WxKit.XmlResource.Id(@\"open_item\");", main);
		// A sizer has no window, and a stock id is wxWidgets'.
		Assert.DoesNotContain(" Sizer {", main);
		Assert.DoesNotContain(" WxIDOK {", main);
		Assert.DoesNotContain("FindWindow(@\"wxID_OK\")", main);
		// XRC's own objects, such as a spacer or a notebook page, are parts of their parent, but
		// for unknown, a control the application makes, as is a class of the application's own.
		Assert.DoesNotContain(" Gap {", main);
		Assert.DoesNotContain(" GeneralPage {", main);
		Assert.Contains("public global::WxKit.Window Chart { get; }", main);
		Assert.Contains("public global::WxKit.Window Wheel { get; }", main);
		Assert.Contains("public global::WxKit.Notebook Tabs { get; }", main);
		string popup = Assert.Single(sources, source => source.Contains("class Popup"));
		Assert.Contains("public global::WxKit.Menu Menu { get; }", popup);
		Assert.Contains("CopyId", popup);
	}

	// An edit that changes neither the class nor its file, such as one to another class, which the
	// IDE makes on every keystroke, leaves what was written as it was.
	[Fact]
	public void WritesNothingAgainForAnUnrelatedEdit() {
		CSharpCompilation compilation = Compile("""
			namespace App;
			[WxKit.Xrc("Ui/Main.xrc", "main_frame")]
			internal sealed partial class MainWindow;
			""");
		GeneratorDriver driver = CSharpGeneratorDriver.Create([new XrcGenerator().AsSourceGenerator()], [new Text("/project/Ui/Main.xrc", Xrc)], driverOptions: new GeneratorDriverOptions(IncrementalGeneratorOutputKind.None, trackIncrementalGeneratorSteps: true));
		driver = driver.RunGenerators(compilation, TestContext.Current.CancellationToken);
		driver = driver.RunGenerators(compilation.AddSyntaxTrees(CSharpSyntaxTree.ParseText("namespace App; internal sealed class Other;", cancellationToken: TestContext.Current.CancellationToken)), TestContext.Current.CancellationToken);
		IncrementalGeneratorRunStep step = Assert.Single(driver.GetRunResult().Results[0].TrackedSteps["Xrc"]);
		Assert.All(step.Outputs, output => Assert.Equal(IncrementalStepRunReason.Cached, output.Reason));
	}

	[Fact]
	public void ReportsWhatItCanNotWrite() {
		Assert.Equal("WXKXRC001", Assert.Single(Run("[WxKit.Xrc(\"Ui/Main.xrc\", \"main_frame\")] class NotPartial;").Diagnostics).Id);
		Assert.Equal("WXKXRC002", Assert.Single(Run("[WxKit.Xrc(\"Other.xrc\", \"main_frame\")] partial class Missing;").Diagnostics).Id);
		Assert.Equal("WXKXRC003", Assert.Single(Run("[WxKit.Xrc(\"Ui/Main.xrc\", \"main_frame\")] partial class Broken;", xrc: "<resource>").Diagnostics).Id);
		Assert.Equal("WXKXRC004", Assert.Single(Run("[WxKit.Xrc(\"Ui/Main.xrc\", \"nothing\")] partial class Nothing;").Diagnostics).Id);
	}

	[Theory]
	[InlineData("ok_button", "OkButton")]
	[InlineData("m_okButton", "OkButton")]
	[InlineData("save-as", "SaveAs")]
	[InlineData("1st", "_1st")]
	public void NamesPropertiesAsCSharpDoes(string name, string property) => Assert.Equal(property, XrcGenerator.Resource.PropertyNameOf(name));

	private sealed class Text(string path, string text) : AdditionalText {
		public override string Path { get; } = path;

		public override SourceText GetText(CancellationToken cancellationToken = default) => SourceText.From(text);
	}
}
