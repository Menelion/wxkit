#pragma once

#include <stddef.h>
#include <stdint.h>

#if defined(WXK_BUILDING_SHARED) && defined(_WIN32)
	#define WXK_API __declspec(dllexport)
#elif defined(WXK_BUILDING_SHARED)
	#define WXK_API __attribute__((visibility("default")))
#else
	#define WXK_API
#endif

#ifdef __cplusplus
	#define WXK_EXTERN extern "C"
	#define WXK_NOEXCEPT noexcept
#else
	#define WXK_EXTERN
	#define WXK_NOEXCEPT
#endif

#define WXK_FUNCTION(type) WXK_EXTERN WXK_API type

// A handle is the object's address; wxObject, wxEvtHandler, and wxWindow share it as primary bases.
typedef struct wxk_Object wxk_Object;
typedef intptr_t wxk_ItemId;
typedef struct wxk_EvtHandler wxk_EvtHandler;
typedef struct wxk_Window wxk_Window;
typedef struct wxk_Sizer wxk_Sizer;
typedef struct wxk_DataViewColumn wxk_DataViewColumn;
typedef struct wxk_ToolBarTool wxk_ToolBarTool;
typedef struct wxk_Menu wxk_Menu;
typedef struct wxk_MenuItem wxk_MenuItem;
typedef struct wxk_Event wxk_Event;
typedef struct wxk_ClassInfo wxk_ClassInfo;
// The window it is given to owns it.
typedef struct wxk_Accessible wxk_Accessible;

// length UTF-16 units follow in the same block. Free with wxk_String_Free.
typedef struct wxk_String {
	size_t length;
} wxk_String;

// Free with wxk_Numbers_Free.
typedef struct wxk_Numbers wxk_Numbers;

// Free with wxk_StringArray_Free.
typedef struct wxk_StringArray wxk_StringArray;

// Free with wxk_WindowList_Free.
typedef struct wxk_WindowList wxk_WindowList;

// Free with wxk_Variant_Free.
typedef struct wxk_Variant wxk_Variant;

// Free with wxk_VariantList_Free.
typedef struct wxk_VariantList wxk_VariantList;

// Any other type reads as WXK_VARIANT_STRING.
typedef enum wxk_VariantType {
	WXK_VARIANT_NULL = 0,
	WXK_VARIANT_STRING = 1,
	WXK_VARIANT_BOOL = 2,
	WXK_VARIANT_LONG = 3,
	WXK_VARIANT_DOUBLE = 4,
	WXK_VARIANT_BITMAP = 5,
	WXK_VARIANT_ICON = 6,
	WXK_VARIANT_ICON_TEXT = 7
} wxk_VariantType;

// Reference counted.
typedef struct wxk_DataViewModel wxk_DataViewModel;

typedef struct wxk_DataViewItems wxk_DataViewItems;

// The wxDataViewItemAttr a model fills in with a cell's look.
typedef struct wxk_DataViewItemAttr wxk_DataViewItemAttr;

typedef struct wxk_ClipboardContent wxk_ClipboardContent;

typedef enum wxk_ClipboardFormat {
	WXK_CLIPBOARD_TEXT = 0,
	WXK_CLIPBOARD_BITMAP = 1,
	WXK_CLIPBOARD_FILES = 2,
	WXK_CLIPBOARD_HTML = 3
} wxk_ClipboardFormat;

typedef struct wxk_Point {
	int32_t x;
	int32_t y;
} wxk_Point;

typedef struct wxk_Size {
	int32_t width;
	int32_t height;
} wxk_Size;

typedef struct wxk_GridPosition {
	int32_t row;
	int32_t column;
} wxk_GridPosition;

typedef struct wxk_GridSpan {
	int32_t rows;
	int32_t columns;
} wxk_GridSpan;

typedef struct wxk_Point2D {
	double x;
	double y;
} wxk_Point2D;

typedef struct wxk_Rect2D {
	double x;
	double y;
	double width;
	double height;
} wxk_Rect2D;

typedef struct wxk_Rect {
	int32_t x;
	int32_t y;
	int32_t width;
	int32_t height;
} wxk_Rect;

// valid is 0 for wxNullColour.
typedef struct wxk_Colour {
	uint8_t red;
	uint8_t green;
	uint8_t blue;
	uint8_t alpha;
	uint8_t valid;
} wxk_Colour;

// Local time. month is 1 to 12. valid is 0 for wxInvalidDateTime.
typedef struct wxk_DateTime {
	int32_t year;
	int32_t month;
	int32_t day;
	int32_t hour;
	int32_t minute;
	int32_t second;
	int32_t millisecond;
	uint8_t valid;
} wxk_DateTime;

typedef uint8_t (*wxk_AppInitCallback)(void* userdata);
typedef uint8_t (*wxk_ValidateCallback)(void* userdata, wxk_Window* window, wxk_Window* parent);
typedef uint8_t (*wxk_TransferCallback)(void* userdata, wxk_Window* window);
typedef void (*wxk_Callback)(void* userdata);
typedef void (*wxk_EventCallback)(void* userdata, wxk_Event* event);

// Returns the exit code, or -1 when wxWidgets could not start.
WXK_FUNCTION(int32_t) wxk_App_Run(wxk_AppInitCallback onInit, void* userdata) WXK_NOEXCEPT;
WXK_FUNCTION(uint8_t) wxk_App_CanRunOnThisThread(void) WXK_NOEXCEPT;

// Safe from any thread. Returns 0 when no application is running.
WXK_FUNCTION(uint8_t) wxk_App_CallAfter(wxk_Callback callback, void* userdata) WXK_NOEXCEPT;

WXK_FUNCTION(void) wxk_App_ExitMainLoop(void) WXK_NOEXCEPT;

// Called on the failing thread. The callback frees the strings.
typedef void (*wxk_AssertCallback)(wxk_String* file, int32_t line, wxk_String* function, wxk_String* condition, wxk_String* message);
// Null sends failed assertions to the debug output.
WXK_FUNCTION(void) wxk_App_SetAssertCallback(wxk_AssertCallback callback) WXK_NOEXCEPT;

// A wxLayoutDirection. wxLayout_Default follows the UI locale.
WXK_FUNCTION(void) wxk_App_SetLayoutDirection(int32_t direction) WXK_NOEXCEPT;

#define WXK_APP_REQUEST_OPEN_FILES 0
#define WXK_APP_REQUEST_PRINT_FILES 1
#define WXK_APP_REQUEST_OPEN_URL 2
#define WXK_APP_REQUEST_NEW_FILE 3
#define WXK_APP_REQUEST_REOPEN 4
// The callback frees the strings. Returns whether it handled a reopen.
typedef uint8_t (*wxk_AppRequestCallback)(int32_t kind, wxk_String** items, int32_t count);
WXK_FUNCTION(void) wxk_App_SetRequestCallback(wxk_AppRequestCallback callback) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_App_SetAutomaticTabbing(uint8_t enable) WXK_NOEXCEPT;

