# FreeLLM Dashboard

## Overview

FreeLLM is a lightweight local LLM dashboard for Windows. It manages the `free-llm` server process, shows its terminal output, embeds the web dashboard, integrates with the system tray, and includes a built-in update check.

Repository: https://github.com/GrapeGG-developer/FreeLLM

## Features

- **Metro UI** — Windows 8-inspired top tab bar with Terminal, Dashboard and About pages
- **Terminal by default** — the app opens on the Terminal page; only `free-llm` stdout/stderr and new-version notices are logged
- **Smooth page transitions** — animated switch between pages with per-tab active underlines
- **System Tray** — runs in background with tray icon and context menu
- **Server Management** — starts and automatically restarts the `free-llm` server
- **Built-in Dashboard** — WebView2 embeds the web interface directly in the app
- **About page** — version info, logos (including WayUI), autostart setting and manual update check
- **Auto-start** — optional Windows auto-start via registry
- **Update Check** — silent check on startup (notifies only when a newer release exists) and manual check in About

## System Requirements

- Windows 10/11 (64-bit)
- `free-llm` CLI installed (via npm)
- WebView2 Runtime
- Release `FreeLLM.exe` is self-contained; .NET 8 SDK is only needed to build from source

## Installation

### From GitHub Releases

1. Go to https://github.com/GrapeGG-developer/FreeLLM/releases/latest
2. Download `FreeLLM.exe` for a portable single-file run, or `FreeLLM-1.0.0.0-Setup.exe` for the installer
3. Run the executable and optionally enable auto-start with Windows

### Manual Build

1. Install .NET 8 SDK
2. Install `free-llm`: `npm install -g free-llm`
3. Clone the repository: `git clone https://github.com/GrapeGG-developer/FreeLLM.git`
4. Publish:
   ```bash
   dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
   ```
5. Run `bin\Release\net8.0-windows\win-x64\publish\FreeLLM.exe`

## Configuration

FreeLLM Dashboard reads its configuration from `~/.free-llm/config.json`:

```json
{
  "host": "127.0.0.1",
  "port": 4000
}
```

## Architecture

FreeLLM consists of two parts:

1. **GUI Application** (this project) — Windows Forms app with Metro UI
2. **free-llm** — Node.js CLI that manages local LLM inference

The GUI launches the CLI, monitors it in the background, and provides a dashboard interface.

## Update System

FreeLLM checks for updates via the GitHub Releases API:
- Endpoint: `https://api.github.com/repos/GrapeGG-developer/FreeLLM/releases/latest`
- URL constants live in `Config.cs` (`GitHubOwner`, `GitHubRepo`, derived URLs)
- On startup the check runs silently in the background and only adds «Доступна новая версия: vX.Y.Z» to the terminal when a newer release exists
- The "Проверить обновления" button on the About page performs a manual check

## License

Copyright (c) FreeLLM. All rights reserved.
