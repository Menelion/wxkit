using System.Globalization;
using System.Text.RegularExpressions;
using WxKit.Generator.Doxygen;

namespace WxKit.Generator.Binding;

internal sealed partial class Binder {
	private void BindMembers(BoundClass bound) {
		ClassTweak tweak = bound.Tweak;
		IEnumerable<DoxygenMember> members = MembersOf(bound.Source, tweak.InheritsUnboundBases);
		foreach (string source in tweak.Borrowed.Keys) {
			if (!api.Classes.TryGetValue(source, out DoxygenClass? lender)) throw new InvalidOperationException($"A tweak gives {bound.CppName} the members of {source}, which the interface headers do not have.");
			members = members.Concat(lender.Members.Where(member => member.Name != source && member.Name != "~" + source && !bound.Source.Members.Any(own => own.Name == member.Name)).Select(member => member with { Mixin = source }));
		}
		List<DoxygenMember> candidates = [.. members.Where(static member => member.IsPublic && !member.Name.StartsWith('~') && !member.Name.StartsWith("operator", StringComparison.Ordinal))];
		candidates.RemoveAll(member => member.Name != bound.CppName && candidates.Any(other => other.Name == member.Name && other.IsStatic == member.IsStatic && other.Parameters.Count < member.Parameters.Count && RepeatsWithCoordinates(member, other)));
		HashSet<string> known = [.. candidates.Select(static member => member.Name)];
		foreach (string kept in tweak.KeptAlive) {
			if (!candidates.Any(member => member.Name == bound.CppName && member.Parameters.Any(parameter => parameter.Name == kept))) throw new InvalidOperationException($"A tweak keeps {bound.CppName}'s constructor parameter {kept} alive, which no constructor has.");
		}
		foreach (string named in (tweak.OnlyMembers ?? []).Concat(tweak.IgnoredMembers).Concat(tweak.Ranges.Keys).Concat(tweak.DiscardedResults).Concat(tweak.CheckedIndexes.Keys.Select(static index => index.Member)).Concat(tweak.InternalMembers).Concat(tweak.MemberGuards.Keys).Concat(tweak.OverloadGuards.Select(static guard => guard.Overload.Member)).Concat(tweak.IgnoredOverloads.Select(static ignored => ignored.Member)).Concat(tweak.NullableParameters.Select(static nullable => nullable.Member)).Concat(tweak.NonNullReturns).Concat(tweak.Summaries.Keys).Concat(tweak.Renames.Keys.Where(name => !tweak.PropertyPairs.ContainsKey(name))).Concat(tweak.PropertyPairs.Values.SelectMany(static pair => pair.Setter is null ? [pair.Getter] : new[] { pair.Getter, pair.Setter }))) {
			if (!known.Contains(named)) throw new InvalidOperationException($"A tweak names {bound.CppName}::{named}, which the interface headers do not have.");
		}
		string shortName = bound.CppName;
		List<BoundFunction> functions = [];
		foreach (DoxygenMember member in candidates) {
			bool isConstructor = member.Name == shortName;
			if (tweak.IgnoredMembers.Contains(member.Name) || tweak.IgnoredOverloads.Any(ignored => ignored.Matches(member))) continue;
			bool isInternal = tweak.IsInternal(member, shortName);
			if (bound.CppName.EndsWith("Event", StringComparison.Ordinal) && !member.IsStatic && !isInternal && member.Name.StartsWith("Set", StringComparison.Ordinal) && !tweak.HandlerSetters.Contains(member.Name)) {
				_skipped.Add($"{bound.CppName}::{member.Name}: it fills in an event, which an application only receives");
				continue;
			}
			if (tweak.IsHandwritten && !isInternal) continue;
			if (isConstructor) {
				if (!tweak.HasConstructors || bound.Handle == HandleKind.Event || bound.Source.Members.Any(own => own.IsPureVirtual && !tweak.DirectorMembers.Contains(own.Name))) continue;
				if (member.Parameters.Count == 0 && bound.Handle == HandleKind.Window) continue;
				if (member.Parameters.Count == 1 && CppType.Parse(member.Parameters[0].Type).Name == shortName) continue;
			} else if (tweak.OnlyMembers is not null && !tweak.OnlyMembers.Contains(member.Name) && !isInternal) {
				continue;
			} else if (member.Name == "Create" && bound.Handle == HandleKind.Window) {
				continue;
			}
			if (member.IsDeprecated) {
				Skip(bound, member, "it is deprecated");
				continue;
			}
			if (bound.Handle == HandleKind.Static && (!member.IsStatic || isConstructor)) continue;
			if (BindFunction(bound, member, isConstructor) is BoundFunction function) functions.Add(function);
		}
		functions = [.. functions.DistinctBy(static function => $"{function.Source.Name}({string.Join(",", function.Source.Parameters.Select(static parameter => parameter.Type))})")];
		functions = [.. functions.Where(function => !HasStructOverload(function, functions))];
		NameOverloads(functions);
		if (tweak.IsGlobal) {
			foreach (BoundFunction function in functions.Where(static function => function.ExportName.StartsWith("wx", StringComparison.Ordinal))) function.ExportName = function.ExportName[2..];
		}
		bound.InternalFunctions.AddRange(functions.Where(function => tweak.IsInternal(function.Source, shortName)));
		functions.RemoveAll(bound.InternalFunctions.Contains);
		List<BoundFunction> constructors = [.. functions.Where(static function => function.IsConstructor).DistinctBy(static function => string.Join(",", function.ManagedParameters.Select(static parameter => parameter.Conversion.ManagedType(parameter.Nullable))))];
		constructors.RemoveAll(shorter => constructors.Any(longer => !ReferenceEquals(longer, shorter) && Extends(longer, shorter)));
		if (bound.Tweak.HasOptionalItems) {
			foreach (BoundFunction shorter in constructors.ToArray()) {
				if (constructors.FirstOrDefault(longer => !ReferenceEquals(longer, shorter) && Includes(longer, shorter)) is not BoundFunction longer) continue;
				longer.ManagedParameters = [.. longer.ManagedParameters.Select(parameter => parameter.Default is null && shorter.ManagedParameters.FirstOrDefault(other => other.Name == parameter.Name)?.Default is string value ? parameter with { Default = value } : parameter)];
				constructors.Remove(shorter);
			}
		}
		bound.Constructors.AddRange(constructors);
		PairProperties(bound, [.. functions.Where(static function => !function.IsConstructor)]);
		RemoveRedeclarations(bound);
		BindDirectors(bound);
	}

