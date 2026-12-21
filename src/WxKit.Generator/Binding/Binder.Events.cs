using System.Globalization;
using System.Text.RegularExpressions;
using WxKit.Generator.Doxygen;

namespace WxKit.Generator.Binding;

internal sealed partial class Binder {
	private void BindEvents(BoundClass bound) {
		ClassTweak tweak = bound.Tweak;
		List<DoxygenEvent> events = [.. bound.Source.Events, .. tweak.AddedEvents.Select(added => new DoxygenEvent(added.Macro, added.Constant, added.EventClass, added.Description.Length > 0 ? added.Description : EventClassDescription(added.EventClass, added.Macro)))];
		HashSet<string> macros = [.. events.Select(static found => found.Macro)];
		foreach (string named in tweak.EventNames.Keys.Concat(tweak.IgnoredEvents)) {
			if (!macros.Contains(named)) throw new InvalidOperationException($"A tweak names the event {named} of {bound.CppName}, which its event table does not list.");
		}
		foreach (DoxygenEvent found in events.Where(found => !tweak.IgnoredEvents.Contains(found.Macro))) {
			if (found.Macro.EndsWith("_RANGE", StringComparison.Ordinal) || found.Macro.StartsWith("EVT_COMMAND_SCROLL", StringComparison.Ordinal)) {
				_skipped.Add($"{bound.CppName} event {found.Macro}: another macro binds the same event type");
				continue;
			}
			if (!tweak.EventNames.TryGetValue(found.Macro, out string? name)) {
				if (tweak.OnlyMembers is not null) continue;
				name = Naming.Event(found.Macro);
			}
			string constant = found.EventType ?? "wx" + found.Macro;
			if (!MacroPattern().IsMatch(found.Macro) || !api.EventTypes.ContainsKey(constant)) {
				_skipped.Add($"{bound.CppName} event {found.Macro}: it is not one event type the headers declare");
				continue;
			}
			BoundEventType type = EventTypeFor(constant, found.EventClass ?? "wxEvent");
			if (!bound.Handle.IsEvtHandler || HasEvent(bound.Base, name)) continue;
			if (HasMember(bound, name) || name == bound.Name) {
				_skipped.Add($"{bound.CppName} event {found.Macro}: named {name}Event, since {name} is taken");
				name += "Event";
			}
			if (bound.Events.Any(existing => existing.Name == name)) continue;
			bound.Events.Add(new BoundEvent(name, type, CancelWords(found.Description)));
		}
	}

	// NotifyEventArgs.Cancel stands for Veto and Allow.
	private static string CancelWords(string description) => description
		.Replace("This can be prevented by calling Veto()", "Setting Cancel to true prevents it", StringComparison.Ordinal)
		.Replace("using wxNotifyEvent::Veto()", "by setting Cancel to true", StringComparison.Ordinal)
		.Replace("explicitly call wxTreeEvent::Allow()", "set Cancel to false", StringComparison.Ordinal)
		.Replace("Call wxNotifyEvent::Allow()", "Set Cancel to false", StringComparison.Ordinal)
		.Replace("vetoed", "canceled", StringComparison.Ordinal);

	private string EventClassDescription(string eventClass, string macro) =>
		api.Classes.GetValueOrDefault(eventClass)?.Events.FirstOrDefault(found => found.Macro == macro)?.Description ?? string.Empty;

	private static bool HasEvent(BoundClass? bound, string name) {
		for (BoundClass? current = bound; current is not null; current = current.Base) {
			if (current.Events.Any(boundEvent => boundEvent.Name == name)) return true;
		}
		return false;
	}

	private static bool HasMember(BoundClass bound, string name) {
		for (BoundClass? current = bound; current is not null; current = current.Base) {
			if (current.Properties.Any(property => property.Name == name) || current.Methods.Any(method => method.Name == name)) return true;
		}
		return false;
	}

	private BoundEventType EventTypeFor(string constant, string eventClass) {
		if (_eventTypes.TryGetValue(constant, out BoundEventType? existing)) return existing;
		if (tweaks.ExtraEventTypes.TryGetValue(constant, out string? given)) eventClass = given;
		BoundClass wrapper = Ancestors(eventClass).Select(name => _classes.GetValueOrDefault(name)).FirstOrDefault(static candidate => candidate?.Handle == HandleKind.Event)
			?? throw new InvalidOperationException($"No bound event class can carry {constant}, a {eventClass}.");
		BoundEventType type = new(constant, Naming.EventType(constant), wrapper, api.EventTypes.GetValueOrDefault(constant), tweaks.EventTypeGuards.GetValueOrDefault(constant));
		_eventTypes[constant] = type;
		return type;
	}

	private static readonly HashSet<string> UnprefixedEventClasses = new(StringComparer.Ordinal) { "wxWindow", "wxTopLevelWindow" };

	private void NameEventTypes() {
		List<(BoundEventType Type, string CppClass, string Event)> bindings = [];
		foreach (BoundClass bound in _classes.Values) {
			foreach (BoundEvent boundEvent in bound.Events) bindings.Add((boundEvent.Type, bound.CppName, boundEvent.Name));
		}
		foreach ((string constant, string cppClass, string name) in tweaks.HandwrittenEvents) {
			if (!_eventTypes.TryGetValue(constant, out BoundEventType? type)) throw new InvalidOperationException($"A tweak says {cppClass} raises {name} for {constant}, which is not bound.");
			bindings.Add((type, cppClass, name));
		}
		foreach (IGrouping<BoundEventType, (BoundEventType Type, string CppClass, string Event)> group in bindings.GroupBy(static binding => binding.Type)) {
			List<(BoundEventType Type, string CppClass, string Event)> senders = [.. group.Where(binding => !group.Any(other => other.CppClass != binding.CppClass && Ancestors(binding.CppClass).Contains(other.CppClass)))];
			(_, string cppClass, string name) = senders.OrderBy(static binding => binding.CppClass, StringComparer.Ordinal).First();
			if (senders.Select(static binding => binding.Event).Distinct().Count() > 1) throw new InvalidOperationException($"{group.Key.Constant} is bound as {string.Join(" and ", senders.Select(static binding => binding.Event).Distinct())}, so no one name fits its event type.");
			bool prefixed = senders.Count == 1 && !UnprefixedEventClasses.Contains(cppClass);
			group.Key.Name = prefixed ? (_classes.GetValueOrDefault(cppClass)?.Name ?? Naming.Type(cppClass)) + name : name;
		}
		foreach (IGrouping<string, BoundEventType> clash in _eventTypes.Values.GroupBy(static type => type.Name).Where(static group => group.Count() > 1)) {
			throw new InvalidOperationException($"The event types {string.Join(", ", clash.Select(static type => type.Constant))} are all named {clash.Key}.");
		}
	}

	[GeneratedRegex(@"^EVT_[A-Z0-9_]+$")]
	private static partial Regex MacroPattern();
}
