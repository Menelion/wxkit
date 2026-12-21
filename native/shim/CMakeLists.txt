cmake_minimum_required(VERSION 3.25)
project(wxkit LANGUAGES C CXX)

set(CMAKE_CXX_STANDARD 20)
set(CMAKE_CXX_STANDARD_REQUIRED ON)

# Forced, so the generator can rely on exactly these features.
set(wxBUILD_SHARED OFF CACHE BOOL "" FORCE)
set(wxBUILD_MONOLITHIC OFF CACHE BOOL "" FORCE)
set(wxBUILD_SAMPLES OFF CACHE STRING "" FORCE)
set(wxBUILD_TESTS OFF CACHE STRING "" FORCE)
set(wxBUILD_DEMOS OFF CACHE BOOL "" FORCE)
set(wxBUILD_BENCHMARKS OFF CACHE BOOL "" FORCE)
set(wxBUILD_INSTALL OFF CACHE BOOL "" FORCE)
set(wxBUILD_COMPATIBILITY NONE CACHE STRING "" FORCE)
# Native AOT links the static C runtime.
set(wxBUILD_USE_STATIC_RUNTIME ON CACHE BOOL "" FORCE)
if(WIN32)
	set(wxUSE_ACCESSIBILITY ON CACHE BOOL "" FORCE)
else()
	set(wxUSE_ACCESSIBILITY OFF CACHE BOOL "" FORCE)
endif()
set(wxUSE_WEBVIEW ON CACHE BOOL "" FORCE)
if(WIN32)
	set(wxUSE_WEBVIEW_EDGE ON CACHE BOOL "" FORCE)
	set(wxUSE_WEBVIEW_EDGE_STATIC ON CACHE BOOL "" FORCE)
	set(wxUSE_WEBVIEW_IE OFF CACHE BOOL "" FORCE)
endif()
option(WXKIT_SANITIZE "Build wxWidgets and the shim with AddressSanitizer and UndefinedBehaviorSanitizer" OFF)
# -g1: line numbers are enough for the reports, and keep the library smaller.
if(WXKIT_SANITIZE)
	add_compile_options(-fsanitize=address,undefined -fno-omit-frame-pointer -g1)
	add_link_options(-fsanitize=address,undefined)
endif()
set(WXKIT_DEBUG_LEVEL 1 CACHE STRING "wxWidgets' debug level: 1 keeps its assertions, 0 compiles them out")
set(wxBUILD_DEBUG_LEVEL ${WXKIT_DEBUG_LEVEL} CACHE STRING "" FORCE)

if(UNIX)
	# Native AOT links position-independent executables.
	set(CMAKE_POSITION_INDEPENDENT_CODE ON)
	# Each would make every application need another system library.
	set(wxUSE_WEBREQUEST OFF CACHE BOOL "" FORCE)
	set(wxUSE_LIBSDL OFF CACHE BOOL "" FORCE)
	set(wxUSE_LIBNOTIFY OFF CACHE BOOL "" FORCE)
	if(NOT APPLE)
		# It would need libsecret, where macOS's needs only its Security framework.
		set(wxUSE_SECRETSTORE OFF CACHE BOOL "" FORCE)
		set(wxUSE_SPELLCHECK OFF CACHE BOOL "" FORCE)
		# For the --gc-sections Native AOT passes on Linux.
		add_compile_options(-ffunction-sections -fdata-sections)
	else()
		set(wxUSE_SPELLCHECK ON CACHE BOOL "" FORCE)
	endif()
	set(wxUSE_LIBMSPACK OFF CACHE BOOL "" FORCE)
	set(wxUSE_MEDIACTRL OFF CACHE BOOL "" FORCE)
	set(wxUSE_GLCANVAS OFF CACHE BOOL "" FORCE)
	# wxWidgets' own copies, so applications don't need the system's.
	foreach(library ZLIB LIBPNG LIBJPEG LIBTIFF LIBWEBP REGEX EXPAT)
		set(wxUSE_${library} builtin CACHE STRING "" FORCE)
	endforeach()
endif()

add_subdirectory(../wxWidgets wx EXCLUDE_FROM_ALL)