	private void BindDirectors(BoundClass bound) {
		foreach (string named in bound.Tweak.DirectorsAfterBase.Concat(bound.Tweak.DirectorsBeforeBase)) {
			if (!bound.Tweak.DirectorMembers.Contains(named)) throw new InvalidOperationException($"A tweak calls .NET around {bound.CppName}::{named}, which isn't one of its directors.");
		}
		foreach (string name in bound.Tweak.DirectorMembers) {
			DoxygenMember member = MembersOf(bound.Source, bound.Tweak.InheritsUnboundBases).FirstOrDefault(member => member.Name == name && member.IsVirtual && !member.IsStatic) ?? throw new InvalidOperationException($"A tweak lets C# override {bound.CppName}::{name}, which is not one of its virtual members.");
			BoundFunction? function = BindFunction(bound, member, isConstructor: false);
			bool CanCallBack(Conversion conversion) => conversion is BoolConversion or NumberConversion or NullableIndexConversion or EnumConversion or ItemIdConversion || (bound.Tweak.IsDirectorInternal && conversion is OutConversion { CanCallBack: true } or CallbackOutConversion or CallbackLentConversion or GeometryConversion or CountConversion);
			if (function is null || function.Parameters.Count != member.Parameters.Count || function.Returns.CallbackCType is null || !function.Parameters.All(parameter => CanCallBack(parameter.Conversion))) {
				string problem = function is null ? "a type the generator can't bind" : function.Returns.CallbackCType is null ? $"its return, a {member.Type}" : string.Join(", ", function.Parameters.Where(parameter => !CanCallBack(parameter.Conversion)).Select(static parameter => $"{parameter.CppName}, as {parameter.Conversion.GetType().Name}").DefaultIfEmpty("a parameter it leaves out"));
				throw new InvalidOperationException($"C# cannot override {bound.CppName}::{name} yet: a director cannot convert {problem}.");
			}
			bool afterBase = bound.Tweak.DirectorsAfterBase.Contains(name);
			bool beforeBase = bound.Tweak.DirectorsBeforeBase.Contains(name);
			if (afterBase && function.Returns is not (VoidConversion or BoolConversion)) throw new InvalidOperationException($"{bound.CppName}::{name} can only call .NET after its own member when it returns nothing or a bool.");
			if (beforeBase && function.Returns is not VoidConversion) throw new InvalidOperationException($"{bound.CppName}::{name} can only call .NET before its own member when it returns nothing.");
			function.HasBaseExport = !member.IsPureVirtual && !afterBase && !beforeBase && (!bound.Tweak.IsDirectorInternal || bound.Tweak.InternalDirectorBases.Contains(name));
			function.ExportName = "base_" + name;
			function.ManagedParameters = function.Parameters;
			function.IsDirectorBase = true;
			bound.Directors.Add(function);
		}
	}