#define WXK_APP_SESSION_QUERY_END 0
#define WXK_APP_SESSION_END 1
#define WXK_APP_SESSION_VETO 1
#define WXK_APP_SESSION_HANDLED 2
// For wxEVT_QUERY_END_SESSION and wxEVT_END_SESSION, which wxWidgets sends to the application
// object. Returns WXK_APP_SESSION_VETO, WXK_APP_SESSION_HANDLED, both, or 0 to leave the event
// to wxWidgets' own handler.
typedef uint8_t (*wxk_AppSessionCallback)(int32_t kind, uint8_t canVeto, uint8_t loggingOff);
WXK_FUNCTION(void) wxk_App_SetSessionCallback(wxk_AppSessionCallback callback) WXK_NOEXCEPT;

#define WXK_APP_NAME 0
#define WXK_APP_DISPLAY_NAME 1
#define WXK_APP_VENDOR_NAME 2
#define WXK_APP_VENDOR_DISPLAY_NAME 3
#define WXK_APP_ID 4
// Empty restores wxWidgets' default.
WXK_FUNCTION(void) wxk_App_SetName(int32_t kind, const char16_t* name, size_t nameLength) WXK_NOEXCEPT;
WXK_FUNCTION(wxk_String*) wxk_App_GetName(int32_t kind) WXK_NOEXCEPT;

#define WXK_JUMP_LIST_TASK 0
#define WXK_JUMP_LIST_SEPARATOR 1
#define WXK_JUMP_LIST_FILE 2
#define WXK_JUMP_LIST_SHOW_RECENT 1
#define WXK_JUMP_LIST_SHOW_FREQUENT 2
// category -1 is the tasks. Strings are offset and length pairs into the text.
typedef struct wxk_JumpListItem {
	int32_t category;
	int32_t type;
	int32_t iconIndex;
	int32_t title;
	int32_t titleLength;
	int32_t path;
	int32_t pathLength;
	int32_t arguments;
	int32_t argumentsLength;
	int32_t tooltip;
	int32_t tooltipLength;
	int32_t iconPath;
	int32_t iconPathLength;
} wxk_JumpListItem;
// categoryTitles are offset and length pairs into text. Returns 0 off Windows.
WXK_FUNCTION(uint8_t) wxk_JumpList_Set(const char16_t* text, const wxk_JumpListItem* items, size_t itemCount, const int32_t* categoryTitles, size_t categoryCount, uint32_t flags) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_JumpList_AddToRecent(const char16_t* path, size_t pathLength) WXK_NOEXCEPT;

// SaveGeometry returns null when it can't.
WXK_FUNCTION(wxk_String*) wxk_TopLevelWindow_SaveGeometry(wxk_Window* window) WXK_NOEXCEPT;
WXK_FUNCTION(uint8_t) wxk_TopLevelWindow_RestoreGeometry(wxk_Window* window, const char16_t* text, size_t textLength) WXK_NOEXCEPT;

// On failure, error gets what wxWidgets logged.
WXK_FUNCTION(uint8_t) wxk_XmlResource_Load(const char16_t* name, size_t nameLength, const uint8_t* xml, size_t xmlLength, wxk_String** error) WXK_NOEXCEPT;
WXK_FUNCTION(uint8_t) wxk_XmlResource_Unload(const char16_t* name, size_t nameLength) WXK_NOEXCEPT;
WXK_FUNCTION(wxk_Object*) wxk_XmlResource_LoadObject(wxk_Window* parent, const char16_t* name, size_t nameLength, wxk_String** error) WXK_NOEXCEPT;
// For when wxWidgets has deleted its resources, as it does when the application ends.
WXK_FUNCTION(void) wxk_XmlResource_Forget(void) WXK_NOEXCEPT;
WXK_FUNCTION(int32_t) wxk_XmlResource_GetId(const char16_t* name, size_t nameLength) WXK_NOEXCEPT;

// An icon bundle holds an icon in several sizes. The functions that return one return a copy, which
// wxk_Object_Free frees, and GetIcon returns a copy of an icon in it.
WXK_FUNCTION(wxk_Object*) wxk_IconBundle_FromFile(const char16_t* path, size_t pathLength, int32_t type) WXK_NOEXCEPT;
WXK_FUNCTION(size_t) wxk_IconBundle_GetCount(wxk_Object* bundle) WXK_NOEXCEPT;
WXK_FUNCTION(wxk_Object*) wxk_IconBundle_GetIcon(wxk_Object* bundle, size_t index) WXK_NOEXCEPT;
WXK_FUNCTION(wxk_Object*) wxk_TopLevelWindow_GetIcons(wxk_Window* window) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_TopLevelWindow_SetIcons(wxk_Window* window, wxk_Object** icons, size_t count) WXK_NOEXCEPT;
WXK_FUNCTION(wxk_Object*) wxk_ArtProvider_GetIconBundle(const char16_t* id, size_t idLength, const char16_t* client, size_t clientLength) WXK_NOEXCEPT;

// The adaptor's callbacks get its userdata, and add is 1 for the add button and 0 for the remove
// one. onFree runs when the control deletes the adaptor. SetAdaptor names the buttons Add and Remove.
WXK_FUNCTION(void) wxk_AddRemoveCtrl_SetCallbacks(uint8_t (*can)(void* userdata, uint8_t add), void (*act)(void* userdata, uint8_t add), void (*onFree)(void* userdata)) WXK_NOEXCEPT;
WXK_FUNCTION(uint8_t) wxk_AddRemoveCtrl_SetAdaptor(wxk_Window* control, wxk_Window* items, void* userdata) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_AddRemoveCtrl_SetButtonsToolTips(wxk_Window* control, const char16_t* add, size_t addLength, const char16_t* remove, size_t removeLength) WXK_NOEXCEPT;

// GetUnavailableReason returns null when the store can be used. Save, Load, and Delete set error to
// what wxWidgets logged when they fail for a reason other than nothing being saved.
WXK_FUNCTION(wxk_String*) wxk_SecretStore_GetUnavailableReason(void) WXK_NOEXCEPT;
WXK_FUNCTION(uint8_t) wxk_SecretStore_Save(const char16_t* service, size_t serviceLength, const char16_t* user, size_t userLength, const char16_t* secret, size_t secretLength, wxk_String** error) WXK_NOEXCEPT;
WXK_FUNCTION(uint8_t) wxk_SecretStore_Load(const char16_t* service, size_t serviceLength, wxk_String** user, wxk_String** secret, wxk_String** error) WXK_NOEXCEPT;
WXK_FUNCTION(uint8_t) wxk_SecretStore_Delete(const char16_t* service, size_t serviceLength, wxk_String** error) WXK_NOEXCEPT;

WXK_FUNCTION(wxk_String*) wxk_Version_GetString(void) WXK_NOEXCEPT;

// onDestroy(userdata) runs after the handler's destructor and the release of its bindings.
WXK_FUNCTION(uint8_t) wxk_EvtHandler_Track(wxk_EvtHandler* handler, wxk_Callback onDestroy, void* userdata) WXK_NOEXCEPT;

WXK_FUNCTION(void) wxk_ProgressDialog_WatchParent(wxk_Window* dialog) WXK_NOEXCEPT;

WXK_FUNCTION(const wxk_ClassInfo*) wxk_Object_GetClassInfo(wxk_Object* object) WXK_NOEXCEPT;

