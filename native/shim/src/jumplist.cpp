#include "shim.h"

#ifdef __WXMSW__
	#include <wx/msw/wrapshl.h>
	#include <wx/taskbarbutton.h>
#endif

namespace {

#ifdef __WXMSW__
wxString Text(const char16_t* text, int32_t offset, int32_t length) {
	return length > 0 ? wxk::FromUtf16(text + offset, static_cast<size_t>(length)) : wxString();
}

wxTaskBarJumpListItem* MakeItem(const wxk_JumpListItem& item, const char16_t* text) {
	const auto type = item.type == WXK_JUMP_LIST_SEPARATOR ? wxTASKBAR_JUMP_LIST_SEPARATOR : item.type == WXK_JUMP_LIST_FILE ? wxTASKBAR_JUMP_LIST_DESTINATION : wxTASKBAR_JUMP_LIST_TASK;
	return new wxTaskBarJumpListItem(nullptr, type, Text(text, item.title, item.titleLength), Text(text, item.path, item.pathLength), Text(text, item.arguments, item.argumentsLength), Text(text, item.tooltip, item.tooltipLength), Text(text, item.iconPath, item.iconPathLength), item.iconIndex);
}
#endif

} // namespace

WXK_FUNCTION(uint8_t) wxk_JumpList_Set(const char16_t* text, const wxk_JumpListItem* items, size_t itemCount, const int32_t* categoryTitles, size_t categoryCount, uint32_t flags) noexcept {
	return wxk::Guard<uint8_t>(0, [&]() -> uint8_t {
#ifdef __WXMSW__
		// The list is the system's, which replacing it commits, so the object is only for the call.
		// wxWidgets commits the whole list when a task or its title changes, but not when the known
		// categories are shown, so they come first, and setting the tasks' title commits it last.
		wxTaskBarJumpList list;
		list.ShowRecentCategory((flags & WXK_JUMP_LIST_SHOW_RECENT) != 0);
		list.ShowFrequentCategory((flags & WXK_JUMP_LIST_SHOW_FREQUENT) != 0);
		std::vector<wxTaskBarJumpListCategory*> categories;
		for (size_t index = 0; index < categoryCount; index++) categories.push_back(new wxTaskBarJumpListCategory(nullptr, Text(text, categoryTitles[index * 2], categoryTitles[index * 2 + 1])));
		for (size_t index = 0; index < itemCount; index++) {
			const wxk_JumpListItem& item = items[index];
			if (item.category < 0) list.GetTasks().Append(MakeItem(item, text));
			else if (static_cast<size_t>(item.category) < categories.size()) categories[static_cast<size_t>(item.category)]->Append(MakeItem(item, text));
		}
		for (wxTaskBarJumpListCategory* category : categories) list.AddCustomCategory(category);
		list.GetTasks().SetTitle(list.GetTasks().GetTitle());
		return 1;
#else
		(void)text;
		(void)items;
		(void)itemCount;
		(void)categoryTitles;
		(void)categoryCount;
		(void)flags;
		return 0;
#endif
	});
}

WXK_FUNCTION(void) wxk_JumpList_AddToRecent(const char16_t* path, size_t pathLength) noexcept {
	wxk::Guard([&] {
#ifdef __WXMSW__
		const wxString file = wxk::FromUtf16(path, pathLength);
		::SHAddToRecentDocs(SHARD_PATHW, file.wc_str());
#else
		(void)path;
		(void)pathLength;
#endif
	});
}
