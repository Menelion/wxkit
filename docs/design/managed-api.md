# Managed API

This document describes the C# API that applications use: how wxWidgets names map to .NET names, who owns which objects, how events and threads work, and how the application starts. [Getting started](../getting-started.md) walks through a first application, and `tests/WxKit.Tests/PublicApi.txt` lists the whole public API.

## Naming

WxKit uses the wxWidgets names, adjusted to .NET conventions. [Generator](generator.md#rules-for-names-and-events) lists the exact rules.

- Types drop the `wx` prefix, so `wxFrame` becomes `Frame`. Methods keep their names, which wxWidgets already writes in Pascal case.
- Names use .NET's American spellings, not wxWidgets's British ones: `wxColour` becomes `Color`, `Centre` becomes `Center`, and `wxEVT_COLOUR_CHANGED` becomes `ColorChanged`. Each type's documentation comment names its wxWidgets class.
- A getter and setter pair becomes a property, so `GetLabel` and `SetLabel` become `Label`, and `IsEnabled` and `Enable` become `IsEnabled`, with a setter.
- Style flags become a `[Flags]` enum for each class, such as `ButtonStyle`, with the styles wxWidgets documents for that class and the ones every window takes, such as the borders. A class without styles of its own takes its nearest base's, which for most is `WindowStyle`. A window's `Style` property gives its styles as its class's enum.
- A style that is 0, such as wxTE_LEFT, has no member, since `None` says it and `HasFlag` would find it in every value. Other flags enums keep a zero member that names the choice a parameter defaults to, such as `Alignment.Left`, `SizeFlags.UseExisting`, and `NavigationFlags.Backward`, because `alignment = Alignment.Left` says more than `None` would. Test for those with `==` on the bits in question, not `HasFlag`.
- `UpdateUIEventArgs.IsChecked`, whether the item is to be checked, hides `CommandEventArgs.IsChecked`, whether a command checked something, which says nothing of an update, and its `Text`, the item's text, hides the command's `Text` the same way. A handler sets `IsChecked`, `IsEnabled`, `IsShown`, and `Text`.
- Other constants become enums. Standard ids, such as `wxID_OK`, are `int` constants on the static class `StandardId`, such as `StandardId.Ok`, because an application's own ids are plain numbers beside them.
- Parameters keep their wxWidgets names in camel case, so named arguments read naturally.
- A static member stays static, such as `Window.FindFocus()`, and a class with only static members, such as `SystemSettings`, is a static class.

Type names that collide with common .NET types, such as `Timer`, `Font`, `Image`, and `Menu`, are kept, and the `WxKit` namespace separates them. Implicit usings import `System.Threading`, which makes a bare `Timer` ambiguous, so when a C# project has implicit usings on, WxKit's MSBuild targets add `global using Timer = WxKit.Timer;`. Set the `WxKitTimerAlias` property to `false` to leave the alias out.

## Construction and value types

WxKit only exposes wxWidgets's one-step creation, where the constructor creates the native window. A class that needs to change what wxWidgets does overrides its virtual members instead. Constructors take optional parameters with the same defaults as wxWidgets. The position and size are `Point?` and `Size?`, where null is `wxDefaultPosition` and `wxDefaultSize`, and the id defaults to `StandardId.Any`, which most code keeps, since events are bound to objects rather than ids.

`Point`, `Size`, `Rect`, and `Color` are `readonly record struct` types laid out like their shim structs, so they cross the boundary without conversion. `SizerFlags` is a `readonly struct` whose methods return a changed copy, as in `new SizerFlags(1).Expand().Border()`, and it becomes a `wxSizerFlags` when an item is added.

A `wxDateTime` is a `DateOnly?` where a control or an event takes or gives a date, a `TimeOnly` where it takes or gives a time, and a `DateTime` in local time as a data view's value. A null date is `wxInvalidDateTime`. In a data view, a UTC time goes in as the local time it is, and it keeps milliseconds but not finer ticks. A list of positions or items, such as selections, comes back as an array, such as `int[]` or `TreeItemId[]`, and goes in as any sequence. A member that fills a list, as `wxListBox::GetSelections` does, returns it, and a getter of one is a property, as in `list.Selections`.

## Object lifetime

### Windows

wxWidgets owns windows. A child is destroyed with its parent, and a top-level window when it closes or when `Destroy` is called. So windows don't implement `IDisposable`. Call `Destroy`, or `Close` for a top-level window. `Dialog` is the exception: it implements `IDisposable` and calls `Destroy`, so `using MessageDialog dialog = new(...)` creates, shows, and destroys a modal dialog the way wxWidgets recommends.

A window object is a proxy for the native window. Once the native window is destroyed, every member of its proxy throws `ObjectDisposedException`, except `IsDisposed`, as [Native layer](native-layer.md#object-tracking) describes. `Disposed` is raised once then, for each window destroyed with its parent too, and for a menu, so an application lets go of what it kept for the window there, such as a subscription to an event elsewhere, rather than in a `Dispose` that windows don't have. Its handlers run while wxWidgets is destroying the windows around it, children first, so they don't use other windows. A window raises `Destroying` once before that, as wxWidgets begins to destroy it, parents before their children, while its native window still exists, for undoing what the application set on the handle, such as a property a native API keeps for it. It wraps `wxEVT_DESTROY`, which propagates as a command event, so `Destroying` is raised only for the window itself, and `Destroy` does nothing once wxWidgets is destroying the window or its parent, since destroying it again would free it twice. A registry maps each native window to its one proxy, so `button.Parent` returns the same `Panel` object you created. It holds the proxy strongly until the window is destroyed, so a class derived from `Frame` keeps its fields exactly as long as the window lives. For a window WxKit didn't create, such as the result of `FindWindowById` or a dialog's own buttons, WxKit walks up the native object's `wxClassInfo` to the nearest class it binds, and creates that proxy from a generated table, without reflection.

### Sizers

A sizer belongs to the window it is set on or the sizer it is added to, and is destroyed with it. Setting a window's sizer again destroys the old one. Sizers aren't trackable in wxWidgets, so when a window is destroyed, WxKit marks its sizer and every sizer inside it destroyed. A sizer has one owner, and giving it a second throws `InvalidOperationException`. A sizer that never gets an owner is freed when its proxy is finalized, which posts the free to the GUI thread. `Detach` hands a sizer back: it belongs to no one again, so it can be added elsewhere, and is freed when finalized if it isn't. `Remove`, `Replace`, and `Clear` destroy the sizers they take out, which WxKit marks destroyed with every sizer inside them. They find a sizer by its proxy, which knows its owner, and an item by index through the shim, which gives the sizer there to match against the proxies the owner keeps. A window stays its parent's whatever its sizer does, unless `Clear` is asked to destroy it. A window can be an item of one sizer at a time, which wxWidgets asserts and WxKit checks first, so `Add` and `Replace` refuse a window in a sizer already.

A `GridBagSizer` places items at a `GridPosition`, spanning a `GridSpan`, and adding an item where one already is returns false and leaves it out. A `WrapSizer` wraps its items onto more lines.

### Reference-counted objects and drawing contexts

Bitmaps, fonts, pens, brushes, images, icons, and cursors are reference counted in wxWidgets. Each WxKit object holds one reference, through a `SafeHandle` in the hand-written `NativeObject` base class, and implements `IDisposable`. wxWidgets reference counting isn't thread safe, so `Dispose` on the GUI thread releases at once, and a release anywhere else, such as from the finalizer, is posted to the GUI thread. So disposing one is optional, including those a property such as `Window.Font` returns, which is a new object each time: `using` only frees it sooner.

Null going in is the class's empty object, such as `wxNullFont`, and setting a window's font or cursor to null restores its default. An empty object coming back is null. An object that wxWidgets changes in place, such as the bitmap a `MemoryDC` draws into, is the managed object's own copy, so the change shows there. A parameter that takes a bitmap or icon bundle takes a `Bitmap` or `Icon`. The images of a tree, list view, or notebook are any sequence of bitmaps, given to `SetImages`, or a list view's `SetNormalImages` and `SetSmallImages`, and an item names its image by its position. The control keeps its own copies.

`DC` and its window, client, paint, memory, and screen classes derive from `NativeObject` too. Dispose of one before the handler that made it returns, as in `using ClientDC dc = new(panel);`, rather than waiting for the collector. A `Paint` handler makes none: it paints on the event's `DC`, a `PaintDC` the event makes when first asked for it and disposes when the handlers return. A context that wxWidgets hands out, such as an erase event's, isn't WxKit's to delete, so members that return one aren't bound yet.

`DC.NativeHandle` is the platform's own context, as `Window.NativeHandle` is the window's: an HDC on Windows, a CGContextRef on macOS, and a cairo_t* on Linux. It's for a native API WxKit doesn't bind, such as one that draws into a `MemoryDC`'s bitmap.

`Bitmap.NativeHandle` and `Icon.NativeHandle` are the platform's own bitmap and icon, for a native API that takes one, such as Windows' `Shell_NotifyIcon`, which needs an HICON to show an icon of an application's own in the notification area. A bitmap's is an HBITMAP on Windows, the CGContextRef its pixels are in on macOS, and a GdkPixbuf* on Linux. An icon's is an HICON on Windows, and on macOS and Linux, where wxWidgets' icon is a bitmap, the same as a bitmap's. Either is 0 when there is none, such as for a bitmap that isn't usable, or on macOS for one that only holds an NSImage. The object keeps the handle, so don't delete or release it, and it's only valid until the object is disposed or changed, so keep the object for as long as a native API uses its handle.

Copying a window into a bitmap with a `WindowDC` and `Blit` copies what the screen shows there, so a window over it, such as a tooltip or a notification, comes along, and one that is off the screen comes out blank. On Windows, a right-to-left window's DC is laid out from the right, and copying it into a memory DC that isn't mirrors the picture, so set the memory DC's `LayoutDirection` to the window's first. Windows' `PrintWindow`, with `PW_RENDERFULLCONTENT`, given the memory DC's `NativeHandle`, draws the window itself, whatever covers it. GDI, which `PrintWindow` and the text of standard controls draw with, ignores a 32-bit bitmap's alpha, and often leaves it at 0, so text and controls can come out see-through in a PNG: draw into a bitmap of depth 24, or call `ClearAlpha` on its `Image` before saving.

### Graphics contexts

`GraphicsContext` draws anti-aliased, with fractional coordinates, transparency, gradients, paths, and transforms, through Direct2D or GDI+ on Windows, Core Graphics on macOS, and Cairo on Linux. `GraphicsContext.Create` makes one for a DC, such as a paint handler's `e.DC`, a window, or an `Image`, which has what was drawn once the context is disposed, and `CreateForMeasuring` one for measuring text. A context is owned, as a DC is, so dispose of it before the DC it draws on. Its pens, brushes, fonts, paths, matrices, and bitmaps are `GraphicsObject`s, reference counted as GDI objects are, and its `Create` methods never return null, since a graphics object is empty rather than missing, as `IsNull` says. Positions and rectangles are `Point2D` and `Rect2D`, of doubles. The generator binds most of it; making a context, what takes arrays of points, and what fills `double` pointers, such as `GetTextExtent` and `GraphicsMatrix.TransformPoint`, are written by hand. `DC.SetGraphicsContext` isn't bound, as the DC would own the context, which is for `wxGCDC`.

### Objects a control owns

A toolbar's `ToolBarTool` objects and a data view's `DataViewColumn` objects work the same way. Adding one returns it, and finding one, such as with `FindById`, `Tools`, `Columns`, or `SortingColumn`, returns the same object each time. The control deletes it with `DeleteTool`, `DeleteToolByPosition`, `ClearTools`, `DeleteColumn`, or `ClearColumns`, or when the control is destroyed, and then marks it destroyed, so using it throws `ObjectDisposedException`.

A tool's `IsEnabled`, `IsToggled`, `ShortHelp`, and `LongHelp` change what the toolbar shows. Members that make a tool, or remove one without deleting it, aren't bound. A column's title, width, alignment, and flags can change. On Linux, a column's `Width` is 0 until the control is on screen.

### Item data

A list box, choice, combo box, tree, or data view tree can keep any object with an item, through `Append` and `Insert` with an object, and `SetItemData` and `GetItemData`. The event a list box, choice, or combo box sends when an item is chosen has it in `ItemData`. A list box, choice, and combo box share the `IItemContainer` interface, so code that fills or reads a list can take any of them. Its `Items` is an `IList<string>` view of the control's items, which reads and changes the control itself. The control holds the object through a GC handle until it deletes the item, replaces the object, or is destroyed. A list view's item data is a number, as in wxWidgets, which can key a dictionary.

## Menus

`Menu.Append` returns a `MenuItem`, which wraps the native item, and `Menu.Items` and `FindItem`, by id or by label and in submenus too, and `MenuBar.FindItem`, by id in any of its menus, give the same object. `IsEnabled`, `IsChecked`, `Label`, and `Help` change it, and `Kind`, `IsCheckable`, `IsRadio`, `IsSeparator`, and `SubMenu` say what it is. Its menu destroys it with itself, after which its members throw `ObjectDisposedException`. An item with a standard id, such as `StandardId.Exit`, and no text gets the platform's standard text, and on macOS goes where the platform puts it. A menu bar owns the menus appended to it, and a menu its submenus, and destroys them. A menu on neither, such as one made for `PopupMenu`, is the application's, so `Menu` is `IDisposable`: `using Menu menu = new();` frees it, and disposing a menu that has an owner does nothing. A tab in the text starts the item's shortcut, as in `"&Open\tCtrl+O"`. A shortcut with no menu item is an `Accelerator`, a key, its modifiers, and the id of the menu event it sends, which a window takes in `Accelerators`, replacing its others, and which works while the focus is in the window or one of its children. `Accelerator.Parse` reads one written as a menu item's is, such as "Ctrl+Shift+O". wxWidgets reads past a word it doesn't know, so "Crtl+O" is "O", but logs it, and the shim takes anything logged while it reads as a failure, which a native library built with debug level 0, which logs nothing, can't see. `AppendSubMenu` adds a submenu, which the menu then owns. A menu bar owns the menus appended to it, and a menu that is never appended isn't freed yet. `Insert`, `InsertSeparator`, `InsertSubMenu`, `Prepend`, and `PrependSeparator` add items elsewhere than at the end. `Delete` and `Destroy` free an item of the menu: they mark its `MenuItem` freed, so its members throw `ObjectDisposedException` even if wxWidgets puts a new item at the same address, take it out of the menu's items, and let go of the handlers bound for it, which `Click` binds on the menu by id, so a later item with the same id doesn't run them. `Delete` leaves an item's submenu, which is then the application's, and `Destroy` frees it. wxMenu's `Remove`, which takes an item off and gives it to the caller, isn't bound: a `MenuItem` would then belong to no menu, which nothing else in WxKit lets it do.

A menu item's `Click` is bound on its menu, with its id. wxWidgets sends a menu event to the menu first, so the handler runs whether or not the menu is on a menu bar, and the sender is the `MenuItem`.

## Styled text

`TextCtrl.SetStyle`, `GetStyle`, `DefaultStyle`, and `SetDefaultStyle` take a `TextStyle`, a record whose properties are each null for "leave it as it is", where wxWidgets' `wxTextAttr` keeps a flag for each attribute. It crosses to the shim as `wxk_TextStyle`, a struct with a bit for each field that is set, with the face name and the tab stops passed beside it. Indents and tabs are millimeters, which the shim gets in wxWidgets' tenths of one. Every port, and `wxTextAttr::Combine` and `Merge`, make a whole font of a style that has any part of one, taking the parts it lacks from a 10-point standard font, so making a word bold would change its face and size too. The shim fills in those parts first, from the control's default style or else its font, with `wxTextAttr::Apply`, which copies attribute by attribute. Only a multi-line control styles its text, and on Windows only a rich one, made with `TextCtrlStyle.Rich2`. macOS leaves out strikethrough, indents, and tabs, and gives colors back a few values off, converted between color spaces. On Windows, wxWidgets' `GetStyle` made the list of tab stops but never put it in the style, and truncated indents and tabs from twips, which `27496-msw-getstyle-tabs.patch` fixes.

The styled text control's positions count bytes of UTF-8, as Scintilla's do, and so do the ranges it takes. `PositionFromIndex` and `IndexFromPosition` convert between them and indexes in a .NET string. The parts Scintilla numbers, which are styles, margins, indicators, markers, and selections, are objects that `Styles[n]`, `Margins[n]`, `Indicators[n]`, `Markers[n]`, and `Selections[n]` give. Each only holds the control and the number, so one kept after a selection is removed is about whichever selection has the number now.

## Data views and other overrides

A `DataViewListCtrl` has a list of its own to fill with `AppendItem`, and a `DataViewTreeCtrl` a tree. A `DataViewCtrl` shows a model instead, for data the application already has. `DataViewTreeModel<T>` makes a tree of the application's own objects:

```csharp
sealed class Folders(IReadOnlyList<Folder> top) : DataViewTreeModel<Folder> {
	protected override object? GetValue(Folder item, int column) => item.Name;
	protected override Folder? GetParent(Folder item) => item.Parent;
	protected override bool IsContainer(Folder item) => item.Children.Count > 0;
	protected override IEnumerable<Folder> GetChildren(Folder? item) => item?.Children ?? top;
}

view.AppendTextColumn("Name", 0);
view.Model = new Folders(top);
```

A `DataViewVirtualListModel` produces rows as the control shows them, so it can have millions, and the non-generic `DataViewTreeModel` names its items with ids of its own. A model tells its controls what changed, such as with `NotifyItemAdded` or `NotifyRowChanged`, and they ask again. A control keeps its model alive. A value is a string for a text column, a bool for a toggle column, a number for a progress column, a `DataViewIconText`, or a `Bitmap`. Numbers come back as a long or a double, and a value of another type throws `ArgumentException`. On Windows, wxWidgets draws a data view itself, and screen readers hear a row's first column as its name and the other columns, with their headings, as its description.

Other wxWidgets classes ask the application for things through virtual members the same way. A virtual list control, a `ListCtrl` with `ListCtrlStyle.Virtual`, overrides `OnGetItemText` to give each row as it is shown. A validator derives from `CustomValidator` and overrides `OnValidate`, `OnTransferToWindow`, or `OnTransferFromWindow`, which run when a dialog's OK button is pressed or `Validate`, `TransferDataToWindow`, or `TransferDataFromWindow` is called. A control holds its own copy of a validator, so one can serve several controls, and a `CustomValidator` stays alive while any control holds a copy, and a change to a `TextValidator` doesn't reach a control until it is set again.

A member that isn't overridden does what wxWidgets does. Only members a binding tweak lists can be overridden, and only on objects WxKit creates. An exception in an override goes to `Application.UnhandledException`, and wxWidgets gets an empty or failed result. [Native layer](native-layer.md#overriding-virtual-methods) describes the directors that make the calls, including the hand-written ones behind `Accessible`, `CustomValidator`, the data view models, `Printout`, and `TaskBarIcon`.

## Accessibility

Standard controls are accessible already, and a control is named by the `StaticText` just before it, as Windows has screen readers read it. On Linux, wxGTK gives a label's control its name only through the outer widget of a control made of more than one, such as a list box's scrolled window or a slider's box, so WxKit adds the relation to the widget that gets the focus, which Orca reads.

A button that shows only an icon, such as a `BitmapButton`, is named by its tooltip, so set one with `SetToolTip`. Windows does that itself, and WxKit does it on Linux and macOS. To give a window another name, call `AccessibleName`, which a tooltip set later leaves alone. wxWidgets only implements it on Windows, so on Linux and macOS WxKit sets the name through ATK and NSAccessibility.

`AccessibilityInfo.Of(window)` reads a window from the platform's accessibility API, as a screen reader does: its role, its name, the platform's own role, and whether it is enabled, focused, or checked. It asks MSAA on Windows, NSAccessibility on macOS, and ATK on Linux, so an application's own tests can check that each control has the role and the name a user needs, on every platform. On Linux, wxGTK names controls by their labels when it next goes idle, so a test lets the event loop run first.

A control that draws itself, such as a grid or a game board, is one window to the platform, which can't see its parts. WxKit has two ways to describe it.

A class derived from `Accessible` describes it through Microsoft Active Accessibility, so it only works on Windows:

```csharp
sealed class BoardAccessible(Board board) : Accessible {
	protected override string? GetName(int childId) => childId == 0 ? "Board" : board.CellName(childId);
	protected override AccessibleRole? GetRole(int childId) => childId == 0 ? AccessibleRole.Table : AccessibleRole.Cell;
	protected override int? GetChildCount() => board.CellCount;
	protected override AccessibleElement? GetFocus() => AccessibleElement.Child(board.FocusedCell);
}

board.Accessible = new BoardAccessible(board);
```

Each member answers for the window when the id is 0, or for a part, numbered from 1. Null means no answer, and Windows answers from the window's standard accessible object. `GetChild`, `GetFocus`, `HitTest`, and `Navigate` return an `AccessibleElement`: `Self`, `Child` for a part, `Of` for an element with an accessible object of its own, or `None`. Throwing `ArgumentOutOfRangeException` tells the screen reader the part doesn't exist, and any other exception goes to `Application.UnhandledException` and tells it the question failed. Creating the object gives it to the window, which keeps it until it is destroyed or given another, and `Window.Accessible` is the one it has. Call `Accessible.NotifyEvent` when something changes, such as the focus moving to another cell.

Window members, which wxWidgets 3.3.4 added for its own list control and status bar, describe the control on every platform:

- `SetAccessibleParts` gives the window parts that screen readers read as text, each an `AccessiblePart` with a label and bounds, such as a status bar's fields.
- `SetAccessibleRows` shows the window as a list or table, from the rows that are shown, each an `AccessibleRow` with its index among all the rows, its bounds, its cells, and whether it's selected, and the total number of rows. A screen reader reads a row's cells together as its name.
- `SetAccessibleCurrentRow` says which row is current, which screen readers announce as it changes.

Each call replaces what was set before, so call it again whenever the parts or rows change, such as after scrolling. Give the window a name with `AccessibleName`, which is what macOS reads. On Windows, a window without one is named by the `StaticText` just before it. A read-only part, such as a status strip, is better a `Control` with `DisableFocusFromKeyboard` than a `Panel`, since a panel without children takes the focus from the keyboard regardless.

On macOS and Linux, wxWidgets passes parts and rows to NSAccessibility and ATK through private helpers, which a later wxWidgets may change. On Windows, WxKit gives the window an accessible object that answers from them, so the window can't also have an `Accessible`. Parts are always static text and rows are list items, so a control whose parts act, such as buttons, needs an `Accessible`, and only gets one on Windows.

## Announcements

A `LiveRegion` is an empty label that a window has screen readers speak through, for news that has no control to land on, such as a changed status. `region.Announce("Preset applied: Blog")` speaks a message with an `AnnouncementPriority`, high by default, and returns whether a screen reader could be told. It follows the [live-region](https://github.com/accessware/live-region) crate for wxDragon, which was tested with NVDA, VoiceOver, and Orca.

- On Windows, it raises a UI Automation notification, which a screen reader speaks without moving the focus. The window's default provider raises it to no client, so WxKit subclasses the label's window to answer `WM_GETOBJECT` with a provider of its own that leaves every property to the host provider. Low priority is the processing `All`, which queues, medium is `CurrentThenMostRecent`, and high is `ImportantMostRecent`, which interrupts. `Announce` returns false while no UI Automation client is listening.
- On macOS, it posts VoiceOver an `AXAnnouncementRequested` with the priority on the next pass of the run loop, so speech from the current pass doesn't drown it out. VoiceOver queues announcements unreliably, as the `AnnouncementPriority` documentation describes.
- On Linux, it emits ATK's `notification` signal, polite for low and medium and assertive for high, or before ATK 2.50 its `announcement` signal, which has no priority.

A message is made one line of at most 512 characters without control characters, and an empty one isn't announced. `Prepare` sets the region up early and returns whether announcements can work.

## Linking only what is used

WxKit has no switches for optional features. Native AOT compiles only the methods an application can reach, and the shim has a file for each class, as [Native layer](native-layer.md#linking-only-what-an-application-uses) explains, so the linker leaves out the wxWidgets code of classes an application doesn't use, such as printing in one that doesn't print. Each event type is created the first time it's used. The Hello sample publishes as one executable of about 6 MB.

Image file formats work the same way. Images can always load and save BMP, and an application adds the other formats it uses before it loads images, such as with `Image.AddPngHandler()`. `Image.AddAllHandlers()` adds every format, which makes a published application about 1.1 MB larger, mostly for JPEG, TIFF, and WebP. PNG costs nothing extra, since wxMSW uses it itself. Without Native AOT, the shared library has every format, and the calls only decide which ones images can use. `Image.FromFile` and `Bitmap.FromFile` load one, and `Save` saves it. `Image.FromStream` and `Save` take a `Stream`, for an image in memory or in a resource. Like every member that loads or saves a file, they throw an `IOException` when they can't, whose message is what wxWidgets logged, rather than showing it.

## The clipboard

`Clipboard` is a static class with a getter, a setter, and a check for each format: text, bitmaps, lists of files, HTML, and formats the application names, which hold bytes, as in `Clipboard.GetData(DataFormat.Named("MyApp.Shape"))`. Each setter replaces everything on the clipboard. To offer one thing in several formats, set a `ClipboardContent`, as in `Clipboard.SetContent(new ClipboardContent { Text = "Bold text", Html = "<b>Bold</b> text" })`. Each call opens and closes the clipboard, and a setter returns false when another application has it open. A getter returns null when the clipboard doesn't have its format. On Windows, what an application put on the clipboard goes when it exits, unless it calls `Clipboard.Flush`. `Clipboard.Clear` empties the clipboard whoever put its content there. wxWidgets does only on macOS, so on Windows the shim also calls `OleSetClipboard` with nothing, and on Linux it takes the clipboard through GTK and gives it up.

## Drag and drop

`DragDrop.DoDragDrop(source, content, flags)` drags a `ClipboardContent`, the same content the clipboard takes, so each target takes a format it understands. Call it when the mouse moves with a button held, such as from a list's `ItemDrag`. It returns once the content is dropped or the drag is cancelled, with what the target did. When that is `DragResult.Move`, which `DragFlags.AllowMove` permits, remove what was dragged from the source.

A `DropTarget` takes content dropped on the window whose `DropTarget` it is set as, as in `list.DropTarget = target`, in the formats it names: `DataFormat.Text`, `Html`, `Bitmap`, `Files`, or `DataFormat.Named("MyApp.Shape")`. Content that has several arrives in the first of these the target takes. Its events are:

- `DragEnter` and `DragOver`, as a drag comes in and moves over the window, with its `Position`, the `Format` it would arrive in, and the `Effect` to show, which a handler sets to `DragResult.None` to refuse it.
- `DragLeave`, when it leaves without a drop.
- `Drop`, with the content as `Text`, `Html`, `Bitmap`, `Files`, or the named format's `Data`, and the `Effect` that says what was done with it.

The window keeps the target until it is destroyed, given another, or `Remove` takes it away. A window that only takes files can use `AcceptsDroppedFiles` and its `FilesDropped` event instead. Dragging needs a mouse, so give every drag a keyboard equivalent, such as Cut and Paste, or Move Up and Move Down.

## Composite dialogs and controls

wxWidgets makes some dialogs and controls out of standard controls, which screen readers already read:

- `NumberEntryDialog` asks for a number, and `CredentialEntryDialog` for a `UserName` and a `Password`.
- `RichMessageDialog` is a message box with a check box, such as "Don't ask again", from `ShowCheckBox`, details that can be shown, from `ShowDetailedText`, and a footer. It isn't a `MessageDialog`, since wxWidgets makes it from its own message dialog rather than the platform's, but it has the same members.
- `PropertySheetDialog` is a dialog with a notebook, `BookCtrl`, and the buttons `CreateButtons` makes.
- `Wizard` shows `WizardPageSimple` pages in turn, chained with `WizardPageSimple.Chain`, or through their `Next` and `Previous`. Call `FitToPage` with the first page to size the wizard for the largest, then `RunWizard`.
- `TreeListCtrl` is a tree with columns, whose items are `TreeListItem` values, and which can have check boxes. It and `TreeCtrl` give null where there is no item, such as the selection when nothing is selected or the sibling after the last, so a loop over a `TreeListCtrl` item's children reads `for (TreeListItem? item = tree.GetFirstChild(parent); item is TreeListItem child; item = tree.GetNextSibling(child))`. `TreeCtrl.GetChildren` lists an item's children in order, through wxTreeCtrl's `GetFirstChild` and `GetNextChild`, which the shim calls, since the cookie they share can't cross. The list is taken at once, so a loop over it can change the tree.
- `GenericDirCtrl` shows the file system as a tree, and `FileCtrl` is a file chooser to put in a window. On Linux, `FileCtrl` is GTK's own, and its `Paths` are one empty path when nothing is chosen.
- `EditableListBox` is a list of strings, `Strings`, with buttons to add, edit, delete, and move them, which screen readers name by their tooltips.

## The About box

`AboutBox.Show` shows the platform's About box from an `AboutDialogInfo`: the name, version, description, copyright, license, web site, icon, and the lists of people, such as `Developers`, to add to. On Windows and macOS, a license, or anything else the platform's box can't show, makes wxWidgets show its own instead. On Windows, the box is modal, and `Show` returns once it's closed. On Linux and macOS, `Show` returns at once.

## Notifications and taskbar icons

A `NotificationMessage` shows a notification outside the application's windows, such as a toast, with an icon from `MessageIcon`. It raises `Clicked`, `Dismissed`, and `ActionSelected`, for the buttons `AddAction` adds. Dispose of it when it's done with, since wxWidgets doesn't free it. On Windows, call `NotificationMessage.MswUseToasts()` before the first one to show toasts rather than taskbar balloons. On macOS, notifications only show from an app bundle.

A `TaskBarIcon` shows an icon in the Windows notification area, the macOS menu bar, or a Linux tray, once `SetIcon` gives it one. Its `Menu` shows when it's right-clicked, or clicked on macOS, and it raises `LeftDoubleClick`, `RightUp`, and the other mouse events where the platform sends them. wxWidgets keeps the application running while an icon exists, so dispose of it when done.

## Printing

A document prints from a class derived from `Printout`. Its `GetPageInfo` returns the pages, such as `PageRange.All(pageCount)`, and its `OnPrintPage(int page, DC dc)` draws a page and returns true. The DC is lent to `OnPrintPage` until it returns, after which using it throws `ObjectDisposedException`. wxWidgets's `OnBeginDocument` and `OnEndDocument` run around a printout's own overrides.

`Printer.Print(parent, printout)` prints, showing the print dialog first unless `prompt` is false. It returns false when the user cancels, and throws `InvalidOperationException` when it can't print. `PrintPreview.Show` shows a preview in a frame of its own, from one printout to show and, for its Print button, a second of the same document. `PrintDialog` and `PageSetupDialog` show the dialogs on their own, and `PrintData`, `PrintDialogData`, and `PageSetupDialogData` are copied like values. A printout the application prints is the application's to dispose. One given to a preview belongs to the preview, which deletes it when it closes, after which its `IsDisposed` is true.

## Dropped files

A window with `AcceptsDroppedFiles` set raises `FilesDropped` when files are dropped on it, with their paths in the event's `Files`. A handler decides what a dropped file does, as the Editor sample opens it.

## One running copy

`SingleInstance.Claim` keeps an application to one running copy, and hands what a second copy was started with, such as files to open, to the first, as the [doorbell](https://github.com/accessware/doorbell) crate does for Rust. Call it at the start of `Main`, before `Application.Run`. It returns null when another copy took the message, so this one can exit:

```csharp
using SingleInstance? instance = SingleInstance.Claim("myapp", [.. args.Select(Path.GetFullPath)]);
if (instance is null) return 0;
return Application.Run(() => {
	MainFrame frame = new();
	instance.MessageReceived += (_, e) => {
		if (e.Arguments.Count == 0) {
			frame.IsMinimized = false;
			frame.Raise();
		}
		foreach (string file in e.Arguments) frame.Open(file);
	};
	frame.Show();
});
```

`MessageReceived` is raised on the GUI thread. A message is a list of strings, up to 1 MB. The first copy takes a message, and tells the second copy so, only on its GUI thread, whose event loop is then still running, so `Claim` returns null only once the message is sure to reach `MessageReceived`. It takes it with or without a handler, and messages taken before a handler is added wait for one. While the GUI thread is busy, or before `Application.Run` starts, the second copy waits, up to five seconds at a time, and tries again, for up to 15 seconds, after which `Claim` throws `IOException`. Once `Run` has returned, or the `SingleInstance` is disposed, the first copy refuses messages, those not yet taken included, and the second copy waits for it to let go of the name, then becomes the first itself, so a file opened just as the application exits opens in a new copy rather than nowhere. An application that can't act on a message while it closes, such as once its main window is gone, disposes of its `SingleInstance`. On Windows, the second copy lets the first bring its window to the front, which Windows otherwise refuses to a process the user isn't using.

It builds on `SingleInstanceChecker`, which wraps `wxSingleInstanceChecker` and needs no running application: a named mutex on Windows, and a lock file with its process's ID on Linux and macOS, so a copy that crashed never blocks the next one. On Linux and macOS, two checkers in one process don't see each other. The copies talk over a named pipe on Windows, and a Unix socket elsewhere, in `$XDG_RUNTIME_DIR` or else a folder of WxKit's own in the temporary folder. Only the same user can open either.

## Recent files, splash screens, popups, and notices

`FileHistory` keeps the files the application opened last on the menus given to `UseMenu`, each item sending a menu event with its id, from `BaseId`, which is `StandardId.File1` unless given, on. The application frees it, as it does a `Sound`. wxWidgets loads and saves the list with a `wxConfig`, which WxKit doesn't bind, since a .NET application keeps its settings its own way, so `Files` gives the list, the most recent first, to keep with the others, and takes it back, through `AddFileToHistory` and `RemoveFileFromHistory`. `SplashScreen` shows a picture while the application starts, until it is clicked or its `Timeout` is up, when it destroys itself. `PopupWindow` and `PopupTransientWindow` pop up over other windows. `PlaceNear` places one beside a rectangle, as below a button, renamed from wxWidgets' `Position`, which `Window`'s would hide, and a transient one closes when the user clicks outside it, which calls its `OnDismiss`, as a director, and `Dismiss` doesn't.

`RichToolTip`, `BusyInfo`, and `AppProgressIndicator` wrap classes that aren't wxObjects, which the generator gives native functions only. A `RichToolTip` keeps its settings in managed code, and `ShowFor` makes the native tooltip, shows it, and deletes it, since what wxWidgets shows outlives it. `BusyInfo` and `AppProgressIndicator` are `IDisposable`, shown from when they are made until they are disposed. `BusyInfo` takes its title, icon, colors, and opacity through the shim's `wxk_BusyInfo_NewWithFlags`, which makes the `wxBusyInfoFlags`. wxWidgets' `wxAppProgressIndicator::Pulse` returns nothing, where its documentation says a bool, so the shim's own is called.

## XRC

XRC describes windows, menus, and toolbars in XML, as wxFormBuilder and other designers write them. `XmlResource` wraps `wxXmlResource`: `Load` loads a document, from its text or its bytes, under a name, `LoadFile` a file, `Create<T>` makes the object a resource names, with its children, and `Id` gives the id XRCID gives a name. The shim loads a document from memory, rather than a file, so an application can embed it, and adds every handler the first time. A document that can't be loaded, or a resource that can't be made, throws, with what wxWidgets logged, which the shim takes from the log, as wxWidgets would otherwise show it in an error dialog. A resource it makes with a mistake it got past, such as a value it couldn't read, is logged as wxWidgets logs it. XRC needs wxWidgets' XML library, and HTML, for its HTML window, which add about 2 MB to the shared library, and nothing to a Native AOT executable that doesn't use XRC.

In C#, `[Xrc("MainFrame.xrc", "main_frame")]` on a partial class has WxKit's source generator, which the package carries as an analyzer, write the rest of the class, as wxDragon's `include_xrc!` does for Rust. It embeds the file, so nothing ships beside the application, and gives `Create`, which loads it once and makes the resource, the resource as a property named after its type, such as `Frame`, each named window in it as a property of its type, such as `OkButton`, a `Button`, for "ok_button" or "m_okButton", wxFormBuilder's way of naming, and each named menu item and tool as the id it sends, such as `OpenId`. The type is WxKit's class for the XRC class, by its name without "wx", and `Window` for a window WxKit doesn't bind. Sizers have no window and stock ids, such as `wxID_OK`, are wxWidgets', so neither is given. `Create` finds each window by name and throws if one is missing. WxKit's targets make every `.xrc` file in a C# project one of its `AdditionalFiles`, which the generator reads, and the project's folder, which a path is relative to, visible to it. A class that isn't partial, a file that isn't in the project or isn't XML, and a resource the file doesn't have are errors, WXKXRC001 to WXKXRC004. F# has no source generators, so it loads the document and finds the windows by name, as the Contact sample does.

## Window geometry

`TopLevelWindow.SaveGeometry` gives a `WindowGeometry`, where the window is, how big, and whether it is maximized or minimized, for the application to keep with its settings as the window closes, and `RestoreGeometry` puts a window back there before it is shown, as the user left it. wxWidgets' `SaveGeometry` and `RestoreToGeometry` do the work, since what a window's geometry is differs between platforms: Windows keeps the size a maximized window goes back to, and the screen it was on, and GTK the size of the window's frame, which only it knows. wxWidgets saves the values through a `GeometryStore`, as names and numbers, and keeps them in a `wxConfig` through `wxPersistenceManager`. WxKit leaves where to keep them to the application, as `FileHistory.Files` does: the shim's store gives the names and values to .NET, and `WindowGeometry` writes them as text, escaped as a URL's query is, such as `Maximized=0&h=600&w=800&x=120&y=80`, which any settings file or the registry can hold, and `Parse` reads back. A window's other state, such as a splitter's position, a notebook's page, or a list's column widths, is a property already, for the application to keep the same way.

## Preferences

`PreferencesEditor` is the application's preferences window: on macOS the platform's own, with a toolbar of pages, and on Linux a window of tabs, both applying each change at once, and on Windows a dialog of tabs, applied with OK, as `ShouldApplyChangesImmediately` and `IsShownModally` say. A page derives from `PreferencesPage`, with a name and an icon, or as one of the platform's own, `StockPreferencesPage.General` or `Advanced`, and overrides `CreateWindow`. wxWidgets' pages are abstract C++ classes, so the shim has two of its own, for a page and a stock page, which call .NET through `wxk_PreferencesPageCallbacks` to make the window, with a `GCHandle` to the managed page that the native page frees when the editor deletes it. A page that throws gets an empty panel. A page's `SymbolName` names an SF Symbol, which the shim, compiling `preferences.cpp` as Objective-C++ on macOS, makes with `NSImage`'s `imageWithSystemSymbolName:`, described for VoiceOver by the page's name, in place of its `Icon`. The other platforms show the `Icon`. macOS needs an icon for every page, so the shim gives one without either the General page's.

## Feeling at home on macOS

A Mac application is asked to do things that come from outside its windows. Finder, the Dock, and other applications send it Apple events, which wxWidgets turns into calls of `wxApp`'s `MacOpenFiles`, `MacPrintFiles`, `MacOpenURL`, `MacNewFile`, and `MacReopenApp`. The shim's application class overrides each, and calls .NET through one `wxk_AppRequestCallback`, which raises `Application.OpenFilesRequested`, `PrintFilesRequested`, `OpenUrlRequested`, `NewDocumentRequested`, and `Reopened`. What the application is launched with comes once `OnInit` has returned, so it subscribes there. A `Reopened` handler that does not set `Handled` leaves the reopen to wxWidgets, which restores a minimized window, or with none open, asks for a new document. None of these is raised elsewhere, where files come on the command line. Finder only offers the application for the kinds of files its bundle lists, and only opens URLs of its schemes, which the `WxKitDocumentType` and `WxKitUrlScheme` items add to the Info.plist it is published with.

`Application.AutomaticWindowTabbing` lets macOS put the application's windows in tabs, as Finder's. wxWidgets turns that off as it launches, so the shim turns it back on then, when it is set before the application runs.

Most of what else a Mac application does is there already, under names of its own:

- The About, Preferences, and Quit items move to the application menu when their IDs are `StandardId.About`, `StandardId.Preferences`, and `StandardId.Exit`.
- A document window is titled with the document's name alone, and `TopLevelWindow.OsxIsModified` puts a dot in its close button while it has unsaved changes. `SetRepresentedFileName` gives the title the file's icon, which the user drags, or Command-clicks for the folders it is in. The Editor sample does all three.
- `Dialog.ShowWindowModalAsync` shows a dialog as a sheet, attached to its window.
- `TopLevelWindow.EnableFullScreenView` gives a window the green button's full screen.
- A `TaskBarIcon` of `TaskBarIconType.Dock` gives the Dock icon a menu, and `RequestUserAttention` bounces it.
- `PreferencesEditor` is the platform's Settings window, with SF Symbols for its pages' icons.

## The application's names

`Application.Name`, `DisplayName`, `VendorName`, `VendorDisplayName`, and `Id` set wxWidgets' `SetAppName`, the others, and `SetClassName`, before the application runs or while it does. The shim keeps what was set and applies it as the application starts. `Id`, wxWidgets' class name, has to come first: wxMSW gives it to Windows as the AppUserModelID as it initializes, before `OnInit`, so the shim sets it on the application object it makes, before `wxEntry`, and wxGTK gives it to Wayland as each window is mapped. X11 names a window's class after GTK's program name, and the shim gives wxWidgets no command line for GTK to take one from, so the shim sets it with GLib's `g_set_prgname`, to `Id`, or else `Name`, the executable's name unless set, and GTK's application name to `DisplayName`. Setting a name to empty goes back to wxWidgets' default.

## Jump lists

`JumpList` is the menu a right-click on the application's taskbar button shows on Windows: `Tasks`, which start the application, or another program, with arguments, `Categories` of the application's own, and Windows' Recent and Frequent categories. `Apply` replaces the jump list with it, in one call to the shim, `wxk_JumpList_Set`, which makes a `wxTaskBarJumpList` for the call: Windows keeps the list after the application closes, so there is nothing to hold on to. The items cross as one struct each, whose strings are offsets into one text. A task with no `ProgramPath` starts the application's own executable, since wxWidgets would leave its link with no target. `AddToRecent` calls the shell's `SHAddToRecentDocs`, which is what the Recent and Frequent categories list, and Windows only shows a file there, or in a category, when the application is registered to open its type. Elsewhere `Apply` returns false and `AddToRecent` does nothing.

`TopLevelWindow.SystemMenu` is the window's system menu on Windows, from wxWidgets' `MSWGetSystemMenu`, and null elsewhere. Windows only reports an item whose id is a multiple of 16, and its own commands are from 0xF000 up, so `SystemMenuId` gives the multiples between. The generated getter is internal, and the property is written by hand to say so.

## The desktop

A few of wxWidgets' utilities, where .NET has no way to ask the system:

- `Desktop.Bell` plays the alert sound, `Desktop.OpenUrl` opens a link in the default browser, and `Desktop.Open` opens a file in the application the system opens its kind of file with.
- `Sound.FromFile` and `Sound.FromStream` load a short WAV sound, and `Play` plays it, by default without waiting for it to end, with `SoundFlags.Sync` before it returns, and with `SoundFlags.Async | SoundFlags.Loop` until `Sound.Stop`. A new sound stops the one playing, and a sound goes on playing once it's disposed. Windows only reads a sound as it plays it, so there what isn't WAV is found out when `Play` returns false. On Linux, a sound plays only through OSS, which few systems have, since SDL is left out. On macOS, wxWidgets can't play a sound from memory, so `FromStream` throws `PlatformNotSupportedException`, and its `Play` returns false even when it plays.
- `Keyboard.IsKeyDown`, `IsCapsLockOn`, and `IsNumLockOn` ask about the keyboard outside a key event, and `Mouse.Position` says where the pointer is on the screen.
- `BusyCursor` and `WindowDisabler` last until they are disposed, as in `using (new BusyCursor()) { ... }`: the busy cursor, which nests, and every top-level window disabled but one, such as a progress window that doesn't block.
- `Display.All`, `Primary`, `FromWindow`, and `FromPoint` describe the displays, like WinForms' `Screen`, with each one's `Bounds`, `WorkArea`, and `ScaleFactor`.
- `Application.SetAppearance` shows the application light, dark, or as the system is, which on Windows it otherwise doesn't follow, and `SystemSettings.Appearance` says whether the system is dark.

Utilities .NET has already, such as timers, processes, and the user's name, aren't bound.

## Web views

`WebView` shows pages with the system's browser engine: Edge's WebView2 on Windows, WebKit on macOS, and WebKitGTK on Linux, whose pages screen readers read as in a browser. An application sets `<WxKitWebView>true</WxKitWebView>`, which becomes a runtime switch the constructor checks, and on Linux gives it the shared library built with the web view and links WebKitGTK when it publishes with Native AOT. `WebView.IsAvailable` says whether the system has the engine, which on Windows is the WebView2 runtime.

- `Navigate`, `NavigateToString`, and `Source` show pages, and `Navigating`, which a handler can cancel, `Navigated`, `Loaded`, and `NavigationFailed` say how it goes.
- An address is a `Uri`, as `Source`, an event's `Url`, and a `HyperlinkCtrl`'s are, and null where there is none. Text from the engine that isn't an absolute address is a relative `Uri` holding the text, and text that can't be a `Uri` at all is null rather than an exception. A constructor and `Navigate` take an address as text too, as `HttpClient` does, which goes to the engine as it is.
- `ExecuteScriptAsync` runs a script and gives its result as text, or throws `InvalidOperationException` when it fails. `GetPageSourceAsync`, `GetPageTextAsync`, `GetSelectedSourceAsync`, and `GetSelectedTextAsync` run scripts of their own through it, since wxWidgets' members run the event loop until the script answers. `AddScriptMessageHandler("name")` lets a page call `window.name.postMessage(text)`, which raises `ScriptMessageReceived`.
- On Windows, the engine starts after the control is created, and raises `Created` when it is ready. Pages and scripts given before then wait for it, but other members fail until then.
- Edge keeps its data, such as cookies, beside the executable unless told otherwise, so WxKit gives it `%LOCALAPPDATA%\<application>\WebView2`. `WebView.DataFolder` sets another.

## Simulated input

`UIActionSimulator` sends mouse and keyboard input as if the user gave it, for an application's tests of its user interface: `MouseMove`, `MouseClick`, `Char`, as in `Char((KeyCode)'S', KeyModifiers.Control)`, `Text`, and the rest. The input goes where the system sends real input, which must be a window that is shown and active, and arrives as the event loop runs. On macOS, the application needs permission to control the computer. [Testing](testing.md#real-input) describes how WxKit's own tests use it.

## Translations and layout direction

`Gettext._` and its plural and context forms mark and translate an application's strings, `Translations.Use` loads the catalogs for the user's language, and the build compiles and embeds the catalogs in the project's `po` folder. [Translating an application](../translating.md) covers all of it.

`Application.LayoutDirection` sets the direction that new windows with no parent, and message boxes with no window under them, lay out in. A window with a parent takes its parent's, and `Window.LayoutDirection` changes one window's. The default follows the UI locale, so an application whose language is a setting of its own, such as Hebrew on an English system, sets it. It decides the direction on Windows and Linux. On macOS, Cocoa takes it from the languages the application is localized in.

## Events

Each class exposes the events wxWidgets documents for it as standard .NET events:

```csharp
button.Click += OnClick;
frame.Closing += (sender, e) => {
	if (HasUnsavedChanges && e.CanCancel) e.Cancel = true;
};
```

Each event is an `EventHandler<T>`, where `T` is the WxKit class for the wxWidgets event, named as .NET names an event's arguments: wxCommandEvent is `CommandEventArgs` and wxCloseEvent is `CloseEventArgs`, so a handler takes `(object? sender, CloseEventArgs e)`. They all derive from `NativeEventArgs`, wxEvent's class, which derives from `EventArgs`, as .NET's conventions ask. wxEvent's own name would be `EventArgs`, which is `System.EventArgs`; `NativeEventArgs` says what sets it apart from the `EventArgs` WxKit makes itself, such as `DropEventArgs` and `ApplicationExceptionEventArgs`, which derive from `EventArgs` directly: it is an event wxWidgets sends, which only lasts while the handlers run, as a `NativeObject` wraps an object wxWidgets made. Event names come from the wxWidgets event macros, so `EVT_BUTTON` becomes `Click` and `EVT_CLOSE` becomes `Closing`, and a binding tweak names the ones that read badly. For an event a class doesn't expose, such as a child's that a panel handles for all of them, `Bind` and `Unbind` take any of the event types on `EventType`, with an optional id or id range, as in `frame.Bind(EventType.MenuItemClick, StandardId.Exit, (sender, e) => frame.Close())`. An event type is named for the event it is: the class's name and the event's, as `EventType.ButtonClick` is what `Button.Click` handles and `EventType.TimerTick` what `Timer.Tick` does. `Window`'s and `TopLevelWindow`'s events, which every window or every frame and dialog has, keep their own names, as `EventType.MouseMoved` and `EventType.Closing` do, as does an event that several unrelated classes send, such as `EventType.TextChanged`. An event type that no class has an event for is named for its wxWidgets constant, as `EventType.UpdateUI` is for wxEVT_UPDATE_UI.

The first handler for an event type and id range binds one functor in the shim, and later handlers join its list on the managed side. The functor is never unbound: with an empty list, it skips each event, and it's released when wxWidgets destroys the object. That costs at most one idle functor for each event a program ever handled.

### Event objects

An event object, a `NativeEventArgs`, only exists while its handlers run. Once they return, every member throws `ObjectDisposedException`, so copy what you need before the first `await`.

A handler consumes its event, as in wxWidgets. Call `e.Skip()` to let wxWidgets keep processing it, which some events need. For example, a key-down handler that doesn't call `Skip` keeps the key from the text control. The close event is the exception. In wxWidgets, a window only closes if its close handler destroys it or skips the event. In WxKit, `Closing` works like `FormClosing` in Windows Forms: the window closes once the handlers return, unless one sets `e.Cancel` to true. `Cancel` takes the place of `Veto` and `Allow` on every event that has them.

### Exceptions in handlers

An exception can't unwind through wxWidgets, so WxKit catches every exception that an event handler, a posted action, an `await` continuation, or an override throws, and raises `Application.UnhandledException`. A handler of that event can set `Handled` on its `ApplicationExceptionEventArgs`, and the application keeps running. If nothing does, the event loop ends, and `Application.Run` rethrows the exception with its original stack trace. An exception from `OnInit`, or from the action given to `Run`, ends the application and is rethrown from `Run` directly.

### Failed assertions

wxWidgets checks how it is called, and a check that fails, such as for an index out of range, raises `Application.AssertFailed`, on the thread it failed on, with the file, line, function, condition, and message. wxWidgets then goes on as best it can, often by doing nothing. Unless a handler sets `Handled`, the failure is written to `Trace`, and an attached debugger breaks, so a mistake shows while you develop, and a user never sees a dialog for it.

## Threading

wxWidgets is single threaded. Every window must be created and used on the thread that runs the event loop.

- Every member of a WxKit object checks that it's on the GUI thread, and throws `InvalidOperationException` if not, or if no application is running. `Application.IsGuiThread` says whether the caller is on it. A few members also work before the application runs, such as `Application.LayoutDirection`, `Translations.Use`, and `SingleInstanceChecker`.
- `Application.Post` runs an action on the GUI thread later, through `wxApp::CallAfter`. It can be called from any thread while the application runs.
- `Application.Run` installs a `SynchronizationContext`, so `await` in a handler resumes on the GUI thread, as in Windows Forms and WPF.
- `DisposedToken`, on every window, menu, and timer, is a `CancellationToken` canceled as wxWidgets destroys the object, just before `Disposed` is raised. An `async` handler gives it to the work it awaits, so the work stops when its window goes, such as a frame closed while it loads a file, rather than finishing and then using the window, which would throw `ObjectDisposedException`. The `OperationCanceledException` that ends the handler then is not reported to `Application.UnhandledException`, since the work was only for that window. WxKit knows the token by its source, which it keeps a weak reference to, so the exception for a token linked to it, or one that wraps it, is reported as any other.
- `ProgressDialog.RunAsync` shows a progress dialog while asynchronous work runs and closes it when the work ends, as .NET's asynchronous APIs would have it: the work reports through `IProgress<ProgressUpdate>`, from any thread, and is canceled through a token, which the dialog's Cancel button, the dialog or its parent being destroyed, or the caller's own token cancels. It returns false when the work was canceled. wxWidgets notes the Cancel button but only says so when asked, so a timer asks every 100 ms.

On macOS, the GUI thread must be the process's main thread, so `Application.Run` throws `InvalidOperationException` when called from another thread. Call it from `Main`.

On Windows, the GUI thread must be a single-threaded apartment, because OLE, which the clipboard, drag and drop, and accessibility use, only works in one. .NET starts `Main` in the multithreaded apartment unless it's marked `[STAThread]`, which top-level statements can't be. So when `Application.Run` is called on a thread that isn't a single-threaded apartment, it runs the event loop on a new thread that is, and waits for it to end.

## The application object

`Application.Run(Action)` creates the shim's `wxApp` subclass, runs the action inside `OnInit`, and runs the event loop until the last top-level window closes, or until `Application.Exit` is called. It returns the exit code. An application can instead derive from `Application`, override `OnInit`, which returns false to end without running the event loop, and call `new MyApp().Run()`. `Application.Current` is the running application, and `Application.WxWidgetsVersion` is the version of wxWidgets that WxKit is built with.

`Application` isn't an `EvtHandler`, but wxWidgets sends `wxEVT_QUERY_END_SESSION` and `wxEVT_END_SESSION` to its application object only, so `EventType` has neither, as a window it was bound on would never get it. The shim's application class binds both and calls .NET through one `wxk_AppSessionCallback`, which raises `Application.SessionEnding` and `Application.SessionEnded` on the GUI thread, with `IsLoggingOff`, and for `SessionEnding`, `Cancel` and `Handled`. Its answer says whether to veto and whether to skip to wxWidgets' own handler, `wxApp::OnQueryEndSession` or `OnEndSession`, which runs unless a handler sets `Cancel` or `Handled`. On Windows, wxWidgets asks for `WM_QUERYENDSESSION`, once for all the top-level windows, and its own handler closes every top-level window with `Close(false)`, hidden ones too, so a window whose `Closing` handler cancels, such as a dialog kept hidden for reuse, keeps the session from ending. An application that saves its work for next time without asking sets `Handled`. For `WM_ENDSESSION`, wxWidgets' handler calls `OnExit`, cleans up, and ends the process with `exit`, so `Application.Run` doesn't return. On macOS, wxWidgets raises both from `applicationShouldTerminate:`, `applicationWillTerminate:`, and the Quit Apple event, `IsLoggingOff` is false, and its handlers close only the first top-level window. wxGTK doesn't take part in the desktop's session management, so neither is raised on Linux.

## Nullability and documentation comments

Every public API carries nullable annotations. The wxWidgets documentation rarely says whether a pointer can be null, so the generator assumes it can't, and binding tweaks mark the exceptions, such as parent windows and `FindWindow` results.

The generator turns the brief description of each class and member in the wxWidgets interface headers into an XML documentation comment, with C++ names rewritten to WxKit names. Each type's comment also names its wxWidgets class and links to its page in the wxWidgets reference, which keeps the detailed descriptions, since they refer to C++ names and macros throughout.

## The raw interop layer

`WxKit.Interop.WxKitNative` declares every shim function, one to one, and it is internal, with the handle types its functions take. It was public in 0.1, as an escape hatch for anything the managed API doesn't wrap yet, but nothing public gave the native object a call needs, so it could reach only what takes none, and it made every shim function part of the API. Something the managed API doesn't wrap is a reason to wrap it.