WXK_FUNCTION(void) wxk_Object_Free(wxk_Object* object) WXK_NOEXCEPT;

WXK_FUNCTION(wxk_String*) wxk_ClassInfo_GetClassName(const wxk_ClassInfo* info) WXK_NOEXCEPT;

// Null for wxObject.
WXK_FUNCTION(const wxk_ClassInfo*) wxk_ClassInfo_GetBaseClass(const wxk_ClassInfo* info) WXK_NOEXCEPT;

// An id of -1 means any. onFree(userdata) runs when wxWidgets releases the binding.
WXK_FUNCTION(uint8_t) wxk_EvtHandler_Bind(wxk_EvtHandler* handler, int32_t eventType, int32_t id, int32_t lastId, wxk_EventCallback callback, void* userdata, wxk_Callback onFree) WXK_NOEXCEPT;

WXK_FUNCTION(void) wxk_CloseEvent_Veto(wxk_Event* event, uint8_t veto) WXK_NOEXCEPT;

// Free with wxk_StringArray_Free.
WXK_FUNCTION(wxk_StringArray*) wxk_DropFilesEvent_GetFiles(wxk_Event* event) WXK_NOEXCEPT;

WXK_FUNCTION(void) wxk_String_Free(wxk_String* text) WXK_NOEXCEPT;

// The shim frees it.
WXK_FUNCTION(wxk_String*) wxk_String_new(const char16_t* text, size_t textLength) WXK_NOEXCEPT;

WXK_FUNCTION(size_t) wxk_Numbers_GetCount(const wxk_Numbers* numbers) WXK_NOEXCEPT;
// values has room for every number.
WXK_FUNCTION(void) wxk_Numbers_CopyTo(const wxk_Numbers* numbers, int64_t* values) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_Numbers_Free(wxk_Numbers* numbers) WXK_NOEXCEPT;

WXK_FUNCTION(wxk_StringArray*) wxk_StringArray_new(void) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_StringArray_Add(wxk_StringArray* array, const char16_t* text, size_t textLength) WXK_NOEXCEPT;
WXK_FUNCTION(size_t) wxk_StringArray_GetCount(const wxk_StringArray* array) WXK_NOEXCEPT;
WXK_FUNCTION(wxk_String*) wxk_StringArray_Item(const wxk_StringArray* array, size_t index) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_StringArray_Free(wxk_StringArray* array) WXK_NOEXCEPT;

WXK_FUNCTION(size_t) wxk_WindowList_GetCount(const wxk_WindowList* list) WXK_NOEXCEPT;
WXK_FUNCTION(wxk_Window*) wxk_WindowList_Item(const wxk_WindowList* list, size_t index) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_WindowList_Free(wxk_WindowList* list) WXK_NOEXCEPT;

WXK_FUNCTION(void) wxk_Bytes_Free(uint8_t* bytes) WXK_NOEXCEPT;

WXK_FUNCTION(wxk_Variant*) wxk_Variant_new(void) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_Variant_Free(wxk_Variant* variant) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_Variant_SetNull(wxk_Variant* variant) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_Variant_SetString(wxk_Variant* variant, const char16_t* text, size_t textLength) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_Variant_SetBool(wxk_Variant* variant, uint8_t value) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_Variant_SetLong(wxk_Variant* variant, int64_t value) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_Variant_SetDouble(wxk_Variant* variant, double value) WXK_NOEXCEPT;
// Returns 0 for anything but a bitmap, an icon, or a wxDataViewIconText.
WXK_FUNCTION(uint8_t) wxk_Variant_SetObject(wxk_Variant* variant, wxk_Object* value) WXK_NOEXCEPT;
// A wxk_VariantType.
WXK_FUNCTION(int32_t) wxk_Variant_GetType(const wxk_Variant* variant) WXK_NOEXCEPT;
WXK_FUNCTION(wxk_String*) wxk_Variant_GetString(const wxk_Variant* variant) WXK_NOEXCEPT;
WXK_FUNCTION(uint8_t) wxk_Variant_GetBool(const wxk_Variant* variant) WXK_NOEXCEPT;
WXK_FUNCTION(int64_t) wxk_Variant_GetLong(const wxk_Variant* variant) WXK_NOEXCEPT;
WXK_FUNCTION(double) wxk_Variant_GetDouble(const wxk_Variant* variant) WXK_NOEXCEPT;
// Free with wxk_Object_Free.
WXK_FUNCTION(wxk_Object*) wxk_Variant_GetObject(const wxk_Variant* variant) WXK_NOEXCEPT;
WXK_FUNCTION(wxk_VariantList*) wxk_VariantList_new(void) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_VariantList_Add(wxk_VariantList* list, const wxk_Variant* value) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_VariantList_Free(wxk_VariantList* list) WXK_NOEXCEPT;

WXK_FUNCTION(void*) wxk_Window_GetHandle(wxk_Window* window) WXK_NOEXCEPT;
// Null when the context has none.
WXK_FUNCTION(void*) wxk_DC_GetHandle(wxk_Object* dc) WXK_NOEXCEPT;

// retain and release run as windows take and drop copies, and onFree after the last.
WXK_FUNCTION(wxk_Object*) wxk_ManagedValidator_new(wxk_ValidateCallback validate, wxk_TransferCallback toWindow, wxk_TransferCallback fromWindow, wxk_Callback retain, wxk_Callback release, wxk_Callback onFree, void* userdata) WXK_NOEXCEPT;
// Null removes the window's validator.
WXK_FUNCTION(void) wxk_Window_SetValidator(wxk_Window* window, wxk_Object* validator) WXK_NOEXCEPT;

// Null when there is none.
WXK_FUNCTION(wxk_MenuItem*) wxk_Menu_FindItemByLabel(wxk_Menu* menu, const char16_t* label, size_t labelLength) WXK_NOEXCEPT;
WXK_FUNCTION(uint8_t) wxk_Menu_HasItem(wxk_Menu* menu, const wxk_MenuItem* item, int32_t id) WXK_NOEXCEPT;
WXK_FUNCTION(uint8_t) wxk_Menu_IsPoppingUp(wxk_Menu* menu) WXK_NOEXCEPT;
// Only macOS has a Window menu: elsewhere it reads false and setting it does nothing.
WXK_FUNCTION(uint8_t) wxk_MenuBar_GetAutoWindowMenu(void) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_MenuBar_SetAutoWindowMenu(uint8_t enable) WXK_NOEXCEPT;

WXK_FUNCTION(wxk_String*) wxk_CredentialEntryDialog_GetUserName(wxk_Window* dialog) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_CredentialEntryDialog_SetUserName(wxk_Window* dialog, const char16_t* user, size_t userLength) WXK_NOEXCEPT;
WXK_FUNCTION(wxk_String*) wxk_CredentialEntryDialog_GetPassword(wxk_Window* dialog) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_CredentialEntryDialog_SetPassword(wxk_Window* dialog, const char16_t* password, size_t passwordLength) WXK_NOEXCEPT;

// part: 0 print to file, 1 selection, 2 current page, 3 page numbers, 4 help.
WXK_FUNCTION(uint8_t) wxk_PrintDialogData_GetEnable(wxk_Object* data, int32_t part) WXK_NOEXCEPT;

