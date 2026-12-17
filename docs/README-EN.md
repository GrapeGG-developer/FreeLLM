# FreeLLM Dashboard

## Description

FreeLLM Dashboard is a lightweight application for managing a local LLM (Large Language Model) interface. It provides a convenient Metro/Windows 8 style interface with tiles for interacting with the FreeLLM server.

## Features

### 🎨 Metro UI
- Completely redesigned Metro/Windows 8 style interface
- Large square tiles (200x200px)
- Minimal design focused on content
- Fullscreen mode (press F11 to toggle)

### 🖥️ Functionality
- **Terminal** - Terminal for viewing command line logs
- **Dashboard** - FreeLLM web interface in embedded browser
- **Settings** - Autostart and configuration settings
- **About** - Application information

### 🔧 Automation
- Automatic start and restart of FreeLLM server
- Server status monitoring
- System tray with context menu
- Windows autostart support

## Requirements

- Windows 10 or newer
- .NET 8 Runtime
- Installed FreeLLM (in PATH or in C:\npm-global)
- WebView2 (installed automatically on first run)

## Installation

1. Download the latest version of FreeLLM Dashboard
2. Extract the archive to a convenient location
3. Run `FreeLLM.exe`
4. On first run, the application will automatically detect FreeLLM

## Configuration

FreeLLM configuration is stored in `~/.free-llm/config.json`:

```json
{
  "host": "127.0.0.1",
  "port": 4000
}
```

The application automatically detects:
- FreeLLM path via `where.exe`
- Alternative path: `C:\npm-global\free-llm.cmd`

## Keyboard Shortcuts

- **F11** - Toggle fullscreen mode
- **Drag** - Move window (when not in fullscreen)

## System Tray

The application minimizes to the system tray:
- Double-click - show window
- Right-click - context menu:
  - Show window - display window
  - Open dashboard - open web interface
  - Restart free-llm - restart server
  - Start with Windows - Windows autostart
  - Exit - quit application

## Building from Source

1. Make sure you have .NET 8 SDK installed
2. Clone the repository
3. Run the build script:

```batch
build-and-run.bat
```

Or manually:

```bash
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o bin\Release\net8.0-windows\win-x64
```

## License

© 2024 GrapeScript

## Technical Details

### Architecture

The application is built on:
- .NET 8 Windows Forms
- WebView2 for embedding web interface
- WayUI - custom Metro-style UI framework
- Process management for FreeLLM server

### Project Structure

```
FreeLLM/
├── FreeLLM.csproj      - Project configuration
├── Program.cs          - Entry point
├── Config.cs           - Configuration and FreeLLM discovery
├── WayUI/              - UI components
│   ├── MetroHost.cs    - Metro UI host
│   ├── WayHost.cs      - WayUI host
│   ├── MetroTileGrid.cs - Metro tile grid
│   ├── WayPalette.cs   - Color palette
│   ├── TerminalBuffer.cs - Terminal buffer
│   └── ...
├── FreeLLM.way        - Declarative UI specification
└── docs/               - Documentation
```

### API Integration

The application interacts with FreeLLM via:
- HTTP API on port 4000
- WebSocket for real-time updates
- Health check endpoint: `/health`