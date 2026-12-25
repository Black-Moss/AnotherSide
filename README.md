 # THIS PROJECT ARCHIVED
 # USE [AnotherSide2](https://github.com/Black-Moss/AnotherSide2)

<p align="center">
  <img src="AnotherSide.ico" width="128" height="128" alt="AnotherSide Logo" />
</p>

<h1 align="center">AnotherSide</h1>

<p align="center">
  A Windows desktop tool that snaps windows to screen edges, similar to QQ/WeChat's hide-to-edge feature.
</p>

<p align="center">
  <a href="README_ZH.md">🇨🇳 中文文档</a>
</p>

---

## Features

| Feature                 | Description                                                          |
|-------------------------|----------------------------------------------------------------------|
| **Edge Snapping**       | Drag windows to screen edges to snap them off-screen                 |
| **8-Direction Support** | Snap to any edge or corner (left, right, top, bottom, and 4 corners) |
| **Smooth Animation**    | Fluid slide-in/slide-out animations with adjustable speed            |
| **Arrow Indicator**     | Visual arrow indicators appear when windows are near screen edges    |
| **System Tray**         | Runs quietly in the system tray with quick access menu               |
| **Auto Start**          | Optionally start with Windows                                        |
| **Watchdog Process**    | Automatically restores hidden windows if the main process crashes    |
| **Bilingual UI**        | English and Chinese language support                                 |
| **Highly Configurable** | Snap distance, animation speed, edge selection, tolerances, and more |

## Getting Started

1. **Download** the latest release (link coming soon)
2. **Run** `AnotherSide.exe`
3. **Drag** any window to a screen edge or corner to snap it off-screen
4. **Hover** your mouse near the edge to pop the window back
5. **Double-click** the tray icon to open settings

## Configuration

AnotherSide provides a comprehensive settings interface with 6 tabs:

- **General** — Snap distance, detection interval, popup threshold, tolerances, auto-start, auto-monitor
- **Edges** — Enable/disable specific edges and corners
- **Display** — Animation duration, snap-back cooldown, hide method (move off-screen or hide window)
- **Filter** — Whitelist/blacklist by window title or application name
- **Custom** — Arrow indicator mode, size, and custom images
- **About** — Version info

## Building from Source

### Prerequisites

- [.NET 10.0 SDK](https://dotnet.microsoft.com/download) or later
- Windows 10 or later

### Build & Run

```bash
git clone https://github.com/Black-Moss/AnotherSide.git
cd AnotherSide
dotnet build
dotnet run
```

## Tech Stack

- **Language:** C# (.NET 10.0)
- **UI Framework:** Windows Forms
- **System APIs:** Win32 API (User32, Shell32)

## License

This project is licensed under the [GNU Lesser General Public License v3.0](LICENSE.md).

## Credits

- **[Black_Moss](https://github.com/Black-Moss)**
- **[Mimo](https://mimo.mi.com/)**
- **[LongCat](https://longcat.chat/)**
