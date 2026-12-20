using System.Globalization;
using System.Text.RegularExpressions;
using WxKit.Generator.Doxygen;

namespace WxKit.Generator.Binding;

internal sealed partial class Binder {
	private BoundStyles? BindStyles(BoundClass bound) {
		if (bound.Source.Styles.Count == 0 && bound.Tweak.AddedStyles.Count == 0) return null;
		string? prefix = bound.Tweak.StylePrefix ?? Naming.SharedStylePrefix(bound.Source.Styles.Select(static style => style.Name), api.Constants.ContainsKey);
		List<BoundStyle> members = [];
		foreach (DoxygenStyle style in bound.Source.Styles.Where(style => !bound.Tweak.IgnoredStyles.Contains(style.Name))) {
			if (style.Name.Contains("_EX_", StringComparison.Ordinal)) {
				_skipped.Add($"{bound.CppName} style {style.Name}: extra styles are not bound yet");
				continue;
			}
			if (_constants.Value(style.Name) is not long value) {
				_skipped.Add($"{bound.CppName} style {style.Name}: its value is unknown");
				continue;
			}
			// Under a name of its own, a zero style would make HasFlag true for every value.
			if (value == 0) {
				_skipped.Add($"{bound.CppName} style {style.Name}: it is 0, which None is");
				continue;
			}
			string name = Naming.Style(style.Name, prefix, bound.CppName);
			if (members.Any(existing => existing.Name == name)) continue;
			members.Add(new BoundStyle(name, style.Name, value, style.Description));
		}
		foreach ((string constant, string name, string description, long? given) in bound.Tweak.AddedStyles) {
			long? known = _constants.Value(constant) ?? _constants.Evaluate(constant);
			if (known is not null && given is not null && known != given) throw new InvalidOperationException($"A tweak gives {bound.CppName} the style {constant} the value {given}, but the headers give it {known}.");
			long value = known ?? given ?? throw new InvalidOperationException($"A tweak gives {bound.CppName} the style {constant}, whose value is unknown.");
			members.RemoveAll(existing => existing.Name == name);
			members.Add(new BoundStyle(name, constant, value, description));
		}
		if (bound.CppName != "wxWindow" && bound.Handle == HandleKind.Window && !bound.Tweak.KeepsStylesApart && _classes.GetValueOrDefault("wxWindow")?.Styles is BoundStyles shared) {
			foreach (BoundStyle style in shared.Members.Where(static style => style.Value != 0)) {
				if (!members.Any(existing => existing.Name == style.Name || existing.Value == style.Value)) members.Add(style);
			}
		}
		if (!members.Any(static member => member.Name == "None")) members.Insert(0, new BoundStyle("None", "0", 0, "No styles."));
		return new BoundStyles(bound.Name + "Style", members);
	}

	private BoundEnum? EnumFor(string cppName) {
		if (cppName.Length == 0) return null;
		if (_enums.TryGetValue(cppName, out BoundEnum? cached)) return cached;
		_enums[cppName] = null;
		if (!api.Enums.TryGetValue(cppName, out DoxygenEnum? source) || source.Values.Count == 0) return null;
		EnumTweak? tweak = tweaks.Enums.GetValueOrDefault(cppName);
		string managed = tweak?.Name ?? Naming.Type(cppName.Contains("::", StringComparison.Ordinal) ? cppName[(cppName.LastIndexOf(':') + 1)..] : cppName);
		List<BoundStyle> members = EnumMembers(cppName, source, tweak?.MemberPrefix, [.. tweaks.ExcludedEnumMembers.GetValueOrDefault(cppName) ?? []]);
		if (tweaks.AddedEnumMembers.TryGetValue(cppName, out List<(string Name, long Value, string Description, string Wraps)>? added)) members.AddRange(added.Select(static member => new BoundStyle(member.Name, member.Wraps, member.Value, member.Description)));
		if (tweak?.IsFlags == true && members.All(static member => member.Value != 0)) members.Insert(0, new BoundStyle("None", "0", 0, "None of the flags."));
		BoundEnum bound = new(managed, cppName, members) { IsFlags = tweak?.IsFlags ?? false, Guard = tweak?.Guard };
		_enums[cppName] = bound;
		return bound;
	}

