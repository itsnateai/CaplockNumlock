# CapsNumTray

[![GitHub Release](https://img.shields.io/github/v/release/itsnateai/CaplockNumlock)](https://github.com/itsnateai/CaplockNumlock/releases)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![.NET 10](https://img.shields.io/badge/.NET-10.0-purple)](https://dotnet.microsoft.com/)
[![Windows](https://img.shields.io/badge/platform-Windows%2010%2F11-0078D6)](https://github.com/itsnateai/CaplockNumlock)
[![GitHub Downloads](https://img.shields.io/github/downloads/itsnateai/CaplockNumlock/total)](https://github.com/itsnateai/CaplockNumlock/releases)

*LTR — Long-Term Release · one-click self-update built in.*

Caps Lock, Num Lock, and Scroll Lock tray indicators for Windows.

**Try it in your browser:** [itsnateai.github.io](https://itsnateai.github.io/#capsnumtray)

A lightweight system tray utility that shows the current state of your lock keys as independent tray icons. Left-click to toggle, right-click for options. Bright icon = ON, dim icon = OFF.

## Features

- **Independent tray icons** for Caps Lock, Num Lock, and Scroll Lock
- **Left-click to toggle** any lock key from the tray
- **Light theme support**: Automatic dim icon variants for light taskbar themes
- **Active icon color**: Green, monochrome, your Windows accent color, or a custom color
- **DPI-aware icons**: Crisp at any display scaling
- **Show/hide individual icons**: Scroll Lock hidden by default (opt-in)
- **On-screen display**: Floating tooltip shows state after toggle
- **Beep feedback**: Optional audible tone with adjustable volume (higher pitch = ON)
- **Run at startup**: One-click toggle via Settings
- **Explorer restart recovery**: Icons survive Explorer crashes
- **Settings dialog**: GUI for all options with OK/Apply/Cancel

## Screenshots

| Tray Icons | Tray Menu | Settings |
|:---:|:---:|:---:|
| ![Tray Icons](screenshots/caplocktrayicons.png) | ![Menu](screenshots/capslockmenu.png) | ![Settings](screenshots/capslocksettings.png) |

## Requirements

- Windows 10/11

<a id="download"></a>

## Download

Grab **[CapsNumTray.exe](https://github.com/itsnateai/CaplockNumlock/releases/latest)** from the latest release — single file, self-contained, no .NET runtime needed.

### Code signing

CapsNumTray uses the [SignPath Foundation](https://signpath.io/) for free code signing of open-source projects. Signed releases carry an Authenticode signature under the publisher name **itsnateai** and are verified by Windows before execution.

## Installation

### Option 1: Direct download

See [Download](#download) above.

### Option 2: WinGet (recommended)

```powershell
winget install itsnateai.CapsNumTray
winget upgrade itsnateai.CapsNumTray   # later, to update
```

WinGet installs stay current automatically. The in-app **Update** button detects WinGet installs and points you back at `winget upgrade` instead of trying to overwrite the managed binary.

### Option 3: Build from source

```bash
git clone https://github.com/itsnateai/CaplockNumlock.git
cd CaplockNumlock

# Framework-dependent (~155KB, requires .NET 10 runtime)
dotnet publish -c Release -r win-x64

# Self-contained single-file (~147MB, no runtime needed) — matches the release exe
dotnet publish -c Release --self-contained true -p:PublishSingleFile=true -r win-x64
```

Output: `bin/Release/net10.0-windows/win-x64/publish/CapsNumTray.exe`

### Self-update integrity

Releases publish a `SHA256SUMS` file alongside the exe. The in-app **Update** button downloads it, verifies the hash, and fails closed if anything is missing or doesn't match.

## Customization

Settings are stored in `CapsNumTray.ini` (auto-created next to the exe):

```ini
[Visibility]
ShowCaps=1
ShowNum=1
ShowScroll=0

[General]
ShowOSD=1
BeepOnToggle=0
BeepVolume=100

[Appearance]
ActiveIconColor=Green
```

| Key | Default | Description |
|-----|---------|-------------|
| `ShowCaps` | `1` | Show Caps Lock tray icon |
| `ShowNum` | `1` | Show Num Lock tray icon |
| `ShowScroll` | `0` | Show Scroll Lock tray icon |
| `ShowOSD` | `1` | Floating tooltip on toggle |
| `BeepOnToggle` | `0` | Audible tone on toggle |
| `BeepVolume` | `100` | Beep volume in percent (5-100) |
| `ActiveIconColor` | `Green` | Color of ON icons: `Green`, `Monochrome`, `Accent` or `#RRGGBB` |

## How It Works

CapsNumTray uses the Win32 `Shell_NotifyIconW` API directly (not `NotifyIcon`) to support multiple independent tray icons. A keyboard hook updates icons instantly, and a once-a-second `GetKeyState` check keeps them in sync if the hook misses a change or keys are toggled externally. Icons are DPI-aware via `GetDpiForWindow` and automatically re-added if Explorer restarts.

## Project Structure

| Path | Description |
|------|-------------|
| `CapsNumTray.csproj` | .NET 10 project file |
| `Program.cs` | Entry point — single-instance enforcement |
| `TrayApplication.cs` | Core app — Shell_NotifyIconW, WndProc, key toggling, menus |
| `IconManager.cs` | DPI-aware icon loading with 3-stage fallback |
| `ActiveIconColor.cs` | ON icon color choice and recoloring |
| `ConfigManager.cs` | INI file reader/writer |
| `OsdForm.cs` | Auto-hiding tooltip overlay |
| `SettingsForm.cs` | Settings GUI |
| `HelpForm.cs` | Help text window |
| `NativeMethods.cs` | Win32 P/Invoke declarations |
| `StartupManager.cs` | Startup shortcut management |
| `icons/*.ico` | 9 icon files (ON/OFF/Light variants) |

## Supporting This Project

This app is free and open source. If it saves you time, consider supporting continued development:

<p>
  <a href="https://buymeacoffee.com/itsnateai"><img src="https://img.shields.io/badge/Buy%20Me%20a%20Coffee-FFDD00?style=for-the-badge&logo=buy-me-a-coffee&logoColor=black" alt="Buy Me a Coffee"></a>
</p>

- **[Buy Me a Coffee](https://buymeacoffee.com/itsnateai)** — one-time support

You can also build from source for free — see the build instructions above.

---

## License

[MIT](LICENSE)