typedef struct wxk_RichToolTip wxk_RichToolTip;
typedef struct wxk_BusyInfo wxk_BusyInfo;
typedef struct wxk_AppProgressIndicator wxk_AppProgressIndicator;
WXK_FUNCTION(void) wxk_AppProgressIndicator_Pulse(wxk_AppProgressIndicator* indicator) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_RichToolTip_ShowForRect(wxk_RichToolTip* tip, wxk_Window* window, wxk_Rect rect) WXK_NOEXCEPT;
// An empty title, a null icon, unset colors, and a negative alpha are left out.
WXK_FUNCTION(wxk_BusyInfo*) wxk_BusyInfo_NewWithFlags(wxk_Window* parent, const char16_t* title, size_t titleLength, const char16_t* label, size_t labelLength, const wxk_Object* icon, wxk_Colour foreground, wxk_Colour background, int32_t alpha) WXK_NOEXCEPT;

typedef struct wxk_PreferencesEditor wxk_PreferencesEditor;

// Each gets the page's userdata. onFree runs once the editor deletes the page.
typedef struct wxk_PreferencesPageCallbacks {
	wxk_Window* (*createWindow)(void* userdata, wxk_Window* parent);
	void (*onFree)(void* userdata);
} wxk_PreferencesPageCallbacks;

WXK_FUNCTION(void) wxk_PreferencesPage_SetCallbacks(const wxk_PreferencesPageCallbacks* callbacks) WXK_NOEXCEPT;
WXK_FUNCTION(wxk_PreferencesEditor*) wxk_PreferencesEditor_New(const char16_t* title, size_t titleLength) WXK_NOEXCEPT;
// icon may be null. kind is a wxStockPreferencesPage::Kind.
WXK_FUNCTION(void) wxk_PreferencesEditor_AddPage(wxk_PreferencesEditor* editor, void* userdata, const char16_t* name, size_t nameLength, const wxk_Object* icon, const char16_t* symbol, size_t symbolLength) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_PreferencesEditor_AddStockPage(wxk_PreferencesEditor* editor, void* userdata, int32_t kind) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_PreferencesEditor_Show(wxk_PreferencesEditor* editor, wxk_Window* parent) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_PreferencesEditor_Dismiss(wxk_PreferencesEditor* editor) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_PreferencesEditor_Delete(wxk_PreferencesEditor* editor) WXK_NOEXCEPT;
WXK_FUNCTION(uint8_t) wxk_PreferencesEditor_ShouldApplyChangesImmediately(void) WXK_NOEXCEPT;
WXK_FUNCTION(uint8_t) wxk_PreferencesEditor_ShownModally(void) WXK_NOEXCEPT;

// Null when wxWidgets can't make one. An image's context draws into it when deleted.
WXK_FUNCTION(wxk_Object*) wxk_GraphicsContext_CreateForWindow(wxk_Window* window) WXK_NOEXCEPT;
WXK_FUNCTION(wxk_Object*) wxk_GraphicsContext_CreateForDC(wxk_Object* dc) WXK_NOEXCEPT;
WXK_FUNCTION(wxk_Object*) wxk_GraphicsContext_CreateForImage(wxk_Object* image) WXK_NOEXCEPT;
WXK_FUNCTION(wxk_Object*) wxk_GraphicsContext_CreateForMeasuring(void) WXK_NOEXCEPT;
WXK_FUNCTION(void*) wxk_GraphicsContext_GetNativeContext(wxk_Object* context) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_GraphicsContext_DrawLines(wxk_Object* context, const wxk_Point2D* points, size_t count, int32_t fillStyle) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_GraphicsContext_StrokeLines(wxk_Object* context, const wxk_Point2D* points, size_t count) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_GraphicsContext_StrokeLineSegments(wxk_Object* context, const wxk_Point2D* begins, const wxk_Point2D* ends, size_t count) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_GraphicsContext_GetTextExtent(wxk_Object* context, const char16_t* text, size_t textLength, double* width, double* height, double* descent, double* externalLeading) WXK_NOEXCEPT;
// Fills up to capacity widths, and returns how many there are.
WXK_FUNCTION(size_t) wxk_GraphicsContext_GetPartialTextExtents(wxk_Object* context, const char16_t* text, size_t textLength, double* widths, size_t capacity) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_GraphicsContext_GetSize(wxk_Object* context, double* width, double* height) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_GraphicsContext_GetDPI(wxk_Object* context, double* x, double* y) WXK_NOEXCEPT;
// A nonzero distance transforms a vector, without translation.
WXK_FUNCTION(wxk_Point2D) wxk_GraphicsMatrix_TransformPoint(const wxk_Object* matrix, wxk_Point2D point, uint8_t distance) WXK_NOEXCEPT;

// set flags which fields, and the face name and tabs, are given; colors use valid.
// Indents and tabs are in tenths of a millimeter.
typedef struct wxk_TextStyle {
	uint32_t set;
	wxk_Colour foreground;
	wxk_Colour background;
	wxk_Colour underlineColor;
	int32_t fontSize;
	int32_t fontWeight;
	int32_t fontStyle;
	int32_t underline;
	uint8_t strikethrough;
	int32_t alignment;
	int32_t leftIndent;
	int32_t leftSubIndent;
	int32_t rightIndent;
} wxk_TextStyle;

WXK_FUNCTION(uint8_t) wxk_TextCtrl_SetStyle(wxk_Window* control, int64_t start, int64_t end, const wxk_TextStyle* style, const char16_t* faceName, size_t faceNameLength, const int32_t* tabs, size_t tabCount) WXK_NOEXCEPT;
// An empty style resets the default style.
WXK_FUNCTION(uint8_t) wxk_TextCtrl_SetDefaultStyle(wxk_Window* control, const wxk_TextStyle* style, const char16_t* faceName, size_t faceNameLength, const int32_t* tabs, size_t tabCount) WXK_NOEXCEPT;
// A range for SetStyles, and the index of its style.
typedef struct wxk_TextStyleRange {
	int64_t start;
	int64_t end;
	uint32_t style;
} wxk_TextStyleRange;
// Styles ranges out of the undo history and the modified flag. faceNames holds each style's face
// name in turn, faceNameLengths[i] long, and tabs each style's tabs, tabCounts[i] of them.
WXK_FUNCTION(uint8_t) wxk_TextCtrl_SetStyles(wxk_Window* control, const wxk_TextStyleRange* ranges, size_t rangeCount, const wxk_TextStyle* styles, size_t styleCount, const char16_t* faceNames, const size_t* faceNameLengths, const int32_t* tabs, const size_t* tabCounts) WXK_NOEXCEPT;
// Puts a default tab stop every millimeters across every line. False where the platform can't.
WXK_FUNCTION(uint8_t) wxk_TextCtrl_SetDefaultTabInterval(wxk_Window* control, double millimeters) WXK_NOEXCEPT;
// Position -1 gives the default style. Fills up to tabCapacity tabs; tabCount gets how many.
WXK_FUNCTION(uint8_t) wxk_TextCtrl_GetStyle(wxk_Window* control, int64_t position, wxk_TextStyle* style, wxk_String** faceName, int32_t* tabs, size_t tabCapacity, size_t* tabCount) WXK_NOEXCEPT;
// Makes pastes and drops insert only plain text, or the richest format again. Does nothing where
// the platform has no rich text to refuse.
WXK_FUNCTION(void) wxk_TextCtrl_AcceptOnlyPlainText(wxk_Window* control, uint8_t only) WXK_NOEXCEPT;

