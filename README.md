# WindowsGrid

**English** | [Tiếng Việt](README.vi.md)

WindowsGrid arranges windows on a grid with the mouse. It is built for Windows 11 and inspired by
[WindowGrid](http://windowgrid.net/) by Joshua Wilding, whose last release dates from 2016.

WindowsGrid is an independent implementation. It shares no code or artwork with WindowGrid and is
not affiliated with its author, nor with Microsoft.

## Download

Get `WindowsGrid.exe` from the [latest release](https://github.com/Corgei/WindowsGrid/releases/latest) and
run it. No installation is needed. The program is not signed, so Windows SmartScreen may show a warning.

## System requirements

| | Requirement |
| --- | --- |
| Operating system | Windows 11, 64-bit (x64) |
| .NET | Not needed; the download includes it |
| Disk space | About 70 MB |
| Permissions | A standard user account; no administrator rights |
| Input | A mouse with left and right buttons; a keyboard key can replace the right button |
| Internet | Only for the optional update check |

What has been tested, and what has not:

| System | Status |
| --- | --- |
| Windows 11 x64 | Tested on a PC with build 26300 and two monitors at 100% scale |
| Windows Server 2025 x64 | Passes the automated end-to-end test |
| Windows 10 x64, version 1607 or later | Expected to work, not tested |
| Windows 11 on Arm | Expected to work through x64 emulation, not tested |
| 32-bit Windows, Windows 8.1 and earlier | Not supported |

On Windows 10, Microsoft [supports .NET 10](https://learn.microsoft.com/dotnet/core/install/windows) only on
Enterprise and LTSC editions. Other editions of Windows 10
[reached the end of support](https://learn.microsoft.com/lifecycle/products/windows-10-home-and-pro) on
October 14, 2025.

## How to use it

1. Drag a window by its title bar with the left button.
2. While dragging, hold the right button and point at the first cell.
3. Release the right button and drag to size the window.
4. Release the left button.

| Action while dragging | Default inputs |
| --- | --- |
| Pick the first cell, then resize | Right button, Space |
| Move along the grid without resizing | Middle button, Left Ctrl |
| Cancel and restore the window | Esc |

All inputs except Esc can be changed in the settings. Dragging without them works as usual,
including Windows Snap.

## Features

- Grid from 1 x 1 to 64 x 64 cells, 12 x 6 by default, swapped on portrait monitors
- Multiple monitors with different scale factors
- Overlay with adjustable colors, opacity and blur
- Configurable keys and mouse buttons
- Interface in English and Vietnamese (from v1.1); follows the language of Windows unless you choose one
- Portable; can also install itself for the current user, without administrator rights
- Notice when a new version is published on GitHub; nothing is downloaded automatically

## Limitations

- Windows of programs that run as administrator can only be arranged when WindowsGrid also runs as
  administrator.
- The grid works while the left button drags a window. The keyboard *Move* command in a window's
  system menu is not supported.

## Privacy

Low-level mouse and keyboard hooks detect the gesture. Input is neither stored nor sent anywhere.
The only network request is the update check to `api.github.com`, which can be turned off.

## Build

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```powershell
dotnet build WindowsGrid.slnx
dotnet test tests/WindowsGrid.Core.Tests
dotnet publish src/WindowsGrid.App -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -o artifacts/app
```

The end-to-end test takes over the mouse for about a minute:

```powershell
dotnet run --project tests/WindowsGrid.E2E -- artifacts/app/WindowsGrid.exe artifacts/e2e
```

| Project | Contents |
| --- | --- |
| `src/WindowsGrid.Core` | Grid, gesture, settings, update check and interface texts. No Windows dependencies. |
| `src/WindowsGrid.App` | Input hooks, overlay, notification area icon and settings window. |
| `tests/WindowsGrid.Core.Tests` | Unit tests. |
| `tests/WindowsGrid.E2E` | Performs the gestures on a real desktop. |

To publish a release, run the **Release** workflow on the Actions page and enter a version named
`v<major>.<minor>`, such as `v1.0` or `v1.2`. Pushing a tag with that name does the same.

## Contributing

Bug reports, ideas and pull requests are welcome. See [CONTRIBUTING.md](CONTRIBUTING.md).
For questions and general feedback, use [Discussions](https://github.com/Corgei/WindowsGrid/discussions).

## Support the project

WindowsGrid is free. If it helps you, you can support its development with a
[donation through PayPal](https://paypal.me/Corgei).

## Acknowledgments

Thanks to Joshua Wilding, whose WindowGrid introduced this way of arranging windows.

## License

Copyright (C) 2026 Corgei and contributors.

WindowsGrid is free software under the [GNU General Public License v3.0](LICENSE).
