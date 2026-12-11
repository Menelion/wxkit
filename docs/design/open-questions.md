# Open questions

These are the design questions still open. Each has a recommendation, which the other documents assume until it is answered. Decisions already made are in the document each belongs to.

## Order of the optional libraries

Beyond the core, wxWidgets has AUI docking, the property grid, rich text, the grid, HTML, the ribbon, OpenGL, and the media control. The styled text control, the web view, and XRC are bound, and an application that doesn't use one doesn't link it.

Recommendation: AUI, the property grid, the grid, and rich text draw their own controls, which screen readers can't read yet, so they wait until they can, or until WxKit describes them itself, as it can a control that draws itself. A grid that screen readers can read is planned for a 0.1.x release.

## Native libraries an application can't link

Native AOT links wxWidgets into the executable, but not a native library another package brings, such as ImageMagick's for Magick.NET, which ships beside it. An application can embed such a library and unpack it on first use, as SIC! does, but each would write that code itself.

Recommendation: a `WxKitBundle` item that embeds a native library or a folder of files when publishing, and a small runtime helper that unpacks and loads them, once a second application needs it.

## Disk images and notarization

A macOS publish makes an app bundle, but not a disk image, and doesn't notarize it. The docs give the commands, and Velopack does both.

Recommendation: leave both to the docs and Velopack, unless applications ask for them in the publish.

## What 1.0 needs

Recommendation: 1.0 once a release goes by with no changes that need code changes, the remaining optional libraries an application commonly needs are bound, and an application beyond the samples, such as SIC!, has shipped on WxKit.