	private List<BoundStyle> EnumMembers(string owner, DoxygenEnum source, string? memberPrefix, string[]? exclude = null, bool sentinels = false, IReadOnlyDictionary<string, string>? leadingWords = null) {
		int shared = SharedWords(source);
		List<BoundStyle> members = [];
		HashSet<string> renamed = new(StringComparer.Ordinal);
		foreach (DoxygenEnumValue value in source.Values) {
			if (exclude?.Contains(value.Name) == true) continue;
			if (!sentinels && IsSentinel(value.Name)) continue;
			if (_constants.Value(value.Name) is not long number) {
				_skipped.Add($"enum {owner}: the value of {value.Name} is unknown or depends on the platform");
				continue;
			}
			string name = tweaks.EnumMemberNames.TryGetValue(value.Name, out string? given) || StyledTextWords.Commands.TryGetValue(value.Name, out given) ? given : memberPrefix is not null && value.Name.StartsWith(memberPrefix, StringComparison.Ordinal) ? Naming.Words(value.Name[memberPrefix.Length..]) : MemberName(value.Name, shared, leadingWords);
			if (char.IsDigit(name[0])) name = "Value" + name;
			if (leadingWords is not null && members.FirstOrDefault(existing => existing.Name == name) is BoundStyle same && (renamed.Contains(name) || MemberName(value.Name, shared) != name)) throw new InvalidOperationException($"{value.Name} and {same.Constant} of {owner} are both named {name}.");
			if (leadingWords is not null && MemberName(value.Name, shared) != name) renamed.Add(name);
			string constant = source.Scope is string scope ? $"{scope}::{value.Name}" : value.Name;
			if (members.All(existing => existing.Name != name)) members.Add(new BoundStyle(name, constant, number, value.Brief));
		}
		return members;
	}

	private static bool IsSentinel(string constant) => constant.EndsWith("_MAX", StringComparison.OrdinalIgnoreCase) || constant.EndsWith("_INVALID", StringComparison.Ordinal) || constant.EndsWith("_FIRST", StringComparison.Ordinal) || constant.EndsWith("_LAST", StringComparison.Ordinal) || constant is "wxBORDER_MASK" or "wxFONTENCODING_MACMAX" or "wxBITMAP_TYPE_TIF" or "wxBITMAP_TYPE_TIF_RESOURCE";

	private readonly HashSet<string> _groupedConstants = new(StringComparer.Ordinal);

	private void BindConstantEnum(ConstantEnumTweak group) {
		List<string> names = group.Constants is IReadOnlyList<string> named
			? [.. named.Select(name => api.Constants.ContainsKey(name) ? name : throw new InvalidOperationException($"A tweak binds the constant {name}, which the interface headers do not have."))]
			: [.. api.Constants.Keys.Where(name => name.StartsWith(group.Prefix, StringComparison.Ordinal) && !group.ExcludePrefixes.Any(excluded => name.StartsWith(excluded, StringComparison.Ordinal))).Order(StringComparer.Ordinal)];
		if (tweaks.PrefixConstantClasses.Any(constants => group.Prefix.StartsWith(constants.Prefix, StringComparison.Ordinal) || names.Any(name => name.StartsWith(constants.Prefix, StringComparison.Ordinal)))) {
			names.RemoveAll(name => !api.HeaderDefines.TryGetValue(name, out string? defined) || defined.Contains("DEPRECATED", StringComparison.Ordinal));
			_groupedConstants.UnionWith(names);
		}
		if (names.Count == 0) throw new InvalidOperationException($"A tweak binds the constants named {group.Prefix}*, which the interface headers do not have.");
		DoxygenEnum source = new($"{group.Prefix}*", [.. names.Select(static name => new DoxygenEnumValue(name, string.Empty))]);
		List<BoundStyle> members = [.. EnumMembers(source.Name, source, memberPrefix: null)];
		if (tweaks.AddedEnumMembers.TryGetValue(group.Name, out List<(string Name, long Value, string Description, string Wraps)>? added)) members.AddRange(added.Select(static member => new BoundStyle(member.Name, member.Wraps, member.Value, member.Description)));
		members = [.. members.OrderBy(static member => member.Value)];
		if (group.IsFlags && members.All(static member => member.Value != 0)) members.Insert(0, new BoundStyle("None", "0", 0, "None of the flags."));
		_enums[group.Name] = new BoundEnum(group.Name, source.Name, members) { IsFlags = group.IsFlags, Guard = group.Guard };
	}

	private static int SharedWords(DoxygenEnum source) {
		List<string[]> words = [.. source.Values.Select(static value => Words(value.Name))];
		int shared = 0;
		while (words.All(found => found.Length > shared + 1 && found[shared] == words[0][shared])) shared++;
		return shared;
	}

	private static string MemberName(string constant, int shared, IReadOnlyDictionary<string, string>? leadingWords = null) {
		string[] words = Words(constant)[shared..];
		IReadOnlyDictionary<string, string>? own = constant.StartsWith("wxSTC_", StringComparison.Ordinal) ? StyledTextWords.Abbreviations : null;
		if (leadingWords is not null && words.Length > 1 && leadingWords.TryGetValue(words[0], out string? leading)) return leading + Naming.Words(string.Join('_', words[1..]), own);
		return Naming.Words(string.Join('_', words), own);
	}

	private static string[] Words(string constant) => (constant.StartsWith("wx", StringComparison.Ordinal) ? constant[2..] : constant).Split('_');
}
