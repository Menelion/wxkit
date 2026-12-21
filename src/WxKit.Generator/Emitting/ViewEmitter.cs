using WxKit.Generator.Binding;

namespace WxKit.Generator.Emitting;

/// <summary>Writes the classes a view tweak groups an indexed class's methods into, which call the class's own, made internal.</summary>
internal static class ViewEmitter {
	public static string View(BoundClass bound, ViewTweak view) {
		ILookup<string, (string Verb, BoundMethod Method)> members = bound.Methods.Select(method => (Match: view.Match(method), Method: method)).Where(static pair => pair.Match is not null).ToLookup(static pair => pair.Match!.Value.Name, static pair => (pair.Match!.Value.Verb, pair.Method));
		if (members.Count == 0) throw new InvalidOperationException($"No method of {bound.CppName} matches the view {view.Property}.");
		CodeWriter writer = ManagedEmitter.Start();
		ManagedEmitter.Summary(writer, $"{view.About}, which <see cref=\"{bound.Name}.{view.Property}\"/> gives.", escape: false);
		writer.Open($"public sealed partial class {view.Type}");
		writer.Line($"private readonly {bound.Name} _control;").Line();
		writer.Open($"internal {view.Type}({bound.Name} control, int index)").Line("_control = control;").Line("Index = index;").Close().Line();
		ManagedEmitter.Summary(writer, "Its number.");
		writer.Line("public int Index { get; }");
		foreach (IGrouping<string, (string Verb, BoundMethod Method)> member in members.OrderBy(static member => member.Key, StringComparer.Ordinal)) {
			BoundMethod? getter = member.FirstOrDefault(static pair => pair.Verb == "Get").Method;
			BoundMethod? setter = member.FirstOrDefault(static pair => pair.Verb == "Set").Method;
			writer.Line();
			string wraps = $"Wraps {string.Join(" and ", new[] { getter, setter }.OfType<BoundMethod>().Select(static method => method.Function.Source.Name))}.";
			ManagedEmitter.Summary(writer, ManagedEmitter.Sentence(ManagedEmitter.Brief(bound, (getter ?? setter)!.Function)) + wraps);
			if (getter is null) {
				IEnumerable<BoundParameter> rest = setter!.Function.ManagedParameters.Skip(1);
				writer.Line($"public void Set{member.Key}({ManagedEmitter.ParameterList(rest, withDefaults: true)}) => _control.{setter.Name}({string.Join(", ", rest.Select(static parameter => parameter.Name).Prepend("Index"))});");
				continue;
			}
			string type = getter.Function.Returns.ManagedReturnType(nullable: getter.Function.ReturnsNullable);
			if (setter is null) {
				writer.Line($"public {type} {member.Key} => _control.{getter.Name}(Index);");
				continue;
			}
			BoundParameter value = setter.Function.ManagedParameters[1];
			if (type.EndsWith('?') && !value.Conversion.ManagedType(value.Nullable).EndsWith('?')) writer.Line("[System.Diagnostics.CodeAnalysis.DisallowNull]");
			writer.Open($"public {type} {member.Key}").Line($"get => _control.{getter.Name}(Index);").Line($"set => _control.{setter.Name}(Index, value);").Close();
		}
		return writer.Close().ToString();
	}
}
