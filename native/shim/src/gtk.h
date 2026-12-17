#pragma once

// Declared by hand, since the shim is built without GTK's headers.

#include <cstddef>

#include <sys/types.h>

typedef struct _GSList GSList;

extern "C" {
const char* glib_check_version(unsigned int major, unsigned int minor, unsigned int micro);
void* g_child_watch_source_new(pid_t pid);
void g_set_prgname(const char* name);
void g_set_application_name(const char* name);
void g_free(void* memory);
void g_list_free(void* list);
unsigned int g_slist_length(GSList* list);
void* g_slist_nth_data(GSList* list, unsigned int n);
void g_slist_free(GSList* list);
void g_object_unref(void* object);
int g_type_check_instance_is_a(void* instance, std::size_t type);
unsigned int g_signal_lookup(const char* name, std::size_t type);
void g_signal_emit_by_name(void* instance, const char* signal, ...);

int gtk_widget_get_default_direction(void);
void gtk_widget_set_default_direction(int direction);
void* gtk_widget_get_accessible(void* widget);
int gtk_widget_get_can_focus(void* widget);
std::size_t gtk_container_get_type(void);
void* gtk_container_get_children(void* container);
void* gdk_display_get_default(void);
void* gtk_clipboard_get_default(void* display);
void gtk_clipboard_set_text(void* clipboard, const char* text, int length);
void gtk_clipboard_clear(void* clipboard);

struct GdkPixbufFormat;
GSList* gdk_pixbuf_get_formats(void);
char* gdk_pixbuf_format_get_name(GdkPixbufFormat* format);
int gdk_pixbuf_format_is_writable(GdkPixbufFormat* format);
int gdk_pixbuf_format_is_disabled(GdkPixbufFormat* format);

void* gtk_widget_get_screen(void* widget);
double gdk_screen_get_resolution(void* screen);
void gtk_text_view_set_tabs(void* view, void* tabs);
void* pango_tab_array_new(int initialSize, int positionsInPixels);
void pango_tab_array_set_tab(void* tabs, int index, int alignment, int location);
void pango_tab_array_free(void* tabs);

int atk_object_get_role(void* accessible);
const char* atk_role_get_name(int role);
const char* atk_object_get_name(void* accessible);
void atk_object_set_name(void* accessible, const char* name);
void* atk_object_ref_state_set(void* accessible);
int atk_state_set_contains_state(void* set, int state);
int atk_state_type_for_name(const char* name);
void* atk_object_ref_relation_set(void* accessible);
int atk_relation_type_for_name(const char* name);
void* atk_relation_set_get_relation_by_type(void* set, int type);
void* atk_relation_get_target(void* relation);
int atk_object_add_relationship(void* accessible, int relationship, void* target);
int atk_object_get_n_accessible_children(void* accessible);
void* atk_object_ref_accessible_child(void* accessible, int index);
}