file(GLOB WXK_GENERATED CONFIGURE_DEPENDS ${CMAKE_CURRENT_SOURCE_DIR}/generated/*.cpp)
# Left out of the Linux shared library, so only web view users need WebKitGTK.
file(GLOB WXK_WEBVIEW CONFIGURE_DEPENDS ${CMAKE_CURRENT_SOURCE_DIR}/generated/WebView*.cpp)
list(APPEND WXK_WEBVIEW ${CMAKE_CURRENT_SOURCE_DIR}/src/webview.cpp)
list(REMOVE_ITEM WXK_GENERATED ${WXK_WEBVIEW})

set(WXK_SOURCES
	${WXK_GENERATED}
	src/about.cpp
	src/accessinfo.cpp
	src/accessible.cpp
	src/accessparts.cpp
	src/addremove.cpp
	src/app.cpp
	src/appearance.cpp
	src/clientdata.cpp
	src/clipboard.cpp
	src/credentials.cpp
	src/dataview.cpp
	src/dragdrop.cpp
	src/dropfiles.cpp
	src/event.cpp
	src/itemcontainer.cpp
	src/labels.cpp
	src/handlers/all.cpp
	src/hyperlink.cpp
	src/iconbundle.cpp
	src/accelerators.cpp
	src/textctrl.cpp
	src/textstyle.cpp
	src/graphics.cpp
	src/notices.cpp
	src/preferences.cpp
	src/numbers.cpp
	src/messagedialog.cpp
	src/printing.cpp
	src/imagedata.cpp
	src/imagepixels.cpp
	src/geometry.cpp
	src/jumplist.cpp
	src/liveregion.cpp
	src/menu.cpp
	src/translations.cpp
	src/completer.cpp
	src/renderer.cpp
	src/tree.cpp
	src/secretstore.cpp
	src/xrc.cpp
	src/logcapture.cpp
	src/handlers/png.cpp
	src/handlers/jpeg.cpp
	src/handlers/tiff.cpp
	src/handlers/gif.cpp
	src/handlers/webp.cpp
	src/handlers/pnm.cpp
	src/handlers/pcx.cpp
	src/handlers/iff.cpp
	src/handlers/tga.cpp
	src/handlers/xpm.cpp
	src/handlers/icon.cpp
	src/object.cpp
	src/sound.cpp
	src/string.cpp
	src/styledtext.cpp
	src/taskbar.cpp
	src/validator.cpp
	src/variant.cpp
	src/window.cpp
)

# Uses AppKit for an SF Symbol icon on macOS.
if(APPLE)
	set_source_files_properties(src/preferences.cpp src/textctrl.cpp PROPERTIES COMPILE_OPTIONS "-xobjective-c++" SKIP_PRECOMPILE_HEADERS ON)
endif()

# Not wxkit: Windows ignores case, so wxkit.dll would collide with WxKit.dll.
add_library(wxkitnative_static STATIC ${WXK_SOURCES} ${WXK_WEBVIEW})
target_include_directories(wxkitnative_static PUBLIC include)
target_link_libraries(wxkitnative_static PUBLIC wx::webview wx::xrc wx::stc wx::core wx::base)
target_precompile_headers(wxkitnative_static PRIVATE generated/includes.h)
set_target_properties(wxkitnative_static PROPERTIES
	OUTPUT_NAME wxkitnative
	ARCHIVE_OUTPUT_DIRECTORY $<1:${CMAKE_BINARY_DIR}/static>
)

function(wxk_compile_shared target)
	target_include_directories(${target} PUBLIC include)
	target_compile_definitions(${target} PRIVATE WXK_BUILDING_SHARED)
	target_link_libraries(${target} PRIVATE wx::xrc wx::stc wx::core wx::base)
	target_precompile_headers(${target} PRIVATE generated/includes.h)
	if(UNIX)
		set_target_properties(${target} PROPERTIES CXX_VISIBILITY_PRESET hidden VISIBILITY_INLINES_HIDDEN ON)
	endif()
endfunction()

function(wxk_add_shared target directory)
	add_library(${target} SHARED ${ARGN})
	wxk_compile_shared(${target})
	set_target_properties(${target} PROPERTIES
		LINKER_LANGUAGE CXX
		OUTPUT_NAME wxkitnative
		RUNTIME_OUTPUT_DIRECTORY $<1:${CMAKE_BINARY_DIR}/${directory}>
		LIBRARY_OUTPUT_DIRECTORY $<1:${CMAKE_BINARY_DIR}/${directory}>
		ARCHIVE_OUTPUT_DIRECTORY $<1:${CMAKE_BINARY_DIR}/${directory}>
	)
	if(APPLE)
		target_link_options(${target} PRIVATE "-Wl,-exported_symbol,_wxk_*" -Wl,-dead_strip)
	elseif(UNIX)
		target_link_options(${target} PRIVATE -Wl,--exclude-libs,ALL -Wl,--no-undefined -Wl,--gc-sections)
	endif()
endfunction()

if(UNIX AND NOT APPLE)
	add_library(wxkitnative_objects OBJECT ${WXK_SOURCES})
	set_target_properties(wxkitnative_objects PROPERTIES POSITION_INDEPENDENT_CODE ON)
	wxk_compile_shared(wxkitnative_objects)
	wxk_add_shared(wxkitnative shared $<TARGET_OBJECTS:wxkitnative_objects>)
	wxk_add_shared(wxkitnative_webview shared/webview $<TARGET_OBJECTS:wxkitnative_objects> ${WXK_WEBVIEW})
	target_link_libraries(wxkitnative_webview PRIVATE wx::webview)
else()
	wxk_add_shared(wxkitnative shared ${WXK_SOURCES} ${WXK_WEBVIEW})
	target_link_libraries(wxkitnative PRIVATE wx::webview)
endif()

if(WIN32)
	# wxMSW loads its cursors and bitmaps from the module it runs in.
	target_sources(wxkitnative PRIVATE src/wxkit.rc)
	add_library(wxkit_resources OBJECT src/wxkit.rc)
	target_link_libraries(wxkit_resources PRIVATE wx::core)
endif()
