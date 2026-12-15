using WxKit.Generator.Binding;
using WxKit.Generator.Doxygen;
using WxKit.Generator.Emitting;

if (args.Length != 2) {
	Console.Error.WriteLine("Usage: WxKit.Generator <Doxygen XML directory> <repository root>");
	return 2;
}
string xml = args[0];
string root = args[1];
DoxygenApi read = DoxygenReader.Read(xml);
// The interface headers use a few constants only the real headers define, such as wxDEFAULT.
Dictionary<string, string> constants = new(read.Constants);
foreach ((string name, string value) in HeaderConstants.ReadDeprecatedGuiConstants(Path.Combine(root, "native", "wxWidgets", "include", "wx", "defs.h"))) constants.TryAdd(name, value);
// The real headers' enum values win: the interface headers leave some out, and Doxygen cuts
// others short at a continued line.
string include = Path.Combine(root, "native", "wxWidgets", "include", "wx");
HeaderValues header = HeaderConstants.ReadValues(include, Path.Combine(include, "stc"));
foreach ((string name, string value) in header.Values) constants[name] = value;
// A platform-dependent constant has no one C# value, so the C++ default applies instead.
foreach (string name in header.Conditional) constants.Remove(name);
Dictionary<string, string> artIds = HeaderConstants.ReadArtIds(Path.Combine(root, "native", "wxWidgets", "include", "wx", "artprov.h"));
DoxygenApi api = read with { Constants = constants, StringConstants = artIds, PlatformConstants = header.Conditional, HeaderDefines = header.Defines };
Tweaks tweaks = new();
WxKit.Generator.Tweaks.Core.Apply(tweaks);
BindingResult result = new Binder(api, tweaks).Bind();
string shim = Path.Combine(root, "native", "shim");
string managed = Path.Combine(root, "src", "WxKit", "Generated");
// Everything is made before anything is written, so a run that fails leaves the files as they were.
List<(string Path, string Text)> files = [(Path.Combine(shim, "include", "wxkit_generated.h"), ShimEmitter.Header(result))];
string generated = Path.Combine(shim, "generated");
foreach ((string fileName, string text) in ShimEmitter.Files(result)) files.Add((Path.Combine(generated, fileName), text));
files.Add((Path.Combine(root, "src", "WxKit", "Interop", "WxKitNative.g.cs"), InteropEmitter.Source(result)));
string[] handwritten = Directory.GetFiles(Path.Combine(shim, "src"), "*.cpp", SearchOption.AllDirectories);
files.Add((Path.Combine(root, "src", "WxKit", "Interop", "WxKitNative.Header.g.cs"), HeaderInteropEmitter.Source(Path.Combine(shim, "include", "wxkit.h"), handwritten)));
foreach ((string fileName, string text) in ManagedEmitter.Files(result)) files.Add((Path.Combine(managed, fileName), text));
foreach ((string path, string text) in files) Write(path, text);
// Windows' and macOS's file systems ignore case.
HashSet<string> written = new(files.Select(static file => Path.GetFullPath(file.Path)), OperatingSystem.IsWindows() || OperatingSystem.IsMacOS() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
foreach (string stale in Directory.GetFiles(generated).Concat(Directory.GetFiles(managed, "*.g.cs")).Where(file => !written.Contains(Path.GetFullPath(file)))) File.Delete(stale);
int functions = result.Classes.Sum(static bound => bound.Functions.Count());
Console.WriteLine($"Bound {result.Classes.Count(static bound => !bound.Tweak.IsHandwritten)} classes, {functions} functions, and {result.EventTypes.Count} event types.");
string report = Path.Combine(root, "artifacts", "generator-report.txt");
Write(report, string.Join('\n', result.Skipped) + "\n");
Console.WriteLine($"Skipped {result.Skipped.Count} members; see {report}.");
return 0;

// Unchanged files are left alone, since the generated headers are in every shim source's precompiled header.
static void Write(string path, string text) {
	text = text.ReplaceLineEndings("\n");
	if (File.Exists(path) && File.ReadAllText(path) == text) return;
	Directory.CreateDirectory(Path.GetDirectoryName(path)!);
	File.WriteAllText(path, text);
}