	// The interface headers redeclare a virtual in each override, which the base's binding already
	// reaches. A static one stays and hides the base's, since the derived one does something else.
	private static void RemoveRedeclarations(BoundClass bound) {
		HashSet<string> inherited = [];
		HashSet<string> inheritedReturns = [];
		HashSet<string> accessors = new(StringComparer.Ordinal);
		for (BoundClass? ancestor = bound.Base; ancestor is not null; ancestor = ancestor.Base) {
			inherited.UnionWith(ancestor.Properties.Select(static property => property.Name));
			inherited.UnionWith(ancestor.Methods.Select(Signature));
			inheritedReturns.UnionWith(ancestor.Methods.Select(SignatureAndReturn));
			foreach (BoundProperty property in ancestor.Properties.Where(static property => !property.Getter.IsStatic)) {
				accessors.Add(CppSignature(property.Getter));
				if (property.Setter is BoundFunction setter) accessors.Add(CppSignature(setter));
			}
		}
		bound.Properties.RemoveAll(property => !property.Getter.IsStatic && !inherited.Contains(property.Name) && accessors.Contains(CppSignature(property.Getter)));
		bound.Methods.RemoveAll(method => !method.Function.IsStatic && !inherited.Contains(Signature(method)) && accessors.Contains(CppSignature(method.Function)));
		HashSet<string> seen = [];
		bound.Properties.RemoveAll(property => !property.Getter.IsStatic && !bound.Tweak.HidingProperties.Contains(property.Name) && inherited.Contains(property.Name) || !seen.Add(property.Name));
		bound.Methods.RemoveAll(method => !method.Function.IsStatic && inheritedReturns.Contains(SignatureAndReturn(method)) || !seen.Add(Signature(method)));
		for (int index = 0; index < bound.Properties.Count; index++) {
			if (inherited.Contains(bound.Properties[index].Name) || bound.Tweak.HidingProperties.Contains(bound.Properties[index].Name)) bound.Properties[index] = bound.Properties[index] with { Hides = true };
		}
		for (int index = 0; index < bound.Methods.Count; index++) {
			if (inherited.Contains(Signature(bound.Methods[index]))) bound.Methods[index] = bound.Methods[index] with { Hides = true };
		}
		foreach (BoundMethod method in bound.Methods) {
			if (bound.Properties.Any(property => property.Name == method.Name)) throw new InvalidOperationException($"{bound.CppName}::{method.Function.Source.Name} and a property are both called {method.Name}. Rename one with a tweak.");
		}
	}

	private static string CppSignature(BoundFunction function) => $"{function.Source.Name}({string.Join(",", function.Source.Parameters.Select(static parameter => parameter.Type))})";

	private static string SignatureAndReturn(BoundMethod method) => $"{method.Function.Returns.ManagedType(false)} {Signature(method)}";

	private static string Signature(BoundMethod method) => $"{method.Name}({string.Join(",", method.Function.ManagedParameters.Select(static parameter => parameter.Conversion.Suffix))})";

