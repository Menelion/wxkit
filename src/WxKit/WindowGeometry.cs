using System.Diagnostics.CodeAnalysis;
using System.Text;
using WxKit.Interop;

namespace WxKit;

/// <summary>
/// Where a top-level window was and how big, and whether it was maximized or minimized, as
/// <see cref="TopLevelWindow.SaveGeometry"/> gives it, to keep with the application's settings and
/// give back to <see cref="TopLevelWindow.RestoreGeometry"/> as it next starts, so the window
/// opens as the user left it. Keep it as its <see cref="ToString"/>, such as
/// "x=120&amp;y=80&amp;w=800&amp;h=600&amp;Maximized=0", and read it back with
/// <see cref="Parse(string)"/>. What it holds is wxWidgets' and differs between platforms: on
/// Windows, the window's size when it is not maximized too, and on Linux, the size of its frame.
/// </summary>
public sealed class WindowGeometry : IEquatable<WindowGeometry>, IParsable<WindowGeometry> {
	private readonly SortedDictionary<string, string> _values;

	private WindowGeometry(SortedDictionary<string, string> values) => _values = values;

	/// <summary>Each value wxWidgets saved, by its name, such as "w" for the width.</summary>
	public IReadOnlyDictionary<string, string> Values => _values;

	/// <summary>The geometry as text, which <see cref="Parse(string)"/> reads back: each name and value, escaped, as a URL's query has them.</summary>
	public override string ToString() => string.Join('&', _values.Select(static pair => $"{Uri.EscapeDataString(pair.Key)}={Uri.EscapeDataString(pair.Value)}"));

	/// <summary>Reads geometry from its <see cref="ToString"/>.</summary>
	/// <exception cref="FormatException"><paramref name="text"/> isn't geometry.</exception>
	public static WindowGeometry Parse(string text) => TryParse(text, out WindowGeometry? geometry) ? geometry : throw new FormatException("The text is not a window's geometry.");

	/// <summary>Reads geometry from its <see cref="ToString"/>, or gives false when it isn't, such as when the settings it was kept in were damaged.</summary>
	public static bool TryParse([NotNullWhen(true)] string? text, [MaybeNullWhen(false)] out WindowGeometry geometry) {
		geometry = null;
		if (string.IsNullOrEmpty(text)) return false;
		SortedDictionary<string, string> values = new(StringComparer.Ordinal);
		foreach (string part in text.Split('&')) {
			int equals = part.IndexOf('=');
			if (equals <= 0) return false;
			string name = Uri.UnescapeDataString(part[..equals]);
			string value = Uri.UnescapeDataString(part[(equals + 1)..]);
			if (name.Contains('=') || name.Contains('\n') || value.Contains('\n') || !values.TryAdd(name, value)) return false;
		}
		geometry = new WindowGeometry(values);
		return true;
	}

	static WindowGeometry IParsable<WindowGeometry>.Parse(string text, IFormatProvider? provider) => Parse(text);

	static bool IParsable<WindowGeometry>.TryParse([NotNullWhen(true)] string? text, IFormatProvider? provider, [MaybeNullWhen(false)] out WindowGeometry result) => TryParse(text, out result);

	/// <summary>Whether <paramref name="other"/> holds the same values.</summary>
	public bool Equals(WindowGeometry? other) => other is not null && _values.Count == other._values.Count && _values.All(pair => other._values.TryGetValue(pair.Key, out string? value) && value == pair.Value);

	/// <inheritdoc/>
	public override bool Equals(object? obj) => Equals(obj as WindowGeometry);

	/// <inheritdoc/>
	public override int GetHashCode() {
		HashCode hash = new();
		foreach ((string name, string value) in _values) {
			hash.Add(name);
			hash.Add(value);
		}
		return hash.ToHashCode();
	}

	// The shim's form: "name=value" lines.
	internal static WindowGeometry FromLines(string lines) {
		SortedDictionary<string, string> values = new(StringComparer.Ordinal);
		foreach (string line in lines.Split('\n', StringSplitOptions.RemoveEmptyEntries)) {
			int equals = line.IndexOf('=');
			if (equals > 0) values[line[..equals]] = line[(equals + 1)..];
		}
		return new WindowGeometry(values);
	}

	internal string ToLines() {
		StringBuilder lines = new();
		foreach ((string name, string value) in _values) lines.Append(name).Append('=').Append(value).Append('\n');
		return lines.ToString();
	}
}

public unsafe partial class TopLevelWindow {
	/// <summary>
	/// Where the window is and how big, and whether it is maximized or minimized, to keep with the
	/// application's settings as it closes, or null when wxWidgets couldn't tell. Wraps SaveGeometry.
	/// </summary>
	/// <example>
	/// <code>
	/// frame.Closing += (_, e) =&gt; {
	///     settings.Geometry = frame.SaveGeometry()?.ToString();
	///     e.Skip();
	/// };
	/// </code>
	/// </example>
	public WindowGeometry? SaveGeometry() {
		WxkString* lines = WxKitNative.TopLevelWindowSaveGeometry(Native);
		return lines is null ? null : WindowGeometry.FromLines(NativeString.Take(lines));
	}

	/// <summary>
	/// Puts the window where <see cref="SaveGeometry"/> said it was, as big, and maximized or
	/// minimized as it was, but on a display that is still there, which wxWidgets sees to. Call it
	/// before showing the window, so it doesn't show first where it was made. Gives false when
	/// none of it could be applied. Wraps RestoreToGeometry.
	/// </summary>
	/// <example>
	/// <code>
	/// if (WindowGeometry.TryParse(settings.Geometry, out WindowGeometry? geometry)) frame.RestoreGeometry(geometry);
	/// frame.Show();
	/// </code>
	/// </example>
	public bool RestoreGeometry(WindowGeometry geometry) {
		ArgumentNullException.ThrowIfNull(geometry);
		WxkWindow* native = Native;
		string lines = geometry.ToLines();
		fixed (char* text = lines) return WxKitNative.TopLevelWindowRestoreGeometry(native, text, NativeString.Length(lines)) != 0;
	}
}
