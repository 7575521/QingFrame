# QingFrame

### Lightweight Screen Capture & Recording Toolkit for Windows

**Capture. Record. Extract. Create.**

QingFrame (轻帧) is a lightweight Windows desktop utility that brings screen capture, screen recording, region selection, and local OCR text extraction into one convenient workflow.

> **Project status:** Early development. v1.2 is the latest repository preview build. Full desktop acceptance testing is ongoing.

## Downloads

| Version | Windows x64 executable | Full ZIP (source + executable) |
|---|---|---|
| **[v1.2 — latest preview](https://github.com/7575521/QingFrame/tree/main/downloads/v1.2)** | [EXE](downloads/v1.2/QingFrame-1.2.exe) | [ZIP](downloads/v1.2/QingFrame-1.2.zip) |
| [v1.1](https://github.com/7575521/QingFrame/tree/main/downloads/v1.1) | [EXE](downloads/v1.1/QingFrame-1.1.exe) | [ZIP](downloads/v1.1/QingFrame-1.1.zip) |
| [v1.0](https://github.com/7575521/QingFrame/tree/main/downloads/v1.0) | [EXE](downloads/v1.0/QingFrame.exe) | [ZIP](downloads/v1.0/QingFrame-1.0.zip) |

For tagged releases and release notes, visit **[GitHub Releases](https://github.com/7575521/QingFrame/releases)**.

The original packages are archived under `downloads/`. These are unsigned early builds. They require Windows 10/11 x64 and .NET Framework 4.8. Screen recording relies on Windows Media Foundation; OCR relies on Windows OCR language components installed on the system.

- [中文使用说明](使用说明.txt)
- To build from source, run `src\\build.cmd` on a compatible Windows x64 system.
- SHA-256 checksums: [SHA256SUMS.txt](downloads/SHA256SUMS.txt).

## Features

- **Screenshot capture** — Capture screen content and save or copy the selected region.
- **Image editor** — Annotate screenshots or local PNG/JPEG/BMP images with freehand strokes, lines, arrows, rectangles, ellipses, and text; rotate freely, crop, undo or redo, and export PNG.
- **Screen recording** — Record on-screen activity and save it as an MP4 video.
- **Flexible region selection** — Select, resize, and adjust a capture region.
- **Window alignment** — Snap the selection to application windows and nearby edges.
- **Local OCR text extraction** — Recognize text using the Windows OCR engine and installed language components.
- **Global hotkeys** — Trigger common actions with keyboard shortcuts.
- **Background operation** — Keep the utility available from the system tray.
- **Independent settings GUI** — Configure output location, recording options, OCR language, and interaction preferences.

Feature availability and implementation details may differ between versions. Consult the included usage instructions for the corresponding build.

## Version highlights

### v1.2 — Image editing preview

- Open the editor from a screenshot selection (Edit / E) or the tray menu to edit a local image.
- Draw annotations with adjustable colors and stroke width; place text directly on the image.
- Rotate by 90° or a custom angle, crop, undo/redo, copy, save, or save as PNG. Free rotation preserves transparent corners and expands the canvas.
- Keep the existing quick capture, OCR, and recording workflow intact; no additional third-party dependencies.
- Editor tests: 56 checks passed. Previous capture, OCR, and MP4 regression tests passed with native hotkey registration skipped because Ctrl+Alt+T was already occupied on the test desktop. Manual desktop and clipboard verification remain pending.

### v1.1

- Refined the application interface and interaction experience.
- Improved region-selection behavior, including window alignment and edge snapping.
- Expanded settings for capture, recording, OCR, and shortcut behavior.
- Continued refinement of the lightweight, system-tray-based workflow.

### v1.0 — Initial release

- Established the core Windows screen-capture and recording workflow.
- Introduced region selection and window-aware capture interactions.
- Added OCR text extraction using Windows language components.
- Provided configurable settings and keyboard-driven actions.

For the detailed change history, see [CHANGELOG.md](CHANGELOG.md). Previous v1.0 and v1.1 source snapshots remain in the commit history and their distribution packages remain available in this repository.

## Roadmap

Planned improvements include:

- GIF screen recording.
- Video-to-GIF conversion.
- OCR text translation, with consideration for offline and online workflows.
- More flexible keyboard shortcut configuration.
- Further image-editor refinement, usability, and performance improvements.

The roadmap is subject to change as development and testing progress. Planned features are not included in the current releases unless explicitly stated.

## Contributing

Feedback, bug reports, feature suggestions, and contributions are welcome. If you encounter an issue or have an idea, please open a [GitHub Issue](https://github.com/7575521/QingFrame/issues).

Before contributing code, please discuss substantial changes through an issue so that proposed work can be coordinated.

## License

QingFrame is licensed under the [MIT License](LICENSE). You are free to use, modify, and distribute the project in accordance with the license terms. Please note that third-party dependencies may have their own licenses.

## A note from the developer

QingFrame began as a personal project driven by curiosity and the desire to build something useful. It is also a learning journey: exploring software development, improving through iteration, and sharing the results with the open-source community.

**Built with curiosity, inspired by open source, and developed with the help of AI.**

*Small beginnings. Bigger ambitions.*
