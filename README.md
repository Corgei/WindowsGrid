# WindowsGrid

**English** | [Tiếng Việt](README.vi.md)

WindowsGrid arranges windows on a grid with the mouse, and brings a saved window layout back with one
shortcut. It is built for Windows 11 and inspired by
[WindowGrid](http://windowgrid.net/) by Joshua Wilding, whose last release dates from 2016.

WindowsGrid is an independent implementation. It shares no code or artwork with WindowGrid and is
not affiliated with its author, nor with Microsoft.

[![WindowsGrid places three windows on a grid with the mouse, saves the layout, and restores it with one shortcut](docs/demo.gif)](https://youtu.be/5nOPmcgZ9Vg)

*WindowsGrid v1.3, recorded on Windows Server 2025.* **[Watch the v1.2 video on YouTube](https://youtu.be/5nOPmcgZ9Vg)**

## Download

Get `WindowsGrid.exe` from the [latest release](https://github.com/Corgei/WindowsGrid/releases/latest) and
run it. No installation is needed. From v1.3 the download is larger, about 150 MB, because it is no longer
compressed. In return WindowsGrid needs much less memory: about 50 MB instead of 130 MB when idle, measured on
Windows 11. The program is not signed, so Windows SmartScreen may show a warning.

## System requirements

| | Requirement |
| --- | --- |
| Operating system | Windows 11, 64-bit (x64) |
| .NET | Not needed; the download includes it |
| Disk space | About 150 MB (70 MB up to v1.2); an update needs up to 450 MB more for a moment |
| Permissions | A standard user account; no administrator rights |
| Input | A mouse with left and right buttons; a keyboard key can replace the right button |
| Internet | Only for updates, which are optional |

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

### Return a window to its original size

From v1.2, press **Ctrl+Alt+Backspace** to return the active window to the size and position that its
program first chose. The same command is in the menu of the notification area icon, under *Reset window
size*, for every open window.

- WindowsGrid notes the bounds when it first sees a window of a program open, and keeps them, because many
  programs reopen at the size you gave them last. To choose other bounds, arrange the window and pick it
  under *Use current size as original*.
- If a window was already open when WindowsGrid started, it returns to its bounds before the grid or
  Windows Snap changed it. If only you resized it by hand, the original is not known and nothing changes.
- The shortcut can be changed or removed in the settings.

### Save and restore a window layout

From v1.3, WindowsGrid can bring all your open windows back to their places at once.

1. Arrange your windows.
2. Choose *Window layouts* > *Save current layout...* in the menu of the notification area icon. Give the layout
   a name and clear the windows that you do not want in it.
3. Later, press **Ctrl+Alt+Home** or choose the layout in the same menu. *Undo last arrangement* returns the
   windows to where they were.

- You can save several layouts, for example one for the office and one for the laptop alone. *Layout for the
  shortcut* selects the one that the shortcut restores. The shortcut can be changed in the settings, and stays
  free for other programs until you save a layout.
- Only windows that are open are moved. WindowsGrid does not start programs, and tells you which are missing.
- Several windows of one program are told apart by their titles. If the titles have changed, for example in a
  browser after a restart, two of them can swap places.
- On another resolution or scale the windows keep their share of the screen. Windows on a monitor that is not
  connected stay where they are.
- Windows on other virtual desktops are not included. Windows placed with Windows Snap return to the same
  place, but no longer as a snap group.

## Features

- Grid from 1 x 1 to 64 x 64 cells, 12 x 6 by default, swapped on portrait monitors
- Multiple monitors with different scale factors
- Overlay with adjustable colors, opacity and blur
- Configurable keys and mouse buttons
- Interface in English and Vietnamese (from v1.1); follows the language of Windows unless you choose one
- Portable; can also install itself for the current user, without administrator rights
- Returns windows to their original size (from v1.2)
- Saves window layouts and restores them with one shortcut (from v1.3)
- Notice when a new version is published on GitHub. From v1.2 it can install the new version; it always asks
  first

## Limitations

- Windows of programs that run as administrator can only be arranged when WindowsGrid also runs as
  administrator.
- The grid works while the left button drags a window. The keyboard *Move* command in a window's
  system menu is not supported.

## Updates

From v1.2, WindowsGrid can update itself. Versions 1.0 and 1.1 can only open the download page, so replace
the program file by hand once.

1. Choose *Check for updates* in the menu of the notification area icon, or click the notice.
2. Choose *Update now*. WindowsGrid downloads the new version and compares it with the SHA-256 checksum that
   GitHub publishes for the release.
3. The new version starts and replaces the old one. If it does not start, the old one comes back.

The settings are kept. The previous version stays beside the program as `WindowsGrid.exe.old` until the next
start. The checksum detects a damaged download. It does not prove who made the file, because the program is
not signed. If the folder of the program is read-only, WindowsGrid offers the download page instead.

## Privacy

Low-level mouse and keyboard hooks detect the gesture. Input is neither stored nor sent anywhere.
To return windows to their original size, WindowsGrid keeps the paths of programs and the bounds of their
windows in `original-sizes.json` beside the settings. Saved layouts are in `layouts.json` in the same folder. They
contain the title of a window only when a program has several windows in the layout. The titles are encrypted
for your Windows account. These files never leave your computer.
The only network requests are the update check at `api.github.com`, which can be turned off, and the download
of a new version from `github.com` when you ask for it.

## Build

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```powershell
dotnet build WindowsGrid.slnx
dotnet test tests/WindowsGrid.Core.Tests
dotnet publish src/WindowsGrid.App -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -o artifacts/app
```

The end-to-end test takes over the mouse for about two minutes:

```powershell
dotnet run --project tests/WindowsGrid.E2E -- artifacts/app/WindowsGrid.exe artifacts/e2e
```

To test the update as well, publish a second build with `-p:Version=99.0 -o artifacts/newer` and add
`artifacts/newer/WindowsGrid.exe` as the third argument. This takes about two minutes more.

| Project | Contents |
| --- | --- |
| `src/WindowsGrid.Core` | Grid, gesture, settings, original sizes, layouts, updates and interface texts. No Windows dependencies. |
| `src/WindowsGrid.App` | Input hooks, window control, overlay, notification area icon and dialogs. |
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