WXK_FUNCTION(wxk_Window*) wxk_HyperlinkCtrl_Create(wxk_Window* parent, int32_t id, const char16_t* label, size_t labelLength, const char16_t* url, size_t urlLength, wxk_Point position, wxk_Size size, int64_t style) WXK_NOEXCEPT;

// The button is 0 for Yes, 1 for No, and 2 for Cancel.
WXK_FUNCTION(void) wxk_MessageDialog_SetLabel(wxk_Window* dialog, int32_t button, const char16_t* label, size_t labelLength) WXK_NOEXCEPT;

// In millimeters.
WXK_FUNCTION(wxk_Size) wxk_PrintData_GetPaperSize(wxk_Object* data) WXK_NOEXCEPT;

// Copies a cell's value into the variant, unless it's null. Returns 0 when there is no such cell.
WXK_FUNCTION(uint8_t) wxk_DataViewListCtrl_ReadValue(wxk_Window* list, wxk_Variant* value, int32_t row, int32_t column) WXK_NOEXCEPT;

// 1 when it printed, 0 when the user canceled, and -1 when it failed.
WXK_FUNCTION(int32_t) wxk_Printer_TryPrint(wxk_Object* printer, wxk_Window* parent, wxk_Object* printout, uint8_t prompt) WXK_NOEXCEPT;
// Takes the printouts, which the preview deletes. Null when it could not be made.
WXK_FUNCTION(wxk_Window*) wxk_PrintPreview_Show(wxk_Object* printout, wxk_Object* printoutForPrinting, wxk_Object* data, wxk_Window* parent, const char16_t* title, size_t titleLength, wxk_Size size) WXK_NOEXCEPT;

// free gets the GCHandle when a control deletes an item's data.
WXK_FUNCTION(void) wxk_ClientData_SetFree(void (*free)(void* handle)) WXK_NOEXCEPT;
// A null handle removes the data. The old data is deleted.
WXK_FUNCTION(void) wxk_TreeCtrl_SetItemData(wxk_Window* tree, wxk_ItemId item, void* handle) WXK_NOEXCEPT;
// Adds to completions the completions of prefix, which it takes. On Windows, wxWidgets calls it on a
// worker thread.
typedef void (*wxk_CompletionsCallback)(void* userdata, wxk_String* prefix, wxk_StringArray* completions);
// Completes the text of a TextCtrl, ComboBox, or SearchCtrl through complete. The entry owns the
// completer, and calls onFree with userdata once it deletes it, even when this returns 0.
WXK_FUNCTION(uint8_t) wxk_TextEntry_AutoCompleteWith(wxk_Window* entry, wxk_CompletionsCallback complete, wxk_Callback onFree, void* userdata) WXK_NOEXCEPT;

// A wxDataViewCustomRenderer whose members call these with the userdata of its column, given to
// wxk_DataViewCtrl_AddCustomColumn. Set them once, before adding a column.
typedef uint8_t (*wxk_RenderCallback)(void* userdata, wxk_Object* dc, wxk_Rect cell, int32_t state);
typedef wxk_Size (*wxk_RendererSizeCallback)(void* userdata);
typedef wxk_String* (*wxk_RendererDescribeCallback)(void* userdata);
// mouse is relative to the cell, and only set when byMouse is 1.
typedef uint8_t (*wxk_RendererActivateCallback)(void* userdata, wxk_Rect cell, void* item, uint32_t column, uint8_t byMouse, wxk_Point mouse);
typedef uint8_t (*wxk_RendererHasEditorCallback)(void* userdata);
typedef wxk_Window* (*wxk_RendererCreateEditorCallback)(void* userdata, wxk_Window* parent, wxk_Rect cell, wxk_Variant* value);
typedef uint8_t (*wxk_RendererEditorValueCallback)(void* userdata, wxk_Window* editor, wxk_Variant* value);
WXK_FUNCTION(void) wxk_ManagedRenderer_SetCallbacks(wxk_RenderCallback render, wxk_RendererSizeCallback size, wxk_RendererDescribeCallback describe, wxk_RendererActivateCallback activate, wxk_RendererHasEditorCallback hasEditor, wxk_RendererCreateEditorCallback createEditor, wxk_RendererEditorValueCallback editorValue, wxk_Callback onFree) WXK_NOEXCEPT;
// A renderer onFree gets userdata for once it's deleted. Hand it to wxk_DataViewCtrl_AddCustomColumn.
WXK_FUNCTION(wxk_Object*) wxk_ManagedRenderer_new(void* userdata, int32_t mode) WXK_NOEXCEPT;
// Appends, or prepends, a column whose cells renderer draws. The column owns the renderer, and this
// deletes it when it returns null.
WXK_FUNCTION(wxk_DataViewColumn*) wxk_DataViewCtrl_AddCustomColumn(wxk_Window* view, uint8_t prepend, const char16_t* label, size_t labelLength, wxk_Object* renderer, int32_t modelColumn, int32_t width, int32_t align, int32_t flags) WXK_NOEXCEPT;
// Copies the value of the cell the renderer was last given.
WXK_FUNCTION(void) wxk_ManagedRenderer_GetValue(wxk_Object* renderer, wxk_Variant* value) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_ManagedRenderer_RenderText(wxk_Object* renderer, const char16_t* text, size_t textLength, int32_t xOffset, wxk_Rect cell, wxk_Object* dc, int32_t state) WXK_NOEXCEPT;
// The style the model gave the cell, or 0 for none.
WXK_FUNCTION(uint8_t) wxk_ManagedRenderer_GetStyle(wxk_Object* renderer, wxk_Colour* foreground, wxk_Colour* background, uint8_t* bold, uint8_t* italic, uint8_t* strikethrough) WXK_NOEXCEPT;

WXK_FUNCTION(int32_t) wxk_ItemContainer_GetCount(wxk_Window* control) WXK_NOEXCEPT;
WXK_FUNCTION(wxk_String*) wxk_ItemContainer_GetItem(wxk_Window* control, int32_t index) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_ItemContainer_SetItem(wxk_Window* control, int32_t index, const char16_t* text, size_t textLength) WXK_NOEXCEPT;
WXK_FUNCTION(wxk_StringArray*) wxk_ItemContainer_GetItems(wxk_Window* control) WXK_NOEXCEPT;

// Whether the left button clicked the link, among the mouse events over it.
WXK_FUNCTION(uint8_t) wxk_TextUrlEvent_IsClick(wxk_Event* event) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_TextUrlEvent_GetRange(wxk_Event* event, int32_t* start, int32_t* end) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_TextCtrl_SetProofCheck(wxk_Window* control, uint8_t spelling, uint8_t grammar) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_TextCtrl_GetProofCheck(wxk_Window* control, uint8_t* spelling, uint8_t* grammar) WXK_NOEXCEPT;

