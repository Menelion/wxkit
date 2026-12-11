using System.Text;
using WxKit.Interop;

namespace WxKit;

/// <summary>An item of a <see cref="JumpList"/>: a <see cref="JumpListTask"/>, a <see cref="JumpListFile"/>, or <see cref="Separator"/>.</summary>
public abstract record JumpListItem {
	private protected JumpListItem() {
	}

	/// <summary>A line between the items before it and those after, in the tasks.</summary>
	public static JumpListItem Separator { get; } = new JumpListSeparator();

	private sealed record JumpListSeparator : JumpListItem;
}

/// <summary>
/// A command of a <see cref="JumpList"/>, which starts the application, or another program, with
/// arguments, such as "New window" starting it with <c>--new-window</c>. The application is already
/// running when the user picks one, so it hands the arguments to the running instance, as
/// <see cref="SingleInstanceChecker"/> does.
/// </summary>
/// <param name="Title">What the jump list shows.</param>
/// <param name="Arguments">The command line the program starts with, which may be empty.</param>
public sealed record JumpListTask(string Title, string Arguments = "") : JumpListItem {
	/// <summary>The program the task starts, which is the application's own executable unless set.</summary>
	public string? ProgramPath { get; init; }

	/// <summary>The tooltip of the task.</summary>
	public string? Description { get; init; }

	/// <summary>The file the task's icon is in, such as the application's executable, or null for the program's own.</summary>
	public string? IconPath { get; init; }

	/// <summary>Which icon of <see cref="IconPath"/> is the task's, from 0.</summary>
	public int IconIndex { get; init; }
}

/// <summary>
/// A file in a category of a <see cref="JumpList"/>, which opens with the application. Windows only
/// shows a file of a type the application is registered to open, such as by its installer.
/// </summary>
/// <param name="Path">The file's full path.</param>
public sealed record JumpListFile(string Path) : JumpListItem;

/// <summary>A category of a <see cref="JumpList"/>, with a title of its own, such as "Pinned projects".</summary>
/// <param name="Title">What the jump list shows above the category's items.</param>
/// <param name="Items">The category's items, usually files.</param>
public sealed record JumpListCategory(string Title, IReadOnlyList<JumpListItem> Items);

/// <summary>
/// The jump list of the application's taskbar button on Windows, the menu its right-click shows:
/// its tasks, categories of its own, and Windows' recent and frequent files. <see cref="Apply"/>
/// replaces the jump list with this one, which Windows keeps after the application closes, so
/// apply it when what it shows changes. Nothing elsewhere than Windows has one. Wraps
/// wxTaskBarJumpList.
/// </summary>
/// <example>
/// <code>
/// JumpList list = new() { ShowRecent = true };
/// list.Tasks.Add(new JumpListTask("New window", "--new-window"));
/// list.Apply();
/// // and as the application opens each file:
/// JumpList.AddToRecent(path);
/// </code>
/// </example>
public sealed unsafe class JumpList {
	/// <summary>Whether the platform has jump lists, which only Windows does.</summary>
	public static bool IsSupported => OperatingSystem.IsWindows();

	/// <summary>The tasks, at the bottom of the jump list, which may include <see cref="JumpListItem.Separator"/>.</summary>
	public IList<JumpListItem> Tasks { get; } = [];

	/// <summary>The categories of the application's own, above the tasks.</summary>
	public IList<JumpListCategory> Categories { get; } = [];

	/// <summary>Whether the jump list shows Windows' Recent category, of the files <see cref="AddToRecent"/> added, the newest first.</summary>
	public bool ShowRecent { get; set; }

	/// <summary>Whether the jump list shows Windows' Frequent category, of the files <see cref="AddToRecent"/> added most.</summary>
	public bool ShowFrequent { get; set; }

	/// <summary>
	/// Tells Windows that the application opened a file, which then is in the Recent and Frequent
	/// categories, and the Start menu's recent files, if the application is registered to open its
	/// type. Does nothing elsewhere than Windows.
	/// </summary>
	public static void AddToRecent(string path) {
		ArgumentException.ThrowIfNullOrEmpty(path);
		Application.VerifyAccess();
		fixed (char* text = path) WxKitNative.JumpListAddToRecent(text, NativeString.Length(path));
	}

	/// <summary>Takes everything the application put in its jump list away. Returns false elsewhere than Windows.</summary>
	public static bool Clear() => new JumpList().Apply();

	/// <summary>
	/// Replaces the application's jump list with this one. Returns false elsewhere than Windows.
	/// Call it on the GUI thread.
	/// </summary>
	public bool Apply() {
		Application.VerifyAccess();
		StringBuilder text = new();
		List<WxkJumpListItem> items = [];
		foreach (JumpListItem item in Tasks) items.Add(Native(item, -1, text));
		int[] titles = new int[Categories.Count * 2];
		for (int index = 0; index < Categories.Count; index++) {
			JumpListCategory category = Categories[index] ?? throw new ArgumentException("A category is null.", nameof(Categories));
			(titles[index * 2], titles[index * 2 + 1]) = Add(text, category.Title);
			foreach (JumpListItem item in category.Items) items.Add(Native(item, index, text));
		}
		string all = text.ToString();
		WxkJumpListItem[] array = [.. items];
		uint flags = (ShowRecent ? 1u : 0) | (ShowFrequent ? 2u : 0);
		fixed (char* chars = all)
		fixed (WxkJumpListItem* native = array)
		fixed (int* categoryTitles = titles) {
			return WxKitNative.JumpListSet(chars, native, (nuint)array.Length, categoryTitles, (nuint)Categories.Count, flags) != 0;
		}
	}

	private static WxkJumpListItem Native(JumpListItem item, int category, StringBuilder text) {
		WxkJumpListItem native = new() { Category = category };
		switch (item) {
			case JumpListTask task:
				native.Type = 0;
				(native.Title, native.TitleLength) = Add(text, task.Title);
				(native.Path, native.PathLength) = Add(text, task.ProgramPath ?? Environment.ProcessPath ?? "");
				(native.Arguments, native.ArgumentsLength) = Add(text, task.Arguments);
				(native.Tooltip, native.TooltipLength) = Add(text, task.Description);
				(native.IconPath, native.IconPathLength) = Add(text, task.IconPath);
				native.IconIndex = task.IconIndex;
				break;
			case JumpListFile file:
				native.Type = 2;
				(native.Path, native.PathLength) = Add(text, file.Path);
				break;
			case null:
				throw new ArgumentException("An item is null.", nameof(item));
			default:
				native.Type = 1;
				break;
		}
		return native;
	}

	private static (int Offset, int Length) Add(StringBuilder text, string? value) {
		if (string.IsNullOrEmpty(value)) return (0, 0);
		int offset = text.Length;
		text.Append(value);
		return (offset, value.Length);
	}
}
