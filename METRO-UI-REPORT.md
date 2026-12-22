# Metro UI Report

## Overview

FreeLLM uses a Metro/Windows 8 inspired Windows Forms UI: a compact caption bar with three top tabs and a full-size content area. The tile home screen, status pill, bottom branding bar and separate Settings tab have been removed.

## Current UI

### Components
- **MetroWindow.cs** — borderless window with `Caption` (top) and `Content` (fill)
- **MetroCaptionBar.cs** — application logo/title, minimize/maximize/close, top tabs Terminal / Dashboard / About, per-tab active underline
- **MetroContentHost.cs** — hosts pages, fills all space under the caption bar, animates page switches
- **MetroHost.cs** — application host: server process management, terminal, WebView2 dashboard, About page, tray icon, autostart, update check
- **TerminalBuffer.cs / TerminalView.cs** — terminal rendering
- **AssetLoader.cs** — loads embedded images from the single-file executable
- **WayPalette.cs / WayFonts.cs** — colors and typography

### Navigation
- Only top tabs are used; there is no back button and no tile grid
- Startup page is **Terminal**
- Page switch uses a 180 ms ease-out slide/fade animation
- Active tab underline colors:
  - Terminal: `#D97757`
  - Dashboard: four segments `#4285F4`, `#EA4335`, `#FBBC05`, `#34A853`
  - About: gradient `#3B82F6` → `#22D3EE`

### Typography and Colors
- Font family: Segoe UI Thin / Segoe UI
- Surface: `#0C0C0C`
- Elevated surface: `#1C1C1C`
- Text: `#F0F0F0`
- Secondary text: `#AAAAAA`
- Accent: `#D97757`
- Lines: `#2D2D2D`

### Terminal
- Displays only `free-llm` stdout addressed with `[free-llm]` and stderr with `[ошибка]`
- Silent startup update check adds a single line «Доступна новая версия: vX.Y.Z» when a newer release exists
- No internal UI/launcher/status/health/webview diagnostics

### About page
- Top row: `Logo3.png` and embedded `WayUILogo.png` (256x256, "POWERED BY WAY UI")
- Description: «Построено на движке WayUI»
- Version, copyright, repository link, autostart checkbox, manual update check
- Bottom logo: `Logo2.png`

### Branding
- Top-left corner keeps `Logo3.png` and the «FreeLLM» title
- Web assets in `www/` contain no third-party brand mentions
- Engine/brand attribution is shown only on the About page

### Embedded assets
All images (`Logo3.png`, `Logo2.png`, `WayUILogo.png`, `Terminal.png`, `Dashboard.png`, `About.png`, etc.) and `www/` assets are embedded into the single-file `FreeLLM.exe`.

## Build and Run

```bash
dotnet build -c Release
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

Run `bin\Release\net8.0-windows\win-x64\publish\FreeLLM.exe`.

Release artifacts are published on GitHub Releases: https://github.com/GrapeGG-developer/FreeLLM/releases/latest