	private BoundFunction? BindFunction(BoundClass owner, DoxygenMember member, bool isConstructor) {
		Conversion returns = VoidConversion.Instance;
		if (!isConstructor) {
			Conversion? mapped = Map(CppType.Parse(member.Type), owner, member.Name, null, isReturn: true);
			if (mapped is null && owner.Tweak.DiscardsUnboundReturns && CppType.Parse(member.Type).Pointers == 1) mapped = VoidConversion.Instance;
			if (mapped is BoolConversion && DiscardsResult(owner, member.Name)) mapped = VoidConversion.Instance;
			if (mapped is null) {
				Skip(owner, member, $"WxKit cannot convert its return type, {member.Type}");
				return null;
			}
			returns = mapped;
		}
		List<BoundParameter> parameters = [];
		List<(int Index, string Argument)> filled = [];
		foreach (DoxygenParameter parameter in member.Parameters) {
			if (isConstructor && parameter.Default is not null && parameter.Type.Replace(" ", string.Empty, StringComparison.Ordinal) == "void**") {
				filled.Add((parameters.Count + filled.Count, "nullptr"));
				continue;
			}
			if (isConstructor && owner.Handle == HandleKind.Window && parameter.Name == "name" && parameter.Default is not null) break;
			Conversion? conversion;
			if (parameter.Default is null && parameter.Type.Replace(" ", string.Empty, StringComparison.Ordinal) is "constint*" or "constint[]" && parameters.Count > 0 && parameters[^1].CppName is "n" or "number" or "count" && parameters[^1].Conversion == NumberConversion.Int) {
				parameters.RemoveAt(parameters.Count - 1);
				conversion = CountedIntsConversion.Instance;
			} else {
				conversion = Map(CppType.Parse(parameter.Type), owner, member.Name, parameter.Name, isReturn: false);
			}
			if (conversion is ColorConversion || conversion == NumberConversion.Int) {
				if (parameters.Count > 0 && parameters[^1] is { CppName: "useSetting", Conversion: BoolConversion }) {
					parameters.RemoveAt(parameters.Count - 1);
					conversion = new UseSettingConversion(conversion);
				}
			}
			if (conversion == NumberConversion.Int && parameter.Default is string orientation && OrientationPattern().IsMatch(orientation)) conversion = new EnumConversion("Orientation", NumberConversion.Int);
			bool nullable = (parameter.Name == "parent" && isConstructor && owner.IsTopLevel) || owner.Tweak.NullableParameters.Contains((member.Name, parameter.Name));
			string? managedDefault = null;
			bool resolved = true;
			if (conversion is not null && parameter.Default is string cppDefault) {
				resolved = TryDefault(cppDefault, conversion, out managedDefault, out bool defaultIsNull);
				nullable |= defaultIsNull;
				if (!resolved && conversion is EnumConversion platformEnum && api.PlatformConstants.Contains(cppDefault)) {
					conversion = new PlatformDefaultConversion(platformEnum, cppDefault);
					managedDefault = "null";
					nullable = true;
					resolved = true;
				}
				if (!resolved && conversion is StringConversion && IdentifierPattern().IsMatch(cppDefault)) {
					conversion = new StringDefaultConversion(cppDefault);
					managedDefault = "null";
					nullable = true;
					resolved = true;
				}
				if (!resolved && conversion is ColorConversion && ColorConstantPattern().IsMatch(cppDefault)) {
					conversion = new ColorDefaultConversion(cppDefault);
					managedDefault = "null";
					nullable = true;
					resolved = true;
				}
			}
			if (conversion is null || !resolved) {
				if (parameter.Default is not null) {
					if (parameter.Type.EndsWith(']') && parameters.Count > 0 && parameters[^1].CppName is "n" or "count") parameters.RemoveAt(parameters.Count - 1);
					break;
				}
				Skip(owner, member, conversion is null ? $"WxKit cannot convert {parameter.Name}, a {parameter.Type}" : $"WxKit cannot write the default of {parameter.Name}, {parameter.Default}");
				return null;
			}
			if (isConstructor && owner.Handle == HandleKind.Window && managedDefault is null && conversion is GeometryConversion) {
				managedDefault = "null";
				nullable = true;
			}
			if (isConstructor && owner.Handle == HandleKind.Window && managedDefault is null && parameter.Name == "style" && conversion is EnumConversion && TryDefault("0", conversion, out string? none, out _)) managedDefault = none;
			if (isConstructor && owner.Tweak.HasOptionalItems && managedDefault is null && conversion is StringArrayConversion) {
				managedDefault = "null";
				nullable = true;
			}
			// wxWidgets abbreviates both a column and a color as col, and only a number is a column.
			string managedName = owner.Tweak.ParameterNames.GetValueOrDefault((member.Name, parameter.Name)) ?? (parameter.Name == "col" && parameter.Type.Contains("wxColour", StringComparison.Ordinal) ? "color" : Naming.Respell(Naming.Respell(Naming.Parameter(parameter.Name), owner.Tweak.MemberWords), owner.Tweak.ParameterWords));
			parameters.Add(new BoundParameter(parameter.Name, managedName, conversion, nullable, managedDefault));
		}
		if (owner.Tweak.Ranges.TryGetValue(member.Name, out (string First, string Second, string Length, bool IsLength) range) && parameters.FindIndex(parameter => parameter.CppName == range.First) is >= 0 and int start && start + 1 < parameters.Count && parameters[start + 1].CppName == range.Second) {
			parameters[start] = new BoundParameter("range", "range", new RangeConversion(parameters[start].Conversion, parameters[start + 1].Conversion, range.Length, range.IsLength), false, null);
			parameters.RemoveAt(start + 1);
		}
		List<int> lists = [.. parameters.Select(static (parameter, index) => (parameter, index)).Where(static pair => pair.parameter.Conversion is OutListConversion && pair.parameter.Default is null).Select(static pair => pair.index)];
		if (!isConstructor && lists is [int position] && returns is VoidConversion or BoolConversion or NumberConversion or CountConversion) {
			returns = ((OutListConversion)parameters[position].Conversion).Kind is NumberListKind kind ? FilledListConversion.Of(kind) : FilledListConversion.Strings;
			parameters.RemoveAt(position);
			filled.Add((position, FilledListConversion.Argument));
		}
		if (parameters.Any(static parameter => parameter.Conversion is OutListConversion)) {
			Skip(owner, member, "WxKit only returns a list the function fills, when it fills one with no default and returns nothing else");
			return null;
		}
		if (!isConstructor && returns is BoolConversion && parameters.FindIndex(static parameter => parameter.Conversion is RectOutConversion) is >= 0 and int rect) {
			returns = FilledRectConversion.Instance;
			parameters.RemoveAt(rect);
			filled.Add((rect, "filled"));
		}
		if (!isConstructor && returns is VoidConversion && parameters.Count == 2 && parameters.All(static parameter => parameter.Conversion == OutConversion.Int) && (parameters[0].CppName, parameters[1].CppName) is ("w", "h") or ("width", "height") or ("xUnit", "yUnit")) {
			bool byReference = member.Parameters[0].Type.Contains('&', StringComparison.Ordinal);
			returns = FilledSizeConversion.Instance;
			filled.Add((0, byReference ? "first" : "&first"));
			filled.Add((1, byReference ? "second" : "&second"));
			parameters.Clear();
		}
		BoundFunction function = new(owner, member, returns, parameters, isConstructor) { FilledArguments = filled };
		function.ManagedParameters = ManagedOrder(parameters, CreatesWindow(member, isConstructor));
		return function;
	}

