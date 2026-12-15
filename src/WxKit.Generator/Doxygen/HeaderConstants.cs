using System.Text.RegularExpressions;

namespace WxKit.Generator.Doxygen;

internal static partial class HeaderConstants {
	public static Dictionary<string, string> ReadDeprecatedGuiConstants(string defsHeader) {
		Dictionary<string, string> constants = new(StringComparer.Ordinal);
		Match block = EnumPattern().Match(File.ReadAllText(defsHeader));
		if (!block.Success) throw new InvalidOperationException($"{defsHeader} no longer has the wxDeprecatedGUIConstants enum.");
		string body = CommentPattern().Replace(block.Groups[1].Value, " ");
		string previous = "-1";
		foreach (string entry in body.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)) {
			string[] parts = entry.Split('=', 2, StringSplitOptions.TrimEntries);
			constants[parts[0]] = parts.Length == 2 ? parts[1] : $"({previous}) + 1";
			previous = parts[0];
		}
		return constants;
	}

	// Not their subdirectories, which hold the ports' own headers, whose values differ.
	public static HeaderValues ReadValues(params string[] includeDirectories) {
		Dictionary<string, string> values = new(StringComparer.Ordinal);
		HashSet<string> conditional = new(StringComparer.Ordinal);
		Dictionary<string, string> defines = new(StringComparer.Ordinal);
		foreach (string header in includeDirectories.SelectMany(static directory => Directory.EnumerateFiles(directory, "*.h"))) {
			string text = ContinuationPattern().Replace(CommentPattern().Replace(File.ReadAllText(header), " "), " ");
			foreach (Match define in DefinePattern().Matches(text)) {
				string name = define.Groups[1].Value;
				string value = WhitespacePattern().Replace(define.Groups[2].Value, " ").Trim();
				if (defines.TryGetValue(name, out string? existing) && existing != value) conditional.Add(name);
				defines[name] = value;
			}
			string marked = DirectivePattern().Replace(text, static directive => $",#{directive.Groups[1].Value},");
			foreach (Match block in AnyEnumPattern().Matches(marked)) {
				string previous = "-1";
				int depth = 0;
				bool shifted = false;
				foreach (string entry in block.Groups[1].Value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)) {
					if (entry.StartsWith('#')) {
						if (entry.StartsWith("#if", StringComparison.Ordinal)) depth++;
						if (entry == "#endif") depth--;
						continue;
					}
					string[] parts = entry.Split('=', 2, StringSplitOptions.TrimEntries);
					if (!IdentifierPattern().IsMatch(parts[0])) break;
					string value = parts.Length == 2 ? WhitespacePattern().Replace(parts[1], " ") : $"({previous}) + 1";
					previous = parts[0];
					if (depth > 0 || (shifted && parts.Length == 1)) conditional.Add(parts[0]);
					shifted = depth > 0 || (shifted && parts.Length == 1);
					if (values.TryGetValue(parts[0], out string? existing) && existing != value) conditional.Add(parts[0]);
					values[parts[0]] = value;
				}
			}
		}
		foreach (string name in conditional) values.Remove(name);
		foreach (string name in conditional) defines.Remove(name);
		return new HeaderValues(values, conditional) { Defines = defines };
	}

	// The interface headers declare the art ids only as variables.
	public static Dictionary<string, string> ReadArtIds(string artProviderHeader) {
		Dictionary<string, string> ids = new(StringComparer.Ordinal);
		foreach (Match match in ArtIdPattern().Matches(File.ReadAllText(artProviderHeader))) {
			ids[match.Groups[1].Value] = match.Groups[3].Value + (match.Groups[2].Value == "CLIENT" ? "_C" : string.Empty);
		}
		if (ids.Count == 0) throw new InvalidOperationException($"{artProviderHeader} no longer defines its ids the way the generator reads them.");
		return ids;
	}

	[GeneratedRegex(@"^#define\s+(wxART_\w+)\s+wxART_MAKE_(ART|CLIENT)_ID\((\w+)\)", RegexOptions.Multiline)]
	private static partial Regex ArtIdPattern();

	[GeneratedRegex(@"enum wxDeprecatedGUIConstants\s*\{(.*?)\};", RegexOptions.Singleline)]
	private static partial Regex EnumPattern();

	[GeneratedRegex(@"/\*.*?\*/|//[^\n]*", RegexOptions.Singleline)]
	private static partial Regex CommentPattern();

	[GeneratedRegex(@"\benum(?:\s+class)?(?:\s+\w+)?(?:\s*:\s*\w+)?\s*\{([^{}]*)\}", RegexOptions.Singleline)]
	private static partial Regex AnyEnumPattern();

	[GeneratedRegex(@"^[ \t]*#[ \t]*(\w+).*$", RegexOptions.Multiline)]
	private static partial Regex DirectivePattern();

	[GeneratedRegex(@"^[ \t]*#[ \t]*define[ \t]+(wx\w+)\b(?!\()[ \t]+(.+?)[ \t]*\r?$", RegexOptions.Multiline)]
	private static partial Regex DefinePattern();

	[GeneratedRegex(@"\\[ \t]*\r?\n")]
	private static partial Regex ContinuationPattern();

	[GeneratedRegex(@"^(?:wx|WX)\w+$")]
	private static partial Regex IdentifierPattern();

	[GeneratedRegex(@"\s+")]
	private static partial Regex WhitespacePattern();
}

/// <param name="Values">The enum values the real headers give, by name.</param>
/// <param name="Conditional">The constants whose value depends on the platform or the build.</param>
internal sealed record HeaderValues(IReadOnlyDictionary<string, string> Values, IReadOnlySet<string> Conditional) {
	/// <summary>The real headers' #defines, by name, other than those written more than one way.</summary>
	public IReadOnlyDictionary<string, string> Defines { get; init; } = new Dictionary<string, string>();
}
