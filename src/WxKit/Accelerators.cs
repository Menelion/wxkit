using WxKit.Interop;

namespace WxKit;

/// <summary>
/// A keyboard shortcut that sends a menu event, as a menu item's shortcut does, but with no menu item
/// to show it. Give a window its shortcuts with <see cref="Window.Accelerators"/>, and handle the
/// event with <see cref="EventType.MenuItemClick"/> and the shortcut's <see cref="Id"/>. Wraps
/// wxAcceleratorEntry.
/// </summary>
/// <remarks>
/// <see cref="KeyModifiers.Control"/> is the Command key on macOS, as it is in a menu item's shortcut.
/// <see cref="KeyModifiers.RawControl"/> is the Control key there, and Control elsewhere.
/// </remarks>
public readonly unsafe record struct Accelerator {
	private const KeyModifiers Allowed = KeyModifiers.Alt | KeyModifiers.Control | KeyModifiers.Shift | KeyModifiers.RawControl;

	/// <summary>A shortcut that sends <paramref name="id"/> when the key is pressed with the modifiers held, such as <see cref="KeyCode.F5"/> or <c>(KeyCode)'O'</c>.</summary>
	/// <exception cref="ArgumentOutOfRangeException">The modifiers include one other than Alt, Control, Shift and RawControl, or the key is <see cref="KeyCode.None"/>.</exception>
	public Accelerator(KeyModifiers modifiers, KeyCode key, int id) {
		if ((modifiers & ~Allowed) != 0) throw new ArgumentOutOfRangeException(nameof(modifiers), modifiers, "A shortcut can only hold Alt, Control, Shift and RawControl.");
		if (key == KeyCode.None) throw new ArgumentOutOfRangeException(nameof(key), key, "A shortcut needs a key.");
		Modifiers = modifiers;
		Key = key;
		Id = id;
	}

	/// <summary>A shortcut that sends <paramref name="id"/> when the character's key is pressed with the modifiers held. A letter is the same in either case, as Ctrl+O is Ctrl+o.</summary>
	/// <exception cref="ArgumentOutOfRangeException">The modifiers include one other than Alt, Control, Shift and RawControl, or the character is a control character.</exception>
	public Accelerator(KeyModifiers modifiers, char key, int id) : this(modifiers, KeyOf(key), id) {
	}

	/// <summary>The modifier keys held with <see cref="Key"/>.</summary>
	public KeyModifiers Modifiers { get; }

	/// <summary>The key, which for a letter is the code of its capital, as in <c>(KeyCode)'O'</c>.</summary>
	public KeyCode Key { get; }

	/// <summary>The command id of the menu event the shortcut sends.</summary>
	public int Id { get; }

	/// <summary>Reads a shortcut written as a menu item's is after its tab, such as "Ctrl+Shift+O", "Alt+F4" or "F5", in English or the application's language.</summary>
	/// <exception cref="FormatException">The text isn't a shortcut.</exception>
	public static Accelerator Parse(string shortcut, int id) =>
		TryParse(shortcut, id, out Accelerator accelerator) ? accelerator : throw new FormatException($"\"{shortcut}\" isn't a keyboard shortcut.");

	/// <summary>Reads a shortcut written as a menu item's is after its tab, such as "Ctrl+Shift+O", giving false when the text isn't one.</summary>
	public static bool TryParse(string shortcut, int id, out Accelerator accelerator) {
		ArgumentNullException.ThrowIfNull(shortcut);
		Application.VerifyAccessOrNotRunning();
		int modifiers;
		int key;
		byte parsed;
		fixed (char* text = shortcut) parsed = WxKitNative.AcceleratorParse(text, NativeString.Length(shortcut), &modifiers, &key);
		accelerator = parsed != 0 && key != 0 ? new Accelerator((KeyModifiers)modifiers, (KeyCode)key, id) : default;
		return parsed != 0 && key != 0;
	}

	/// <summary>The shortcut as a menu shows it, such as "Ctrl+Shift+O", in the application's language.</summary>
	public override string ToString() => NativeString.Take(WxKitNative.AcceleratorToString((int)Modifiers, (int)Key));

	private static KeyCode KeyOf(char key) {
		if (char.IsControl(key)) throw new ArgumentOutOfRangeException(nameof(key), key, "A shortcut's character cannot be a control character.");
		return (KeyCode)char.ToUpperInvariant(key);
	}
}

public unsafe partial class Window {
	private Accelerator[] _accelerators = [];

	/// <summary>
	/// The keyboard shortcuts that work while the focus is in this window or one of its children,
	/// with no menu item for them, each sending a menu event with its id. Setting it replaces the
	/// shortcuts set before, and an empty list removes them. Wraps SetAcceleratorTable.
	/// </summary>
	/// <remarks>
	/// Set them on a frame or dialog to have them work wherever its focus is. A menu item's own
	/// shortcut, after a tab in its text, needs none of this.
	/// </remarks>
	public IReadOnlyList<Accelerator> Accelerators {
		get {
			_ = Native;
			return _accelerators;
		}
		set {
			ArgumentNullException.ThrowIfNull(value);
			WxkWindow* native = Native;
			Accelerator[] given = [.. value];
			int[] entries = new int[given.Length * 3];
			for (int index = 0; index < given.Length; index++) {
				if (given[index].Key == KeyCode.None) throw new ArgumentException("A shortcut needs a key, which the default Accelerator has none of.", nameof(value));
				entries[index * 3] = (int)given[index].Modifiers;
				entries[index * 3 + 1] = (int)given[index].Key;
				entries[index * 3 + 2] = given[index].Id;
			}
			fixed (int* pointer = entries) WxKitNative.WindowSetAccelerators(native, pointer, (nuint)given.Length);
			_accelerators = given;
		}
	}
}