WXK_FUNCTION(void) wxk_StyledTextCtrl_CopyText(wxk_Window* control, const char16_t* text, size_t textLength) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_StyledTextCtrl_ChangeInsertion(wxk_Window* control, const char16_t* text, size_t textLength) WXK_NOEXCEPT;
// Returns where the match starts, or -1 for none.
WXK_FUNCTION(int32_t) wxk_StyledTextCtrl_FindRange(wxk_Window* control, int32_t minPosition, int32_t maxPosition, const char16_t* text, size_t textLength, int32_t flags, int32_t* end) WXK_NOEXCEPT;
// The bytes of UTF-8 in the line's margin text, or its annotation.
WXK_FUNCTION(int32_t) wxk_StyledTextCtrl_GetLineTextLength(wxk_Window* control, uint8_t margin, int32_t line) WXK_NOEXCEPT;
// Reads or writes one style for each of those bytes.
WXK_FUNCTION(void) wxk_StyledTextCtrl_GetLineStyles(wxk_Window* control, uint8_t margin, int32_t line, uint8_t* styles) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_StyledTextCtrl_SetLineStyles(wxk_Window* control, uint8_t margin, int32_t line, const uint8_t* styles) WXK_NOEXCEPT;

// The item's children in order, through GetFirstChild and GetNextChild, whose cookie stays here.
WXK_FUNCTION(wxk_Numbers*) wxk_TreeCtrl_GetChildren(wxk_Window* tree, wxk_ItemId item) WXK_NOEXCEPT;

WXK_FUNCTION(void) wxk_DataViewItems_Add(wxk_DataViewItems* items, wxk_ItemId item) WXK_NOEXCEPT;
// Deletes the column, as wxDataViewCtrl::DeleteColumn does on every port, and clears it as the expander.
WXK_FUNCTION(uint8_t) wxk_DataViewCtrl_DeleteColumn(wxk_Window* view, wxk_DataViewColumn* column) WXK_NOEXCEPT;
// A colour that isn't valid leaves the control's own.
WXK_FUNCTION(void) wxk_DataViewItemAttr_Set(wxk_DataViewItemAttr* attr, wxk_Colour foreground, wxk_Colour background, uint8_t bold, uint8_t italic, uint8_t strikethrough) WXK_NOEXCEPT;

// Takes ownership. Null restores the standard one. Returns 0 without MSAA or on failure.
WXK_FUNCTION(uint8_t) wxk_Window_GiveAccessible(wxk_Window* window, wxk_Accessible* accessible) WXK_NOEXCEPT;

// Each entry is KeyModifiers, key code, and command id. A count of 0 removes them.
WXK_FUNCTION(void) wxk_Window_SetAccelerators(wxk_Window* window, const int32_t* entries, size_t count) WXK_NOEXCEPT;
WXK_FUNCTION(uint8_t) wxk_Accelerator_Parse(const char16_t* text, size_t textLength, int32_t* modifiers, int32_t* key) WXK_NOEXCEPT;
WXK_FUNCTION(wxk_String*) wxk_Accelerator_ToString(int32_t modifiers, int32_t key) WXK_NOEXCEPT;

// Its cells are cellCount entries of the cell arrays from firstCell.
typedef struct wxk_AccessibleRow {
	int64_t index;
	wxk_Rect rect;
	uint8_t selected;
	int32_t firstCell;
	int32_t cellCount;
} wxk_AccessibleRow;

WXK_FUNCTION(void) wxk_Window_SetAccessibleParts(wxk_Window* window, const wxk_StringArray* labels, const wxk_Rect* rects) WXK_NOEXCEPT;
// rows are the ones shown, of total.
WXK_FUNCTION(void) wxk_Window_SetAccessibleRows(wxk_Window* window, const wxk_AccessibleRow* rows, size_t count, const wxk_StringArray* cellLabels, const wxk_Rect* cellRects, int64_t total) WXK_NOEXCEPT;
// -1 for none.
WXK_FUNCTION(void) wxk_Window_SetAccessibleCurrentRow(wxk_Window* window, int64_t row) WXK_NOEXCEPT;

// The caller owns the sizer until another sizer takes it.
WXK_FUNCTION(wxk_Sizer*) wxk_Dialog_CreateStdDialogButtonSizer(wxk_Window* dialog, int64_t flags) WXK_NOEXCEPT;
// The sizer the window is an item of, or null for none.
WXK_FUNCTION(wxk_Sizer*) wxk_Window_GetContainingSizer(wxk_Window* window) WXK_NOEXCEPT;
// The sizer of the item at index, or null for a window, a spacer, or no item there.
WXK_FUNCTION(wxk_Sizer*) wxk_Sizer_GetItemSizer(wxk_Sizer* sizer, size_t index) WXK_NOEXCEPT;

WXK_FUNCTION(uint8_t) wxk_LiveRegion_Prepare(wxk_Window* window) WXK_NOEXCEPT;
// priority 0, 1, or 2 is low, medium, or high.
WXK_FUNCTION(uint8_t) wxk_LiveRegion_Announce(wxk_Window* window, const char16_t* message, size_t messageLength, int32_t priority) WXK_NOEXCEPT;

// role is a wxAccRole. states has bits 1 enabled, 2 focused, 4 checked.
WXK_FUNCTION(uint8_t) wxk_AccessibilityInfo_Get(wxk_Window* window, int32_t* role, uint32_t* states, wxk_String** name, wxk_String** platformRole) WXK_NOEXCEPT;

WXK_FUNCTION(void) wxk_Window_LinkLabel(wxk_Window* window, wxk_Window* label) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_Window_SetAccessibleName(wxk_Window* window, const char16_t* name, size_t nameLength) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_Window_SetToolTip(wxk_Window* window, const char16_t* text, size_t textLength) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_Window_NameIconButtons(wxk_Window* window) WXK_NOEXCEPT;

// The getters return null when the clipboard lacks their format.
WXK_FUNCTION(uint8_t) wxk_Clipboard_SetText(const char16_t* text, size_t textLength) WXK_NOEXCEPT;
WXK_FUNCTION(wxk_String*) wxk_Clipboard_GetText(void) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_Clipboard_Clear(void) WXK_NOEXCEPT;
WXK_FUNCTION(wxk_ClipboardContent*) wxk_ClipboardContent_new(void) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_ClipboardContent_Free(wxk_ClipboardContent* content) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_ClipboardContent_AddText(wxk_ClipboardContent* content, const char16_t* text, size_t textLength) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_ClipboardContent_AddHtml(wxk_ClipboardContent* content, const char16_t* html, size_t htmlLength) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_ClipboardContent_AddBitmap(wxk_ClipboardContent* content, wxk_Object* bitmap) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_ClipboardContent_AddFiles(wxk_ClipboardContent* content, const wxk_StringArray* files) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_ClipboardContent_AddData(wxk_ClipboardContent* content, const char16_t* format, size_t formatLength, const uint8_t* data, size_t size) WXK_NOEXCEPT;
// Takes ownership of the content, whether or not it succeeds.
WXK_FUNCTION(uint8_t) wxk_Clipboard_SetContent(wxk_ClipboardContent* content) WXK_NOEXCEPT;
WXK_FUNCTION(uint8_t) wxk_Clipboard_Has(wxk_ClipboardFormat format) WXK_NOEXCEPT;
WXK_FUNCTION(uint8_t) wxk_Clipboard_HasData(const char16_t* format, size_t formatLength) WXK_NOEXCEPT;
WXK_FUNCTION(wxk_String*) wxk_Clipboard_GetHtml(void) WXK_NOEXCEPT;
WXK_FUNCTION(wxk_Object*) wxk_Clipboard_GetBitmap(void) WXK_NOEXCEPT;
WXK_FUNCTION(wxk_StringArray*) wxk_Clipboard_GetFiles(void) WXK_NOEXCEPT;
// Free with wxk_Bytes_Free.
WXK_FUNCTION(uint8_t*) wxk_Clipboard_GetData(const char16_t* format, size_t formatLength, size_t* size) WXK_NOEXCEPT;
WXK_FUNCTION(uint8_t) wxk_Clipboard_Flush(void) WXK_NOEXCEPT;

