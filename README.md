# QingFrame · 轻帧

English | [简体中文](README.zh-CN.md)

### Lightweight screen capture, recording and image editing for Windows

**Capture. Record. Extract. Create.**

QingFrame brings screenshots, MP4 screen recording, image annotation and local OCR into a single portable Windows utility.

**130 KiB executable · Windows 10/11 x64 · MIT License**

The v1.2.2 executable is just 133,120 bytes. It uses Windows' existing .NET Framework, Media Foundation and OCR components instead of bundling additional third-party runtimes.

## Download

**[Download v1.2.2 (EXE)](https://github.com/7575521/QingFrame/releases/download/v1.2.2/QingFrame-1.2.2.exe)** · [Full package (ZIP)](https://github.com/7575521/QingFrame/releases/download/v1.2.2/QingFrame-1.2.2.zip) · [All releases](https://github.com/7575521/QingFrame/releases)

| Version | Channel | Highlights |
| --- | --- | --- |
| **[v1.2.2](https://github.com/7575521/QingFrame/releases/tag/v1.2.2)** | Recommended | 45° magnetic rotation detents, refined image editor |
| [v1.2.1](https://github.com/7575521/QingFrame/releases/tag/v1.2.1) | Mainline | Cursor-centered zoom, pan, minimap and editable text; arrow fix |
| [v1.2](https://github.com/7575521/QingFrame/releases/tag/v1.2) | Mainline | First screenshot and local image editor |
| [v1.2beta](https://github.com/7575521/QingFrame/releases/tag/v1.2beta) | Experimental | DeepSeek-assisted independent image editor implementation |
| [v1.1beta](https://github.com/7575521/QingFrame/releases/tag/v1.1beta) | Experimental | Earlier independent editor implementation |
| [v1.1](https://github.com/7575521/QingFrame/releases/tag/v1.1) | Archive | Interaction improvements |
| [v1.0](https://github.com/7575521/QingFrame/releases/tag/v1.0) | Archive | Initial release |

The Beta builds are parallel experiments, not required upgrades. For everyday use, choose v1.2.2. All builds remain early-stage and unsigned.

**Important: source availability.** The repository's `main` source tree now matches the locally tested v1.3.2 source; the published download remains v1.2.2 pending new Release asset uploads. The existing v1.2.1, v1.2.2 and Beta release tags still point to the earlier v1.2 snapshot; they have been preserved for historical integrity. For the exact source and tests of any published build, use its manually uploaded Release ZIP rather than GitHub's automatically generated tag archives.

Historical distribution packages remain under [downloads/](downloads/). Their checksums are available in [SHA256SUMS.txt](downloads/SHA256SUMS.txt); GitHub also displays SHA-256 digests for the uploaded Release assets.

## v1.3 mainline source snapshots

The three locally built versions below are synchronized to the repository; their EXE/ZIP Release uploads are still pending. The current published download remains v1.2.2.

| Source snapshot | Highlights | Local checks |
| --- | --- | --- |
| [v1.3](https://github.com/7575521/QingFrame/commit/0efb98c0df5a5b00082a54db06053990824c624b) | Icon-only inline screenshot editor, optional crosshair/7× magnifier, pixel dimensions | 127 editor + 39 regression |
| [v1.3.1](https://github.com/7575521/QingFrame/commit/3714893c60e578add8d27af352608a43da595288) | Local 41-pixel crosshair | 133 editor + 39 regression |
| [v1.3.2](https://github.com/7575521/QingFrame/commit/d202a17c83af9365778aae47bd2a1273a845fe15) | 61-pixel native Windows crosshair, reduced repaint coupling | 140 editor + 39 regression |

The v1.3.2 source builds an unsigned 150 KiB (153,600-byte) EXE. The synthetic crosshair-only test recorded zero screenshot repaint requests in 300 moves; this is not a real-world latency measurement. Actual global hotkeys, multi-monitor and high-DPI validation remain pending. With v1.3 or later, region selection immediately opens the embedded editor.

## Features (published v1.2.2 mainline)

| Tool | Capabilities |
| --- | --- |
| Screenshot | Flexible region selection, window snapping, transparent rounded corners, copy and PNG save |
| Screen recording | MP4 recording of a fixed screen region; pause/resume and configurable frame rate and resolution (video only, no system or microphone audio) |
| Local OCR | Extract editable text using installed Windows OCR language components |
| Image editor | Freehand, lines, arrows, rectangles, ellipses, cropping, arbitrary-angle rotation and undo/redo; opens local PNG, JPEG and BMP files |
| View controls | Mouse-centered zoom, panning and optional clickable minimap |
| Editable text | On-canvas entry, repositioning, resizing, rotation, font and color adjustments; flattened on export |
| Rotation | Live preview, 45° magnetic detents, Shift bypass and 0.1° numeric precision |
| System tray | Configurable global hotkeys and independent settings window |

## Getting started

1. Download the EXE and run it. The settings window appears on first launch.
2. Default shortcuts: Ctrl+] for screenshots, Ctrl+[ for recording, Ctrl+Alt+T for OCR.
3. Select a screenshot region and press E or click Edit to open the image editor. To edit a local image, use the tray menu.
4. When upgrading or switching between builds, exit the running version from its tray menu first.

**Requirements:** Windows 10/11 x64 and .NET Framework 4.8; Windows Media Foundation for recording and installed Windows OCR language components for OCR. The current app interface is primarily Chinese. No separate installer is required.

Captured content is processed locally by the app. System cloud-clipboard and synchronized-folder behavior depends on your Windows settings.

See the bundled version-specific usage guide for details. The [Chinese usage guide in this repository](使用说明.txt) describes the current v1.3.2 source.

## Release highlights and development

### v1.2.2 — Rotation detents

- Magnetic 45° steps with a wider release threshold to prevent oscillation near a detent.
- Shift temporarily bypasses snapping; direct numeric input remains precise.
- Live preview and automatic application on release, with the slider resetting to zero for the next relative adjustment.

### v1.2.1 — Image editor refinements

- Cursor-anchored wheel zoom, pan and optional minimap.
- Editable text with on-canvas input, position, size, angle, font and color controls.
- Unified filled arrow outline to address disappearing arrowheads.
- Memory-bounded undo checkpoints and incremental redo.

### Independent Beta builds

DeepSeek-assisted v1.1beta and v1.2beta explore alternative editor implementations. The latter includes zoom/pan, a minimap toggle, live rotation, and editable text movement/resizing. It flattens existing text on geometric transformations, while the mainline retains editable text after supported transformations. Beta features and test coverage differ from the mainline.

See [CHANGELOG.md](CHANGELOG.md) for the full version history.

## Build and test

Clone the repository's `main` branch for the v1.3.2 source, or extract the matching uploaded Release ZIP for a published build. On a compatible Windows x64 desktop, run:

```bat
src\build.cmd
src\build.cmd editor-test
checks\EditorTest.exe
```

The mainline v1.2.2 editor suite passed 109 checks on the developer's local Windows desktop. v1.2beta reports 147 checks from its separate test suite (use its packaged build/test instructions). These counts measure different coverage and are not a quality ranking. Native hotkey registration was skipped in earlier regression testing when shortcuts were occupied; multi-monitor, high-DPI and large-image performance require more real-world validation.

## Roadmap

- GIF screen recording and local video-to-GIF conversion.
- OCR text translation; evaluate offline and optional online workflows.
- Code review, performance improvements, multi-monitor/high-DPI compatibility.
- Localization and cross-platform feasibility.

Planned items are not current features, and the roadmap may change.

## Contributing

Bug reports, feature suggestions and contributions are welcome. Open a [GitHub Issue](https://github.com/7575521/QingFrame/issues) with your version, Windows environment and steps to reproduce. Please discuss substantial code changes before implementing them.

## License

Licensed under the [MIT License](LICENSE).

## A note from the developer

QingFrame began as a personal project driven by curiosity and the desire to build something useful. The project maintainer leads its development, with GPT and DeepSeek assisting in separate implementations and tests.

**Built with curiosity, inspired by open source, and developed with the help of AI.**

*Small beginnings. Bigger ambitions.*
