# FreeLLM Dashboard

## Description

FreeLLM Dashboard is a lightweight application for managing a local LLM server. Its Metro/Windows 8 style UI keeps navigation in a compact top bar while the selected page fills the rest of the window.

Repository: https://github.com/GrapeGG-developer/FreeLLM

## Features

### Interface
- Top tabs: **Terminal**, **Dashboard** and **About**
- **Terminal** opens by default on startup
- Smooth page-switch animation
- Per-tab active underline: orange for Terminal, Google four-color segments for Dashboard, blue-cyan gradient for About
- Fullscreen mode (press F11 to toggle)

### Pages
- **Terminal** — live `free-llm` server stdout/stderr only; the app's own diagnostics are not written here. If a newer release exists on GitHub, a single notification line «Доступна новая версия: vX.Y.Z» is shown.
- **Dashboard** — embedded FreeLLM web UI via WebView2.
- **About** — version, logos, autostart settings and manual "Check for updates" button.

### Automation
- Automatic start and restart of the `free-llm` server
- Silent background update check on startup (no noise when already up to date)
- System tray with context menu
- Windows autostart support

## Requirements

- Windows 10 or newer (64-bit)
- Installed `free-llm` (in PATH or in `C:\npm-global\free-llm.cmd`)
- WebView2 Runtime (installed automatically on first run)
- .NET 8 SDK only for building from source

The release `FreeLLM.exe` is a self-contained single-file build and does not require a separately installed .NET Runtime.

## Installation

1. Download `FreeLLM.exe` or the installer `FreeLLM-1.0.0.0-Setup.exe` from https://github.com/GrapeGG-developer/FreeLLM/releases/latest
2. Run `FreeLLM.exe` (or install via Setup)
3. On first run the app detects `free-llm` and starts the server

## Configuration

FreeLLM configuration is stored in `~/.free-llm/config.json`:

```json
{
  "host": "127.0.0.1",
  "port": 4000
}
```

The application automatically detects:
- `free-llm` path via `where.exe`
- Fallback path: `C:\npm-global\free-llm.cmd`

## Keyboard Shortcuts

- **F11** — toggle fullscreen mode
- **Drag** — move window (when not in fullscreen)

## System Tray

The application minimizes to the system tray:
- Double-click — show window
- Right-click — context menu:
  - Show window — display window
  - Open dashboard — open web interface
  - Restart free-llm — restart server
  - Start with Windows — Windows autostart
  - Exit — quit application

## Building from Source

1. Make sure .NET 8 SDK is installed
2. Clone the repository:
   ```bash
   git clone https://github.com/GrapeGG-developer/FreeLLM.git
   cd FreeLLM
   ```
3. Publish the self-contained single-file executable:

```bash
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

Output: `bin\Release\net8.0-windows\win-x64\publish\FreeLLM.exe`.

You can also run `build-and-run.bat`. Building the installer requires Inno Setup 6:

```bash
iscc "Installer\FreeLLM-Installer.iss"
```

## Technical Details

### Architecture

The application is built on:
- .NET 8 Windows Forms
- WebView2 for embedding the web interface
- WayUI (WayPalette, MetroWindow, MetroCaptionBar, MetroContentHost) — custom Metro-style UI
- Process management for the `free-llm` server

### Project Structure

```
FreeLLM/
├── FreeLLM.csproj       — project config (single-file, embedded assets)
├── Program.cs           — entry point
├── Config.cs            — paths, FreeLLM discovery, release URLs
├── WayUI/               — UI components
│   ├── MetroHost.cs     — app host, tray, server, updates
│   ├── MetroWindow.cs   — window (caption + content)
│   ├── MetroCaptionBar.cs — top tabs and active underline
│   ├── MetroContentHost.cs — pages and transition animation
│   ├── WayPalette.cs    — color palette
│   ├── TerminalBuffer.cs — terminal buffer
│   └── ...
├── www/                 — web assets
├── FreeLLM.Api/         — separate backend API
├── Installer/           — Inno Setup script
├── .github/workflows/   — CI and Release (GitHub Actions)
└── docs/                — documentation
```

### Update Check

Updates are checked via the GitHub Releases API:
- `https://api.github.com/repos/GrapeGG-developer/FreeLLM/releases/latest`
- The startup check is silent and writes to the terminal only when a newer version exists
- The "Check for updates" button on the About page shows the result manually

## License

© FreeLLM