// Valid only while the drop handler runs.
typedef struct wxk_DropData wxk_DropData;

typedef enum wxk_DropKind {
	WXK_DROP_NONE = -1,
	WXK_DROP_TEXT = 0,
	WXK_DROP_BITMAP = 1,
	WXK_DROP_FILES = 2,
	WXK_DROP_HTML = 3,
	WXK_DROP_NAMED = 4
} wxk_DropKind;

typedef enum wxk_DropStage {
	WXK_DROP_ENTER = 0,
	WXK_DROP_OVER = 1
} wxk_DropStage;

// Each gets the target's userdata and returns a wxDragResult. onFree runs when the target is gone.
typedef struct wxk_DropTargetCallbacks {
	int32_t (*onDrag)(void* userdata, int32_t stage, int32_t x, int32_t y, int32_t suggested, int32_t kind, const char16_t* name, size_t nameLength);
	void (*onLeave)(void* userdata);
	int32_t (*onDrop)(void* userdata, int32_t x, int32_t y, int32_t suggested, int32_t kind, const char16_t* name, size_t nameLength, wxk_DropData* data);
	void (*onFree)(void* userdata);
} wxk_DropTargetCallbacks;

WXK_FUNCTION(void) wxk_DropTarget_SetCallbacks(const wxk_DropTargetCallbacks* callbacks) WXK_NOEXCEPT;
// Takes ownership of content. Returns a wxDragResult.
WXK_FUNCTION(int32_t) wxk_DragDrop_DoDragDrop(wxk_Window* source, wxk_ClipboardContent* content, int32_t flags) WXK_NOEXCEPT;
// kinds has a bit for each wxk_DropKind. named may be null.
WXK_FUNCTION(uint8_t) wxk_DropTarget_Set(wxk_Window* window, uint32_t kinds, const wxk_StringArray* named, void* userdata) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_DropTarget_Remove(wxk_Window* window) WXK_NOEXCEPT;
// Null when the data is of another kind. Free bytes with wxk_Bytes_Free.
WXK_FUNCTION(wxk_String*) wxk_DropData_GetText(wxk_DropData* data) WXK_NOEXCEPT;
WXK_FUNCTION(wxk_Object*) wxk_DropData_GetBitmap(wxk_DropData* data) WXK_NOEXCEPT;
WXK_FUNCTION(wxk_StringArray*) wxk_DropData_GetFiles(wxk_DropData* data) WXK_NOEXCEPT;
WXK_FUNCTION(uint8_t*) wxk_DropData_GetBytes(wxk_DropData* data, size_t* size) WXK_NOEXCEPT;
// For tests. Takes ownership of content.
WXK_FUNCTION(int32_t) wxk_DropTarget_TestDrop(wxk_Window* window, wxk_ClipboardContent* content, int32_t x, int32_t y, int32_t suggested) WXK_NOEXCEPT;

WXK_FUNCTION(void) wxk_Image_AddPngHandler(void) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_Image_AddJpegHandler(void) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_Image_AddTiffHandler(void) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_Image_AddGifHandler(void) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_Image_AddWebpHandler(void) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_Image_AddPnmHandler(void) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_Image_AddPcxHandler(void) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_Image_AddIffHandler(void) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_Image_AddTgaHandler(void) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_Image_AddXpmHandler(void) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_Image_AddIconHandler(void) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_Image_AddAllHandlers(void) WXK_NOEXCEPT;

// RGB is 3 bytes a pixel and alpha 1, row by row. Input is copied; the returned bytes are the
// image's, until it changes.
WXK_FUNCTION(wxk_Object*) wxk_Image_NewData(int32_t width, int32_t height, const uint8_t* rgb, const uint8_t* alpha) WXK_NOEXCEPT;
WXK_FUNCTION(const uint8_t*) wxk_Image_GetData(wxk_Object* image) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_Image_SetData(wxk_Object* image, const uint8_t* rgb) WXK_NOEXCEPT;
WXK_FUNCTION(const uint8_t*) wxk_Image_GetAlphaData(wxk_Object* image) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_Image_SetAlphaData(wxk_Object* image, const uint8_t* alpha) WXK_NOEXCEPT;

WXK_FUNCTION(uint8_t) wxk_Image_LoadData(wxk_Object* image, const uint8_t* data, size_t length, int32_t type, int32_t index) WXK_NOEXCEPT;
// Free with wxk_Bytes_Free. Null when the image can't be saved in the format.
WXK_FUNCTION(uint8_t*) wxk_Image_SaveData(wxk_Object* image, int32_t type, size_t* size) WXK_NOEXCEPT;

// Keeps the errors and warnings wxWidgets logs, rather than showing them, until it is deleted.
typedef struct wxk_LogCapture wxk_LogCapture;
WXK_FUNCTION(wxk_LogCapture*) wxk_LogCapture_New(void) WXK_NOEXCEPT;
WXK_FUNCTION(wxk_String*) wxk_LogCapture_GetText(const wxk_LogCapture* capture) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_LogCapture_Delete(wxk_LogCapture* capture) WXK_NOEXCEPT;

// The bitmap keeps the handle. Null when it has none.
WXK_FUNCTION(void*) wxk_Bitmap_GetHandle(wxk_Object* bitmap) WXK_NOEXCEPT;
// The icon keeps the handle.
WXK_FUNCTION(void*) wxk_Icon_GetHandle(wxk_Object* icon) WXK_NOEXCEPT;
WXK_FUNCTION(uint8_t) wxk_Image_CanSave(int32_t type, const char16_t* mimeType, size_t mimeTypeLength) WXK_NOEXCEPT;
WXK_FUNCTION(uint8_t) wxk_Bitmap_CanSave(int32_t type) WXK_NOEXCEPT;

// appearance: 0 system, 1 light, 2 dark. Returns 1 when it could.
WXK_FUNCTION(int32_t) wxk_App_SetAppearance(int32_t appearance) WXK_NOEXCEPT;
// Bits: 1 system dark, 2 dark background, 4 dark applications.
WXK_FUNCTION(int32_t) wxk_SystemAppearance_GetFlags(void) WXK_NOEXCEPT;
WXK_FUNCTION(wxk_String*) wxk_SystemAppearance_GetName(void) WXK_NOEXCEPT;

