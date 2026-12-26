# QingFrame

### Lightweight Screen Capture & Recording Toolkit for Windows

**Capture. Record. Extract. Create.**

QingFrame is a Windows desktop utility designed to make screen capturing and recording faster and more convenient. The project aims to bring practical screen tools together in one lightweight, easy-to-use application.

> **Project status:** Early development. Versions v1.0 and v1.1 are available below; v1.2 is planned.

## Downloads / 下载

| Version | Windows x64 executable | Full ZIP (source + executable) |
|---|---|---|
| **v1.1 (latest)** | [EXE](downloads/v1.1/QingFrame-1.1.exe) | [ZIP](downloads/v1.1/QingFrame-1.1.zip) |
| v1.0 | [EXE](downloads/v1.0/QingFrame.exe) | [ZIP](downloads/v1.0/QingFrame-1.0.zip) |

The original packages are archived under `downloads/`. These are unsigned early builds. They require Windows 10/11 x64, .NET Framework 4.8, Windows Media Foundation, and installed Windows OCR language components for OCR.

- [中文使用说明](使用说明.txt)
- To build from source, run `src\build.cmd` on a compatible Windows x64 system.
- SHA-256 checksums: [SHA256SUMS.txt](downloads/SHA256SUMS.txt).

## Features

The project has been developed around the following capabilities:

- **Screenshot capture** — Capture screen content quickly.
- **Screen recording** — Record on-screen activity.
- **Region selection** — Select a specific area to capture.
- **Window alignment** — Align a capture area with an application window.
- **OCR text extraction** — Extract text from captured content.
- **Global hotkeys** — Trigger common actions with keyboard shortcuts.
- **Background operation** — Support quiet background operation.
- **Independent settings GUI** — Configure application behavior in a dedicated settings interface.

Some features and implementation details differ between versions. See the included usage instructions for the corresponding build.

## Roadmap

Planned improvements include:

- Screenshot annotation tools.
- GIF screen recording.
- Video-to-GIF conversion.
- OCR text translation, with consideration for offline and online workflows.
- More flexible keyboard shortcut configuration.
- Further interface, usability, and performance improvements.

The roadmap is subject to change as development and testing progress.

## Project milestones

- **v1.0** — Initial application.
- **v1.1** — Interface and interaction improvements.
- **v1.2** — Planned feature expansion and refinements.

The original v1.0 and v1.1 packages and source snapshots are available in the repository. GIF recording, screenshot annotation, video-to-GIF conversion, and translation remain planned improvements.

## Contributing

Feedback, bug reports, feature suggestions, and contributions are welcome. If you encounter an issue or have an idea, please open a GitHub Issue.

Before contributing code, please discuss substantial changes through an issue so that proposed work can be coordinated.

## License

QingFrame is licensed under the [MIT License](LICENSE). You are free to use, modify, and distribute the project in accordance with the license terms. Please note that third-party dependencies may have their own licenses.

## A note from the developer

QingFrame began as a personal project driven by curiosity and the desire to build something useful. It is also a learning journey: exploring software development, improving through iteration, and sharing the results with the open-source community.

**Built with curiosity, inspired by open source, and developed with the help of AI.**

*Small beginnings. Bigger ambitions.*
