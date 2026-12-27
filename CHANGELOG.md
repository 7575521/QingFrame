# Changelog

All notable changes to QingFrame are documented here.

This project follows a lightweight versioning convention:

- **MAJOR** — significant architectural changes or incompatible changes.
- **MINOR** — new features and notable improvements.
- **PATCH** — bug fixes and small refinements.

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
