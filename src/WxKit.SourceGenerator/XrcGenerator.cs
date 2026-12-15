using System.Collections.Immutable;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace WxKit.SourceGenerator;

/// <summary>
/// Writes the class each XrcAttribute is on: one that makes the resource the attribute names, from
/// the XRC file it names, which it embeds, and gives the resource and its named children as typed
/// properties.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class XrcGenerator : IIncrementalGenerator {
	private const string AttributeName = "WxKit.XrcAttribute";

	internal static readonly DiagnosticDescriptor NotPartial = new("WXKXRC001", "The class must be partial and top-level", "The class '{0}' has the Xrc attribute, so it must be a partial class that is not static, generic, or nested in another type", "WxKit.Xrc", DiagnosticSeverity.Error, true);
	internal static readonly DiagnosticDescriptor NoFile = new("WXKXRC002", "The XRC file is not in the project", "'{0}' is not one of the project's AdditionalFiles, which WxKit makes every .xrc file in the project", "WxKit.Xrc", DiagnosticSeverity.Error, true);
	internal static readonly DiagnosticDescriptor BadXml = new("WXKXRC003", "The XRC file is not XML", "'{0}' is not XML: {1}", "WxKit.Xrc", DiagnosticSeverity.Error, true);
	internal static readonly DiagnosticDescriptor NoObject = new("WXKXRC004", "The XRC file has no such resource", "'{0}' has no top-level object named '{1}'", "WxKit.Xrc", DiagnosticSeverity.Error, true);

	public void Initialize(IncrementalGeneratorInitializationContext context) {
		IncrementalValuesProvider<Request> requests = context.SyntaxProvider.ForAttributeWithMetadataName(
			AttributeName,
			static (node, _) => node is ClassDeclarationSyntax,
			static (attribute, _) => Request.From(attribute));
		IncrementalValueProvider<ImmutableArray<XrcFile>> files = context.AdditionalTextsProvider
			.Where(static file => file.Path.EndsWith(".xrc", StringComparison.OrdinalIgnoreCase))
			.Select(static (file, cancellation) => new XrcFile(file.Path, file.GetText(cancellation)?.ToString()))
			.Collect();
		// The compilation changes with every edit, but WxKit's classes don't, so what is read from it
		// compares equal, and the classes are only written again when something they come from changed.
		IncrementalValueProvider<Types> types = context.CompilationProvider.Select(static (compilation, _) => Types.From(compilation));
		IncrementalValueProvider<string?> projectDirectory = context.AnalyzerConfigOptionsProvider.Select(static (options, _) =>
			options.GlobalOptions.TryGetValue("build_property.projectdir", out string? directory) && directory.Length > 0 ? directory : null);
		context.RegisterSourceOutput(requests.Combine(files).Combine(projectDirectory).Combine(types).WithTrackingName("Xrc"), static (output, input) => {
			(((Request request, ImmutableArray<XrcFile> xrcFiles), string? directory), Types types) = input;
			Generate(output, request, xrcFiles, directory, types);
		});
	}

	private static void Generate(SourceProductionContext output, Request request, ImmutableArray<XrcFile> files, string? directory, Types types) {
		if (!request.IsValid) {
			output.ReportDiagnostic(Diagnostic.Create(NotPartial, request.Location.ToLocation(), request.ClassName));
			return;
		}
		XrcFile? file = Find(files, directory, request.Path);
		if (file?.Text is null) {
			output.ReportDiagnostic(Diagnostic.Create(NoFile, request.AttributeLocation.ToLocation(), request.Path));
			return;
		}
		XDocument document;
		try {
			document = XDocument.Parse(file.Text);
		} catch (XmlException error) {
			output.ReportDiagnostic(Diagnostic.Create(BadXml, request.AttributeLocation.ToLocation(), request.Path, error.Message));
			return;
		}
		XElement? root = document.Root?.Elements().FirstOrDefault(element => element.Name.LocalName == "object" && (string?)element.Attribute("name") == request.ObjectName);
		if (root is null) {
			output.ReportDiagnostic(Diagnostic.Create(NoObject, request.AttributeLocation.ToLocation(), request.Path, request.ObjectName));
			return;
		}
		Resource resource = Resource.Read(root, types);
		string resourceName = "xrc:" + request.Path.Replace('\\', '/');
		output.AddSource($"{request.HintName}.Xrc.g.cs", SourceText.From(Write(request, resource, resourceName, file.Text), Encoding.UTF8));
	}

	// The file the attribute names, relative to the project, or, when the build doesn't say where
	// the project is, the one whose path ends so.
	private static XrcFile? Find(ImmutableArray<XrcFile> files, string? directory, string path) {
		string relative = path.Replace('\\', '/').TrimStart('/');
		if (directory is not null) {
			string full = Normalize(System.IO.Path.Combine(directory, relative));
			foreach (XrcFile file in files) {
				if (string.Equals(Normalize(file.Path), full, StringComparison.OrdinalIgnoreCase)) return file;
			}
		}
		foreach (XrcFile file in files) {
			string candidate = file.Path.Replace('\\', '/');
			if (candidate.EndsWith("/" + relative, StringComparison.OrdinalIgnoreCase) || string.Equals(candidate, relative, StringComparison.OrdinalIgnoreCase)) return file;
		}
		return null;
	}

	private static string Normalize(string path) {
		try {
			return System.IO.Path.GetFullPath(path).Replace('\\', '/');
		} catch (Exception error) when (error is ArgumentException or NotSupportedException or System.IO.PathTooLongException) {
			return path.Replace('\\', '/');
		}
	}

	internal static string Write(Request request, Resource resource, string resourceName, string xml) {
		StringBuilder code = new();
		code.AppendLine("// <auto-generated/>");
		code.AppendLine("#nullable enable");
		if (request.Namespace.Length > 0) code.Append("namespace ").Append(request.Namespace).AppendLine(";");
		code.AppendLine();
		code.Append("partial class ").Append(request.ClassName).AppendLine(" {");
		code.Append("\tprivate const string XrcResourceName = ").Append(Literal(resourceName)).AppendLine(";");
		code.Append("\tprivate const string XrcDocument = ").Append(Literal(xml)).AppendLine(";");
		code.AppendLine();
		code.Append("\t/// <summary>The ").Append(Escape(resource.ClassName)).Append(" \"").Append(Escape(request.ObjectName)).AppendLine("\" in the XRC file.</summary>");
		code.Append("\tpublic ").Append(resource.TypeName).Append(' ').Append(resource.PropertyName).AppendLine(" { get; }");
		foreach (Member member in resource.Windows) {
			code.Append("\t/// <summary>The ").Append(Escape(member.ClassName)).Append(" \"").Append(Escape(member.Name)).AppendLine("\".</summary>");
			code.Append("\tpublic ").Append(member.TypeName).Append(' ').Append(member.PropertyName).AppendLine(" { get; }");
		}
		foreach (Member member in resource.Ids) {
			code.Append("\t/// <summary>The id of the ").Append(Escape(member.ClassName)).Append(" \"").Append(Escape(member.Name)).AppendLine("\", which its events are sent with.</summary>");
			code.Append("\tpublic static int ").Append(member.PropertyName).Append(" => global::WxKit.XmlResource.Id(").Append(Literal(member.Name)).AppendLine(");");
		}
		code.AppendLine();
		code.Append("\tprivate ").Append(request.ClassName).Append('(').Append(resource.TypeName).AppendLine(" root) {");
		code.Append("\t\t").Append(resource.PropertyName).AppendLine(" = root;");
		foreach (Member member in resource.Windows) {
			code.Append("\t\t").Append(member.PropertyName).Append(" = root.FindWindow(").Append(Literal(member.Name)).Append(") as ").Append(member.TypeName)
				.Append(" ?? throw new global::System.InvalidOperationException(").Append(Literal($"The XRC resource has no {member.ClassName} named '{member.Name}'.")).AppendLine(");");
		}
		code.AppendLine("\t}");
		code.AppendLine();
		code.Append("\t/// <summary>Makes the ").Append(Escape(resource.ClassName)).Append(" \"").Append(Escape(request.ObjectName)).Append("\", with its children, as a child of <paramref name=\"parent\"/> if given, which a panel needs.</summary>").AppendLine();
		code.Append("\tpublic static ").Append(request.ClassName).AppendLine(" Create(global::WxKit.Window? parent = null) {");
		code.AppendLine("\t\tglobal::WxKit.XmlResource.EnsureLoaded(XrcResourceName, XrcDocument);");
		code.Append("\t\t").Append(resource.TypeName).Append(" root = global::WxKit.XmlResource.Create<").Append(resource.TypeName).Append(">(").Append(Literal(request.ObjectName)).AppendLine(", parent);");
		if (resource.Windows.Count == 0 || !resource.IsWindow) {
			code.Append("\t\treturn new ").Append(request.ClassName).AppendLine("(root);");
		} else {
			code.AppendLine("\t\ttry {");
			code.Append("\t\t\treturn new ").Append(request.ClassName).AppendLine("(root);");
			code.AppendLine("\t\t} catch {");
			code.AppendLine("\t\t\troot.Destroy();");
			code.AppendLine("\t\t\tthrow;");
			code.AppendLine("\t\t}");
		}
		code.AppendLine("\t}");
		code.AppendLine("}");
		return code.ToString();
	}

	private static string Literal(string text) => "@\"" + text.Replace("\"", "\"\"") + "\"";

	private static string Escape(string text) => text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");

	internal sealed record XrcFile(string Path, string? Text);

	// Where a diagnostic goes, kept as its parts, since a Location keeps its syntax tree alive and
	// doesn't compare equal to the same place in the next one.
	internal sealed record Place(string FilePath, TextSpan Span, LinePositionSpan LineSpan) {
		public static Place Of(Location location) => new(location.SourceTree?.FilePath ?? "", location.SourceSpan, location.GetLineSpan().Span);

		public Location ToLocation() => Location.Create(FilePath, Span, LineSpan);
	}

	// What an XrcAttribute asks for, and of which class.
	internal sealed record Request(string ClassName, string Namespace, string HintName, string Path, string ObjectName, bool IsValid, Place Location, Place AttributeLocation) {
		public static Request From(GeneratorAttributeSyntaxContext context) {
			INamedTypeSymbol type = (INamedTypeSymbol)context.TargetSymbol;
			ClassDeclarationSyntax declaration = (ClassDeclarationSyntax)context.TargetNode;
			AttributeData attribute = context.Attributes[0];
			ImmutableArray<TypedConstant> arguments = attribute.ConstructorArguments;
			bool isPartial = declaration.Modifiers.Any(modifier => modifier.ValueText == "partial");
			Location identifier = declaration.Identifier.GetLocation();
			return new Request(
				type.Name,
				type.ContainingNamespace.IsGlobalNamespace ? "" : type.ContainingNamespace.ToDisplayString(),
				type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat).Replace("global::", "").Replace('<', '_').Replace('>', '_'),
				arguments.Length > 0 ? arguments[0].Value as string ?? "" : "",
				arguments.Length > 1 ? arguments[1].Value as string ?? "" : "",
				isPartial && !type.IsStatic && type.TypeParameters.Length == 0 && type.ContainingType is null,
				Place.Of(identifier),
				Place.Of(attribute.ApplicationSyntaxReference?.GetSyntax().GetLocation() ?? identifier));
		}
	}

	// A class of WxKit's an XRC class can be: wxButton's is WxKit.Button.
	internal sealed record Known(string Name, string FullName, bool IsWindow);

	// WxKit's event handler classes, by name, read from the compilation, which they compare equal
	// across while WxKit doesn't change.
	internal sealed class Types : IEquatable<Types> {
		private readonly ImmutableArray<Known> _known;
		private Dictionary<string, Known>? _byName;

		private Types(ImmutableArray<Known> known) => _known = known;

		public static Types From(Compilation compilation) {
			INamedTypeSymbol? handler = compilation.GetTypeByMetadataName("WxKit.EvtHandler");
			INamedTypeSymbol? window = compilation.GetTypeByMetadataName("WxKit.Window");
			if (handler is null) return new Types([]);
			ImmutableArray<Known>.Builder known = ImmutableArray.CreateBuilder<Known>();
			foreach (INamedTypeSymbol type in handler.ContainingNamespace.GetTypeMembers()) {
				if (type.Arity == 0 && DerivesFrom(type, handler)) known.Add(new Known(type.Name, type.ToDisplayString(), DerivesFrom(type, window)));
			}
			known.Sort(static (first, second) => string.CompareOrdinal(first.Name, second.Name));
			return new Types(known.ToImmutable());
		}

		// The class, if WxKit binds it and it is a window, or another event handler for the resource
		// itself, such as a menu.
		public Known? Find(string className, bool resource) {
			if (!className.StartsWith("wx", StringComparison.Ordinal) || className.Length < 3) return null;
			_byName ??= _known.ToDictionary(static known => known.Name, StringComparer.Ordinal);
			return _byName.TryGetValue(className.Substring(2), out Known? type) && (type.IsWindow || resource) ? type : null;
		}

		public bool Equals(Types? other) => other is not null && _known.SequenceEqual(other._known);

		public override bool Equals(object? obj) => Equals(obj as Types);

		public override int GetHashCode() => _known.Length;

		private static bool DerivesFrom(INamedTypeSymbol type, INamedTypeSymbol? baseType) {
			if (baseType is null) return false;
			for (INamedTypeSymbol? current = type; current is not null; current = current.BaseType) {
				if (SymbolEqualityComparer.Default.Equals(current, baseType)) return true;
			}
			return false;
		}
	}

	internal sealed class Member(string name, string className, string typeName, string propertyName) {
		public string Name { get; } = name;
		public string ClassName { get; } = className;
		public string TypeName { get; } = typeName;
		public string PropertyName { get; } = propertyName;
	}

	// The resource's object, and the named objects in it the class gives.
	internal sealed class Resource {
		// The objects in a resource that are parts of their parent, not objects of their own.
		private static readonly HashSet<string> IdClasses = new(StringComparer.Ordinal) { "wxMenuItem", "tool" };

		public string ClassName { get; private set; } = "";
		public string TypeName { get; private set; } = "";
		public string PropertyName { get; private set; } = "";
		public bool IsWindow { get; private set; }
		public List<Member> Windows { get; } = [];
		public List<Member> Ids { get; } = [];

		public static Resource Read(XElement root, Types types) {
			string className = (string?)root.Attribute("class") ?? "";
			Known? type = types.Find(className, resource: true);
			Resource resource = new() {
				ClassName = className,
				TypeName = type is null ? "global::WxKit.Window" : "global::" + type.FullName,
				PropertyName = type?.Name ?? "Window",
				IsWindow = type is null || type.IsWindow,
			};
			HashSet<string> used = new(StringComparer.Ordinal) { resource.PropertyName };
			HashSet<string> seen = new(StringComparer.Ordinal);
			foreach (XElement element in root.Descendants().Where(element => element.Name.LocalName == "object")) {
				string? name = (string?)element.Attribute("name");
				string objectClass = (string?)element.Attribute("class") ?? "";
				// A stock id, such as wxID_OK, is wxWidgets', not the resource's.
				if (name is null || name.Length == 0 || name.StartsWith("wxID_", StringComparison.Ordinal)) continue;
				if (IdClasses.Contains(objectClass)) {
					if (seen.Add("id:" + name)) resource.Ids.Add(new Member(name, objectClass, "int", Unique(used, PropertyNameOf(name) + "Id")));
					continue;
				}
				// A window inside a menu bar or a menu isn't one, and a sizer has no window to find.
				if (!resource.IsWindow || objectClass.EndsWith("Sizer", StringComparison.Ordinal) || objectClass is "wxMenuBar" or "wxMenu" || !seen.Add("window:" + name)) continue;
				Known? childType = types.Find(objectClass, resource: false);
				if (childType is null && !IsUnboundWindow(objectClass)) continue;
				string typeName = childType is null ? "global::WxKit.Window" : "global::" + childType.FullName;
				resource.Windows.Add(new Member(name, objectClass, typeName, Unique(used, PropertyNameOf(name))));
			}
			return resource;
		}

		// Classes WxKit doesn't bind that are windows, which the class gives as plain windows: a few of
		// wxWidgets', unknown, which stands for a control the application makes, and the application's
		// own controls. XRC's other lowercase classes, such as sizeritem, spacer, and notebookpage,
		// are parts of their parent.
		private static bool IsUnboundWindow(string className) => className.StartsWith("wx", StringComparison.Ordinal)
			? className is "wxHtmlWindow" or "wxSimpleHtmlListBox" or "wxRichTextCtrl" or "wxPropertySheetDialog" or "wxGrid"
			: className == "unknown" || (className.Length > 0 && !char.IsLower(className[0]));

		private static string Unique(HashSet<string> used, string name) {
			string candidate = name;
			for (int number = 2; !used.Add(candidate); number++) candidate = name + number.ToString(System.Globalization.CultureInfo.InvariantCulture);
			return candidate;
		}

		// "ok_button" and "m_okButton" are OkButton, as C# names a property.
		internal static string PropertyNameOf(string name) {
			string trimmed = name.StartsWith("m_", StringComparison.Ordinal) && name.Length > 2 ? name.Substring(2) : name;
			StringBuilder property = new();
			bool upper = true;
			foreach (char character in trimmed) {
				if (!char.IsLetterOrDigit(character)) {
					upper = true;
					continue;
				}
				property.Append(upper ? char.ToUpperInvariant(character) : character);
				upper = false;
			}
			if (property.Length == 0) property.Append("Item");
			if (char.IsDigit(property[0])) property.Insert(0, '_');
			return property.ToString();
		}
	}
}
