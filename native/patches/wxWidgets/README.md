# wxWidgets patches

Fixes WxKit applies to the wxWidgets it pins, `v3.4.0`, until a wxWidgets release it moves to has them. `scripts/patch-wxwidgets.ps1` applies them, which `scripts/build-native.ps1`, `scripts/test-sanitizers.ps1`, and CI run first. Each named after a pull request to wxWidgets is also that pull request.

- `27534-msw-resource-instance.patch` lets wxMSW load its resources from a module other than `wxGetInstance()`. Its windows then belong to the application's executable, whose name screen readers know the application by, while its cursors and icons come from `wxkitnative.dll`.
- `27550-msw-progress-dialog-wait.patch` keeps wxMSW's progress dialog from blocking the GUI thread as it closes, and from crashing when it closes as the application exits.
- `27551-busyinfo-parent-destroyed.patch` lets a busy info outlive its parent window, which destroys the window it shows.
- `27552-frame-menubar-destroyed.patch` makes a frame forget its menu bar once that is destroyed.
- `27553-static-box-sizer-box-destroyed.patch` makes a static box sizer lay out as a box sizer once its box is destroyed.
- `27557-msw-notebook-focus.patch` keeps wxMSW and wxGTK from moving the focus into a notebook's page when the page changes, unless the focus was in the notebook.
- `27558-msw-listbox-keep-scroll.patch` keeps a wxMSW list box scrolled as it was, and its caret where it was, when an item is renamed or deleted.
- `27559-msw-choice-dismiss-focus.patch` keeps wxMSW from moving the focus to a combo box or choice whose closed list is dismissed.
- `27560-msw-textctrl-same-long-value.patch` keeps the insertion point and the scroll position of a wxMSW text control set to the long text it has.
- `27561-msw-textctrl-setstyle-selection.patch` keeps a backward selection in a wxMSW rich text control whose font is set.
- `27562-msw-textctrl-align-rich.patch` aligns a wxMSW rich text control without recreating it, which lost its focus, selection, and styles.
- `27563-msw-native-accessible-name.patch` names a wxMSW control that has an accessible object of its own, such as a rich text control, a hyperlink, or a calendar, through MSAA's dynamic annotation, so the name no longer replaces that object, which lost a rich text control's role and value and the others' children.
- `27564-msw-richedit-modified.patch` keeps a wxMSW rich text control from reporting itself modified when it's created, or when its font or text color is set, and a wxGTK multi-line one when its font is set.
- `27565-msw-richedit-text-limit.patch` keeps a wxMSW multi-line text control from losing the character typed when it holds 32,767 characters.
- `27566-msw-tooltip-delays.patch` keeps the tooltip autopop and reshow delays wxMSW is given before any window has a tooltip.
- `27567-msw-richedit-wrap.patch` turns the wrapping of a wxMSW rich text control on and off when `wxTE_DONTWRAP` changes, without recreating it. Its test is put after 27565's, which it would otherwise conflict with.
- `27569-msw-richedit-getrange.patch` makes `GetRange()` of a wxMSW rich text control read only the range, rather than allocating room for the whole text and going through all of it for its length.
- `27570-msw-richedit-plain-drop.patch` adds `wxTextCtrl::AcceptOnlyPlainText()`, which makes a wxMSW rich text control insert only the plain text of what is pasted or dropped into it, and refuse data with no text. It leaves out the pull request's documentation in `interface/wx/textctrl.h`: the generator reads that header, and CI runs it on wxWidgets unpatched, so `TextCtrl.AcceptOnlyPlainText` is written by hand.
- `27576-msw-idle-after-pending.patch` makes wxMSW's event loop generate idle events after the events queued with `CallAfter()` or `QueueEvent()`, which it skipped until a native message came.
- `27588-osx-remove-missing-menu-item.patch` keeps wxOSX from removing a menu item that isn't in its native menu any more, as the items of the menu used as the Window menu aren't.
- `27589-msw-no-add-to-recent.patch` adds `wxFD_NO_ADD_TO_RECENT` and `wxDD_NO_ADD_TO_RECENT`, which keep wxMSW's file and directory dialogs from adding what is chosen in them to the documents Windows lists as recently used. Like 27570, it leaves out the pull request's documentation, in `interface/wx/filedlg.h` and `interface/wx/dirdlg.h`, so `FileDialogStyle.NoAddToRecent` and `DirDialogStyle.NoAddToRecent` come from tweaks in `Tweaks/Dialogs.cs` that give their value, which the shim's checks compare with the patched headers.

To add one, make the fix on a branch of a wxWidgets fork from its `master`, open the pull request, and export the commit with `git format-patch -1 <branch> --stdout --no-signature` to `<pull request number>-<branch>.patch` here, without the author's email. Check that it applies to the pinned wxWidgets with `git -C native/wxWidgets apply --check`, and list it above.

When WxKit moves to a wxWidgets release, the script fails on each patch that release has, since it no longer applies. Delete each of those, and its line above.
