# FreeLLM Project Structure

## Directory Layout

```
FreeLLM/
├── WayUI/                    # UI components (namespace FreeLLM.WayUI)
│   ├── MetroHost.cs          # App host: window, tray, server process, updates, About page
│   ├── MetroWindow.cs        # Borderless window: caption + content
│   ├── MetroCaptionBar.cs    # Top tabs, caption buttons, per-tab active underline
│   ├── MetroContentHost.cs   # Page host, slide/fade transition animation
│   ├── WayPalette.cs         # Color palette
│   ├── WayFonts.cs           # Font definitions
│   ├── TerminalBuffer.cs     # Terminal cell buffer
│   ├── TerminalView.cs       # Terminal rendering control
│   └── AssetLoader.cs        # Embedded image loader
│
├── Design/assets/            # Embedded UI artwork (Logo*.png/ico, Terminal/Dashboard/About/WayUILogo)
├── www/                      # Web assets embedded into the executable
├── FreeLLM.Api/              # Backend API (separate project)
│   ├── Controllers/          # API endpoints
│   ├── Hubs/                 # SignalR hubs
│   ├── Models/               # Data models
│   └── Services/             # Business logic
│
├── Installer/                # Inno Setup installer
│   └── FreeLLM-Installer.iss
├── Documentation/            # Project documentation
│   ├── STRUCTURE.md          # This file
│   └── FREEllm.md            # Application overview
├── docs/                     # Additional docs (README, API, examples, installation, Metro notes)
├── .github/workflows/        # CI (ci.yml) and Release (release.yml)
│
├── Config.cs                 # Configuration, free-llm discovery, GitHub URLs
├── Program.cs                # Application entry point
├── FreeLLM.csproj            # Main project file
├── FreeLLM.way               # Declarative UI reference spec
├── app.manifest              # Windows application manifest
└── build-and-run.bat
```

## Namespace Mapping

| Namespace | Directory | Purpose |
|-----------|-----------|---------|
| `FreeLLM` | root | Entry point, config |
| `FreeLLM.WayUI` | WayUI/ | UI host, controls, palette, terminal |

## Build Commands

```bash
# Build
dotnet build -c Release

# Run
dotnet run

# Publish self-contained single-file executable for distribution
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true

# Create installer (requires Inno Setup 6)
iscc "Installer/FreeLLM-Installer.iss"
```

Release output: `bin\Release\net8.0-windows\win-x64\publish\FreeLLM.exe`.

## Architecture

```
┌─────────────────────────────────────────────┐
│                  Program.cs                  │
│              (Entry Point)                   │
└──────────────────────┬──────────────────────┘
                       │
┌──────────────────────▼──────────────────────┐
│            WayUI/MetroHost.cs                │
│  Server process · Tray · Updates · Pages     │
└──────────────────────┬──────────────────────┘
                       │
┌──────────────────────▼──────────────────────┐
│         WayUI/MetroWindow.cs                 │
│  ┌────────────────────────────────────────┐  │
│  │ MetroCaptionBar (top tabs + underlines)│  │
│  ├────────────────────────────────────────┤  │
│  │ MetroContentHost (Terminal/Dashboard/  │  │
│  │                  About + animation)    │  │
│  └────────────────────────────────────────┘  │
└─────────────────────────────────────────────┘
```

Repository: https://github.com/GrapeGG-developer/FreeLLM