	// A class that redeclares a member of its base's has to return what the base does.
	private static bool DiscardsResult(BoundClass owner, string member) {
		for (BoundClass? current = owner; current is not null; current = current.Base) {
			if (current.Tweak.DiscardedResults.Contains(member)) return true;
		}
		return false;
	}

	private static bool CreatesWindow(DoxygenMember member, bool isConstructor) => isConstructor || member.Name.StartsWith("Create", StringComparison.Ordinal) || member.Name.StartsWith("New", StringComparison.Ordinal);

	private static List<BoundParameter> ManagedOrder(List<BoundParameter> parameters, bool createsWindow) {
		List<BoundParameter> ordered = [.. parameters];
		int id = createsWindow ? ordered.FindIndex(static parameter => parameter.CppName is "id" or "winid" && parameter.Conversion == NumberConversion.Int) : -1;
		if (id >= 0) {
			BoundParameter moved = ordered[id] with { Default = "StandardId.Any" };
			ordered.RemoveAt(id);
			int position = ordered.FindIndex(id, static parameter => parameter.CppName == "pos");
			ordered.Insert(position >= 0 ? position : id, moved);
		}
		static bool IsItems(BoundParameter parameter) => parameter is { Conversion: StringArrayConversion, Default: "null" };
		return [.. ordered.Where(static parameter => parameter.Default is null), .. ordered.Where(IsItems), .. ordered.Where(static parameter => parameter.Default is not null && !IsItems(parameter))];
	}

