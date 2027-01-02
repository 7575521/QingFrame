# Changelog

All notable changes to QingFrame are documented here.

This project follows a lightweight versioning convention:

- **MAJOR** — significant architectural changes or incompatible changes.
- **MINOR** — new features and notable improvements.
- **PATCH** — bug fixes and small refinements.

## [1.3.2] - 2027-01-02 (source snapshot; Release assets pending)

- Windows native cursor, 61-pixel crosshair span with 65×65 bitmap and centered hotspot; software fallback.
- Independent magnifier positioning and reduced screenshot repaint requests. 300 synthetic moves in a stable selection with only the crosshair enabled requested no screenshot repaint. Real end-to-end latency remains unmeasured.
- Local validation: 140 editor + 39 regression checks passed; native hotkey registration skipped.

## [1.3.1] - 2027-01-02 (source snapshot; Release assets pending)

- Replaced full-monitor crosshair lines with a local 41-pixel crosshair centered at the mouse pointer.
- Local validation: 133 editor + 39 regression checks passed.

## [1.3] - 2027-01-02 (source snapshot; Release assets pending)

- Region selection immediately embeds the editing canvas; icon-only grouped toolbar, hover descriptions, and optional crosshair and 7× pixel magnifier.
- Pixel dimension badge avoids overlap with the mode hint and magnifier; retains editing, transparent PNG, local OCR and MP4.
- Local validation: 127 editor + 39 regression checks passed; native hotkeys, high-DPI and multi-monitor scenarios still require real-world validation.

## [1.2.2] - 2026-12-27 (mainline release)

### Added
- Magnetic rotation slider detents every 45° (including negative angles and zero). Separate entry and release thresholds provide a stable, tactile snap.
- Shift bypasses detents during dragging; numeric angle entry retains 0.1° precision.

### Improved
- Rotation remains non-destructive during preview, commits on release, and resets the relative slider angle.
- Single executable size: 130 KiB (133,120 bytes), with no added third-party dependency.

### Validation
- 109 editor checks passed locally, including detent logic and simulated mouse interaction, plus the prior editor regression suite. Real-world detent feel and cross-DPI behavior still require feedback.

Release: [v1.2.2](https://github.com/7575521/QingFrame/releases/tag/v1.2.2).

## [1.2.1] - 2026-12-27 (mainline release)

### Added
- Mouse-centered wheel zoom, panning via Move, Space or middle mouse, and fit-to-window.
- Optional clickable minimap, configurable in Settings.
- Editable on-canvas text objects with position, size, angle, font and color controls. Text is flattened for image export.
- Real-time rotation preview with automatic application; direct numeric rotation entry remains available.

### Fixed and improved
- Replaced separately drawn arrow shaft and head with a unified filled outline. The original intermittent arrowhead issue was confirmed resolved in the maintainer's reported usage.
- Memory-bounded history checkpoints and incremental redo.
- Text coordinates and clipping are updated during supported image transformations.

### Validation
- 93 editor checks passed locally, including 16 arrow directions, viewport behavior, text operations, layout and export. Existing screenshot, OCR and MP4 regression checks passed with occupied native hotkeys skipped. Multi-monitor, high-DPI and large-image validation remain pending.

Release: [v1.2.1](https://github.com/7575521/QingFrame/releases/tag/v1.2.1).

## Experimental releases (parallel DeepSeek-assisted implementations)

### v1.2beta - 2026-12-27
- Independently implemented cursor-anchored zoom, pan, minimap, live rotation, unified arrow geometry, and editable text placement, movement, sizing, editing and deletion.
- Existing text is flattened before rotation or cropping; undo can restore its editable state. Text rotation and font selection are not included in this experimental version.
- Independent test report: 147 editor checks passed, with screenshot/OCR/MP4 regression checks passed after skipping occupied native hotkeys.
- [Release and matching package](https://github.com/7575521/QingFrame/releases/tag/v1.2beta).

### v1.1beta - 2026-12-27
- Independent annotation, crop and rotation editor implementation with checkpoint-based undo/redo.
- Independent test report: 76 editor checks passed; existing regression checks passed with native hotkey registration skipped.
- [Release and matching package](https://github.com/7575521/QingFrame/releases/tag/v1.1beta).

The Beta builds are independent experiments, not a replacement for the recommended mainline release. Test suites differ in scope.

> Source snapshot notice: main now matches the v1.3.2 local source snapshot; Release uploads for v1.3 through v1.3.2 are pending. Existing release tags are unchanged and the v1.2.1, v1.2.2 and Beta tags still point to the earlier v1.2 source snapshot. Use each version's manually uploaded full ZIP for matching source, tests, and instructions instead of the automatic GitHub tag archives.

## [1.2.0] - 2026-12-27 (repository preview)

### Added
- Screenshot annotation editor with freehand drawing, line, arrow, rectangle, ellipse and text tools, adjustable color and width.
- Local PNG, JPEG and BMP image editing from the system tray.
- Exact quarter-turn rotation and arbitrary-angle rotation with an expanded transparent canvas; rectangular cropping.
- Undo and redo for annotations and transformations, and PNG export via copy, save or save as.
- Offline editor self-tests covering image operations, transparency, coordinate mapping and toolbar layout.

### Improved
- Separate image-processing and editor modules; command-based history and cached scaled previews keep memory use bounded.
- Existing fast capture, local OCR and recording behavior remains available without opening the editor.

### Validation
- 56 editor checks passed; previous capture, OCR and MP4 regression checks passed after skipping occupied native hotkey registration. Manual desktop and clipboard validation is pending.

## [1.1.0] - Published

### Improved
- Refined the application interface and interaction experience.
- Improved region-selection behavior, including window alignment and edge snapping.
- Expanded configuration options for capture, recording, OCR, and shortcuts.
- Continued refinement of the system-tray-based workflow.

## [1.0.0] - Initial release

### Added
- Initial Windows desktop screen-capture and recording workflow.
- Region selection and window-aware capture interactions.
- OCR text extraction using Windows OCR language components.
- Configurable settings and keyboard-driven actions.

## [Unreleased]

Planned work is tracked in the README roadmap. Items listed there are not part of a released version until implemented and documented here.