// wxWidgets doesn't delete the menu. A negative type is wxTBI_DEFAULT_TYPE.
WXK_FUNCTION(wxk_EvtHandler*) wxk_ManagedTaskBarIcon_new(int32_t type) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_ManagedTaskBarIcon_SetMenu(wxk_EvtHandler* icon, wxk_Menu* menu) WXK_NOEXCEPT;
// Call only once.
WXK_FUNCTION(void) wxk_ManagedTaskBarIcon_Destroy(wxk_EvtHandler* icon) WXK_NOEXCEPT;

// Null on failure. Free with wxk_Object_Free. Data is copied. macOS can't load from data.
WXK_FUNCTION(wxk_Object*) wxk_Sound_FromFile(const char16_t* path, size_t pathLength) WXK_NOEXCEPT;
WXK_FUNCTION(wxk_Object*) wxk_Sound_FromData(const uint8_t* data, size_t length) WXK_NOEXCEPT;

WXK_FUNCTION(uint8_t) wxk_WebView_IsAvailable(void) WXK_NOEXCEPT;
// An empty dataPath lets the engine choose. Null when the engine could not start.
WXK_FUNCTION(wxk_Window*) wxk_WebView_new(wxk_Window* parent, int32_t id, const char16_t* url, size_t urlLength, wxk_Point position, wxk_Size size, int64_t style, const char16_t* dataPath, size_t dataPathLength) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_WebView_LoadURL(wxk_Window* self, const char16_t* url, size_t urlLength) WXK_NOEXCEPT;
WXK_FUNCTION(wxk_String*) wxk_WebView_GetCurrentURL(wxk_Window* self) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_WebView_SetPage(wxk_Window* self, const char16_t* html, size_t htmlLength, const char16_t* baseUrl, size_t baseUrlLength) WXK_NOEXCEPT;
// The result comes in a script result event carrying request.
WXK_FUNCTION(void) wxk_WebView_RunScriptAsync(wxk_Window* self, const char16_t* script, size_t scriptLength, int64_t request) WXK_NOEXCEPT;
WXK_FUNCTION(int64_t) wxk_WebViewEvent_GetRequest(wxk_Event* event) WXK_NOEXCEPT;

typedef struct wxk_Translations wxk_Translations;
typedef struct wxk_CatalogSink wxk_CatalogSink;

// Each gets the loader's userdata. loadCatalog frees its strings, and supplying nothing falls
// back to files.
typedef struct wxk_TranslationsLoaderCallbacks {
	void (*loadCatalog)(void* userdata, wxk_String* domain, wxk_String* language, wxk_CatalogSink* sink);
	void (*availableTranslations)(void* userdata, wxk_String* domain, wxk_StringArray* languages);
	void (*onFree)(void* userdata);
} wxk_TranslationsLoaderCallbacks;

// The caller frees the strings.
typedef struct wxk_LanguageInfo {
	int32_t language;
	wxk_String* canonicalName;
	wxk_String* localeTag;
	wxk_String* description;
	wxk_String* descriptionNative;
	int32_t layoutDirection;
} wxk_LanguageInfo;

WXK_FUNCTION(void) wxk_TranslationsLoader_SetCallbacks(const wxk_TranslationsLoaderCallbacks* callbacks) WXK_NOEXCEPT;
WXK_FUNCTION(uint8_t) wxk_CatalogSink_Supply(wxk_CatalogSink* sink, const uint8_t* data, size_t length) WXK_NOEXCEPT;
// onFree(loaderUserdata) runs when the translations are deleted.
WXK_FUNCTION(wxk_Translations*) wxk_Translations_new(void* loaderUserdata) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_Translations_delete(wxk_Translations* translations) WXK_NOEXCEPT;
// wxWidgets takes ownership, and deletes the previous one.
WXK_FUNCTION(void) wxk_Translations_SetCurrent(wxk_Translations* translations) WXK_NOEXCEPT;
// Null uses the user's preferred languages.
WXK_FUNCTION(void) wxk_Translations_SetLanguage(wxk_Translations* translations, const char16_t* language, size_t languageLength) WXK_NOEXCEPT;
WXK_FUNCTION(uint8_t) wxk_Translations_AddStdCatalog(wxk_Translations* translations) WXK_NOEXCEPT;
WXK_FUNCTION(uint8_t) wxk_Translations_AddCatalog(wxk_Translations* translations, const char16_t* domain, size_t domainLength) WXK_NOEXCEPT;
WXK_FUNCTION(uint8_t) wxk_Translations_IsLoaded(wxk_Translations* translations, const char16_t* domain, size_t domainLength) WXK_NOEXCEPT;
WXK_FUNCTION(wxk_StringArray*) wxk_Translations_GetAvailableTranslations(wxk_Translations* translations, const char16_t* domain, size_t domainLength) WXK_NOEXCEPT;
// Null when there is none.
WXK_FUNCTION(wxk_String*) wxk_Translations_GetBestTranslation(wxk_Translations* translations, const char16_t* domain, size_t domainLength) WXK_NOEXCEPT;
WXK_FUNCTION(wxk_String*) wxk_Translations_GetHeaderValue(wxk_Translations* translations, const char16_t* header, size_t headerLength, const char16_t* domain, size_t domainLength) WXK_NOEXCEPT;
WXK_FUNCTION(void) wxk_Translations_AddCatalogLookupPathPrefix(const char16_t* prefix, size_t prefixLength) WXK_NOEXCEPT;
// An empty domain searches every catalog. Null when there is no translation.
WXK_FUNCTION(wxk_String*) wxk_Translations_GetString(const char16_t* text, size_t textLength, const char16_t* context, size_t contextLength, const char16_t* domain, size_t domainLength) WXK_NOEXCEPT;
WXK_FUNCTION(wxk_String*) wxk_Translations_GetPluralString(const char16_t* singular, size_t singularLength, uint32_t n, const char16_t* context, size_t contextLength, const char16_t* domain, size_t domainLength) WXK_NOEXCEPT;
WXK_FUNCTION(uint8_t) wxk_UILocale_UseDefault(void) WXK_NOEXCEPT;
WXK_FUNCTION(wxk_String*) wxk_UILocale_GetCurrentName(void) WXK_NOEXCEPT;
WXK_FUNCTION(wxk_StringArray*) wxk_UILocale_GetPreferredUILanguages(void) WXK_NOEXCEPT;
WXK_FUNCTION(uint8_t) wxk_LanguageInfo_Find(const char16_t* locale, size_t localeLength, wxk_LanguageInfo* info) WXK_NOEXCEPT;

// The shim frees the strings. Null fields are left out.
typedef struct wxk_AboutInfo {
	wxk_String* name;
	wxk_String* version;
	wxk_String* longVersion;
	wxk_String* description;
	wxk_String* copyright;
	wxk_String* license;
	wxk_String* webSite;
	wxk_String* webSiteDescription;
	const wxk_StringArray* developers;
	const wxk_StringArray* docWriters;
	const wxk_StringArray* artists;
	const wxk_StringArray* translators;
	const wxk_Object* icon;
} wxk_AboutInfo;

WXK_FUNCTION(void) wxk_AboutBox_Show(const wxk_AboutInfo* about, wxk_Window* parent) WXK_NOEXCEPT;

#include "wxkit_generated.h"