	private static bool HasStructOverload(BoundFunction function, List<BoundFunction> functions) {
		List<BoundParameter> outs = [.. function.Parameters.Where(static parameter => parameter.Conversion is OutConversion)];
		if (outs.Count < 2 || function.IsConstructor) return false;
		List<string> rest = [.. function.Parameters.Where(static parameter => parameter.Conversion is not OutConversion).Select(static parameter => parameter.Conversion.ManagedType(parameter.Nullable))];
		return functions.Any(other => other != function && other.Source.Name == function.Source.Name && other.IsStatic == function.IsStatic && !other.Parameters.Any(static parameter => parameter.Conversion is OutConversion) && GivesTheSameAsOne(rest, other));
	}

	private static bool GivesTheSameAsOne(List<string> rest, BoundFunction other) {
		List<string> parameters = [.. other.Parameters.Select(static parameter => parameter.Conversion.ManagedType(parameter.Nullable))];
		if (rest.SequenceEqual(parameters)) return IsGeometry(other.Returns.ManagedType(false));
		if (rest is ["int", "int"] && parameters is ["Point"] && other.Returns.ManagedType(false) == "Point") return true;
		if (parameters.Count == rest.Count + 1 && parameters.Take(rest.Count).SequenceEqual(rest) && other.Parameters.Any(static parameter => parameter.Conversion is RectOutConversion)) return true;
		return parameters.Count == rest.Count + 1 && parameters.Take(rest.Count).SequenceEqual(rest) && IsGeometry(parameters[^1]);
	}

	private static bool IsGeometry(string type) => type.TrimEnd('?') is "Point" or "Size" or "Rect";

	private static void NameOverloads(List<BoundFunction> functions) {
		foreach (IGrouping<string, BoundFunction> group in functions.GroupBy(static function => function.ExportName).Where(static group => group.Count() > 1)) {
			foreach (BoundFunction function in group) {
				string suffix = function.Parameters.Count == 0 ? "Default" : string.Concat(function.Parameters.Select(static parameter => parameter.Conversion.Suffix));
				function.ExportName = $"{function.ExportName}_{suffix}";
			}
		}
	}

	private static void PairProperties(BoundClass bound, List<BoundFunction> functions) {
		ClassTweak tweak = bound.Tweak;
		HashSet<BoundFunction> used = [];
		BoundFunction? Find(string name) => functions.FirstOrDefault(function => function.Source.Name == name && !used.Contains(function));
		foreach ((string propertyName, (string getterName, string? setterName)) in tweak.PropertyPairs) {
			BoundFunction getter = Find(getterName) ?? throw new InvalidOperationException($"The getter {bound.CppName}::{getterName} of property {propertyName} could not be bound.");
			BoundFunction? setter = setterName is null ? null : functions.FirstOrDefault(function => function.Source.Name == setterName && !used.Contains(function) && function.Parameters.Count == 1 && function.Parameters[0].Conversion.Suffix == getter.Returns.Suffix) ?? Find(setterName) ?? throw new InvalidOperationException($"The setter {bound.CppName}::{setterName} of property {propertyName} could not be bound.");
			used.Add(getter);
			if (setter is not null) used.Add(setter);
			bound.Properties.Add(new BoundProperty(Naming.Respell(propertyName, tweak.MemberWords), getter, setter));
		}
		foreach (BoundFunction getter in functions.Where(static function => function.Parameters.Count == 0 && function.Returns is not VoidConversion)) {
			if (used.Contains(getter)) continue;
			string name = getter.Source.Name;
			string? propertyName = name.StartsWith("Get", StringComparison.Ordinal) && name.Length > 3 ? name[3..]
				: getter.Returns is BoolConversion && IsPredicate(name) ? name
				: null;
			if (propertyName is null) continue;
			BoundFunction? setter = functions.FirstOrDefault(function => !used.Contains(function) && function.IsStatic == getter.IsStatic && function.Source.Name == "Set" + (name.StartsWith("Get", StringComparison.Ordinal) ? propertyName : name[2..]) && function.Parameters.Count == 1 && function.Parameters[0].Conversion.Suffix == getter.Returns.Suffix);
			used.Add(getter);
			if (setter is not null) used.Add(setter);
			bound.Properties.Add(new BoundProperty(tweak.Renames.GetValueOrDefault(name) ?? Naming.Respell(Naming.Member(propertyName), tweak.MemberWords), getter, setter));
		}
		foreach (BoundFunction function in functions.Where(function => !used.Contains(function))) {
			bound.Methods.Add(new BoundMethod(tweak.Renames.GetValueOrDefault(function.Source.Name) ?? Naming.Respell(Naming.Member(function.Source.Name), tweak.MemberWords), function));
		}
	}

	private static bool IsPredicate(string name) => name.Length > 2 && (name.StartsWith("Is", StringComparison.Ordinal) || name.StartsWith("Has", StringComparison.Ordinal) || name.StartsWith("Can", StringComparison.Ordinal)) && char.IsUpper(name[name.StartsWith("Is", StringComparison.Ordinal) ? 2 : 3]);

	private static bool RepeatsWithCoordinates(DoxygenMember member, DoxygenMember other) {
		bool point = HasPair(member, "x", "y") || HasPair(member, "x1", "y1");
		bool size = HasPair(member, "width", "height") || HasPair(member, "w", "h");
		if (!point && !size) return false;
		HashSet<string> types = [.. other.Parameters.Select(static parameter => CppType.Parse(parameter.Type).Name)];
		if (point && size) return types.Contains("wxRect") || (types.Contains("wxPoint") && types.Contains("wxSize"));
		return types.Contains(point ? "wxPoint" : "wxSize");
	}

	private static bool HasPair(DoxygenMember member, string first, string second) {
		for (int index = 0; index + 1 < member.Parameters.Count; index++) {
			if (member.Parameters[index].Name != first || member.Parameters[index + 1].Name != second) continue;
			if (CppType.Parse(member.Parameters[index].Type).Name is "int" or "wxCoord" && CppType.Parse(member.Parameters[index + 1].Type).Name is "int" or "wxCoord") return true;
		}
		return false;
	}

	private static bool Includes(BoundFunction longer, BoundFunction shorter) {
		IReadOnlyList<BoundParameter> all = longer.ManagedParameters;
		if (all.Count <= shorter.ManagedParameters.Count) return false;
		int next = 0;
		foreach (BoundParameter parameter in shorter.ManagedParameters) {
			while (next < all.Count && (all[next].Name != parameter.Name || all[next].Conversion.ManagedType(all[next].Nullable) != parameter.Conversion.ManagedType(parameter.Nullable))) {
				if (all[next].Default is null) return false;
				next++;
			}
			if (next == all.Count) return false;
			next++;
		}
		return all.Skip(next).All(static parameter => parameter.Default is not null);
	}

	private static bool Extends(BoundFunction longer, BoundFunction shorter) {
		IReadOnlyList<BoundParameter> start = shorter.ManagedParameters;
		IReadOnlyList<BoundParameter> all = longer.ManagedParameters;
		if (all.Count <= start.Count) return false;
		for (int index = 0; index < start.Count; index++) {
			if (all[index].Conversion.ManagedType(all[index].Nullable) != start[index].Conversion.ManagedType(start[index].Nullable)) return false;
		}
		return all.Skip(start.Count).All(static parameter => parameter.Default is not null);
	}

	[GeneratedRegex(@"^wx(HORIZONTAL|VERTICAL|BOTH)$")]
	private static partial Regex OrientationPattern();

	[GeneratedRegex(@"^wx\w+$")]
	private static partial Regex IdentifierPattern();

	[GeneratedRegex(@"^\*wx[A-Z]+$")]
	private static partial Regex ColorConstantPattern();
}
