# ShortcutBox

[简体中文](README.md) | English

A lightweight Windows shortcut organizer inspired by phone home-screen folders: each category is a desktop entry that opens a clean little window containing grouped shortcuts. Double-click any shortcut to launch it.

- Single EXE about **0.5 MB**, no installation, no ads, no network access, no third-party dependencies (uses the built-in .NET Framework 4.8 on Windows).
- UI available in **Simplified Chinese, English, Русский, 한국어, 日本語**.
- Developed and tested on Windows 11.

## Screenshots

| Light mode | Dark mode |
| --- | --- |
| ![Light mode](docs/screenshots/en-light.png) | ![Dark mode](docs/screenshots/en-dark.png) |

> Live screenshots of a sample group. Chinese UI screenshots are in the [Chinese README](README.md).

## Features

- **Multiple category entries on the desktop**: every group is a standard `.lnk` shortcut; create as many as you like.
- **Double-click to launch**: double-click a tile (or select it and press `Enter`) to launch the program; right-click "Run as administrator" is also available.
- **Fixed-cell drag (swap / gaps)**: every shortcut occupies a fixed grid cell. Drop onto another tile to swap the two positions, or drop onto an empty cell to move there and leave the old cell empty — other icons are never pushed aside. While dragging, the target cell is highlighted (solid outline = swap, dashed outline = move to an empty cell).
- **Rename**: `F2` or right-click → Rename, for both groups and shortcuts.
- **Dark mode**: a moon / sun button at the top right of every group and manager window switches light / dark instantly. The setting is global (all group windows, manager, dialogs and context menus) and is saved for next launch.
- **Exit the app**: a power button at the top right of every group and manager window closes all windows and terminates the process immediately; the regular close button still closes only that window.
- **Resizable group windows**: drag any edge or corner (minimum 540×420). The icon grid, title-bar buttons and scrollbar reflow live; the window size is saved per group and restored the next time that group is opened.
- **Multi-language UI**: Simplified Chinese, English, Русский, 한국어 and 日本語. Click the globe button at the top right of any group or manager window to switch; all open windows update immediately and the choice is stored in `data.json` (`Language`). On first run the UI follows the Windows display language.
- **Change icons**:
  - from an image file: PNG / JPG / JPEG / BMP / GIF / ICO;
  - extract from a program or icon library: opens the system icon picker for EXE / DLL / ICO files;
  - restore the default icon;
  - group icons can be changed too and automatically sync to the desktop entry.
- **View install folder**: right-click → Open install folder selects the program in File Explorer; right-click → Properties… shows target, arguments, working folder, install folder and source shortcut, with a button to copy the target path.
- **Adding shortcuts**: click "＋ Add" to multi-select `.lnk / .exe / .url / .bat / .cmd / .msi` or any file; you can also drag shortcuts, programs (EXE) or folders from your desktop or File Explorer onto **anywhere in the group window** (header, toolbar or icon area). Dropping is copy-only: it just records the target path and never moves or deletes the original file.
- **Automatic duplicates check**: adding the same target with identical arguments again is skipped.
- **Group manager**: create, open, rename, change icon, delete groups, and create / update / remove their desktop entries.
- **Single instance, multiple windows**: only one process runs at a time; opening different groups from desktop entries opens or activates windows inside that process.

## Quick Start

> **This repository does not contain build artifacts**: `dist\` is listed in `.gitignore` and is not uploaded to GitHub.
> After cloning, run `build.cmd` to generate `dist\ShortcutBox.exe` (and an identical Chinese-named copy). If you already have a compiled EXE, skip step 1.

1. Clone and build:
   ```bat
   git clone https://github.com/15666921260/shortcut-box.git
   cd shortcut-box
   build.cmd
   ```
2. Move the `dist` folder somewhere permanent (for example `D:\Tools\ShortcutBox\`), then run `ShortcutBox.exe` (or the identical `快捷盒子.exe`).
3. In the ShortcutBox manager click **＋ New group**, enter a name ("Also create a desktop entry for this group" is checked by default).
4. A desktop entry with that name appears, and the new group window opens automatically.
5. Click **＋ Add** to pick shortcuts, or drag shortcuts from your desktop into the window.
6. From now on, double-click the desktop entry to open the group; double-click a tile inside it to launch the app.

> Desktop entries store the path of the EXE that created them. If you move the app later, open it from the new location and click "Update desktop entry" in the group manager (or delete the old entry and create a new one).

## Shortcut Cheat Sheet

| Action | How |
| --- | --- |
| Open a shortcut | Double-click the tile / select it and press `Enter` |
| Change selection | Click / arrow keys, `Home`, `End` |
| Swap / move tiles | Drop onto another tile to swap positions, or onto an empty cell to move there and leave a gap (auto-scroll near edges) |
| Rename | `F2` (inline; `Enter` saves, `Esc` cancels) or right-click |
| Change / restore icon | Right-click → Change icon… |
| View install folder | Right-click → Open install folder, or right-click → Properties… |
| Remove a shortcut | `Delete` or right-click → Remove from group (asks for confirmation; does not uninstall the app) |
| Add program / shortcut | "＋ Add" button, or drag from the desktop / File Explorer onto any part of the window (copy-only, source untouched) |
| Close group window | `Esc` or the close button at top right |
| Move window | Drag a blank part of the title bar |
| Resize group window | Drag any edge or corner (min 540×420, remembered per group) |
| Toggle dark / light mode | Moon / sun button at top right (group and manager windows) |
| Switch UI language | Globe button at top right → 简体中文 / English / Русский / 한국어 / 日本語 |
| Exit the app (close all windows) | Power button at top right |
| New group (manager) | `Ctrl+N` |

## Data and Uninstall

- Data folder: `%APPDATA%\ShortcutBox\`
  - `data.json`: groups, shortcuts, ordering, icon references, dark mode (`DarkMode`), UI language (`Language`) and per-group window size (`WindowWidth` / `WindowHeight`);
  - `icons\`: group icons and custom shortcut icons.
- When you add a shortcut, its `.lnk` is resolved into "target program + arguments + working folder + icon" and stored independently, so deleting the original desktop `.lnk` later does not break it.
- Saving writes a temporary file and replaces the data file atomically. If `data.json` is corrupted it is backed up as `data.json.corrupt-<timestamp>` and the app starts with empty data.
- **Uninstall**: close the app, delete your groups in the manager (this also removes their desktop entries), then delete the app folder and `%APPDATA%\ShortcutBox`.

## Lightweight by Design

- EXE about 0.5 MB (about 364 KB of that is the embedded multi-size app icon); the runtime is the .NET Framework 4.8 that ships with Windows 10/11 — no installer, no bundled runtime, no background service, no autostart entry.
- One process hosts all group windows; private memory is about 40–65 MB with the manager and one group window open (mostly the WinForms runtime).
- Fully local: no network access, no telemetry.

## FAQ

**How are desktop entries implemented?**
They are ordinary `.lnk` files whose target is `ShortcutBox.exe --group <group ID>` and whose icon points to `%APPDATA%\ShortcutBox\icons\group_<ID>.ico`. You can copy, move or rename them like any shortcut; renaming a group renames and updates the entry the app created. If a file with that name already exists, the app uses names like `Name (2).lnk` and never overwrites existing files.

**Why can't I open the install folder for some shortcuts?**
Some system apps, Store apps or special `.lnk` files (for example ones whose arguments contain `shell:AppsFolder\...`) have no traditional install folder. The app shows a notice, and Properties… still shows the target path.

**An icon is missing, or I want the original icon back.**
Right-click → Change icon… → Restore default icon. Custom icons are copied into `%APPDATA%\ShortcutBox\icons\`, so they do not depend on the original image file.

**Windows says "Windows protected your PC" when I start it.**
This is a small locally built tool without a code-signing certificate, so SmartScreen may warn about a new unsigned EXE. Click "More info → Run anyway". All source code is in this repository for review and rebuilding.

**A desktop entry stopped working after I moved the EXE.**
Open the app from its new location and click "Update desktop entry" in the group manager to overwrite the old entry.

**Where do I switch the UI language?**
Click the globe button at the top right of any group window or the manager window and choose 简体中文 / English / Русский / 한국어 / 日本語. Each option is always written in its own language, so it is easy to find even if the current UI language is not yours. The change applies immediately and is saved.

## Development and Build

- Language / framework: C# (C# 5 syntax) + WinForms, targeting .NET Framework 4.8.
- Compiler: the built-in `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe`.

```bat
:: Rebuild (produces dist\ShortcutBox.exe and the identical Chinese-named copy)
build.cmd

:: Run the core self-tests (92 checks; uses an isolated sandbox, never touches your real desktop or data)
test.cmd
```

If `assets\app.ico` is missing, `build.cmd` first compiles a temporary bootstrap EXE, generates the icon with `--make-assets`, and then performs the real build.

### Project Layout

```text
src\                  Application source
  NativeMethods.cs    Win32 / Shell P/Invoke
  Models.cs           AppData / GroupData / ShortcutItem
  Storage.cs          JSON load/save and corruption recovery (JavaScriptSerializer)
  Localization.cs     UI string table (Simplified Chinese / English / Русский / 한국어 / 日本語)
  ShortcutResolver.cs .lnk resolution / creation (WScript.Shell) and importing
  IconService.cs      Icon extraction, image processing, default group icons, ICO writer
  DesktopEntryService.cs Desktop entry create / update / rename / remove
  ShellActions.cs     Launching, opening install folders, Shell helpers
  Theme.cs / BaseForm.cs / Controls.cs  Styling, font switching, borderless rounded forms, buttons, inputs
  IconGrid.cs         Icon grid (owner-drawn, fixed-cell swap/gap drag, wheel scroll, inline rename, file drop)
  GroupListControl.cs Group list control
  Dialogs.cs          New/rename, change icon and properties dialogs
  GroupWindow.cs      Group window
  ManagerWindow.cs    Group manager window
  Program.cs          Entry point, single-instance pipe, application context
tests\SelfTest.cs     Core logic self-tests (storage, lnk, icons, desktop entries, launching, localization, grid slots)
assets\               Generated app icon (app.ico / app.png)
docs\screenshots\     Runtime screenshots used in the READMEs
dist\                 Build output (generated by build.cmd, ignored via .gitignore, not in the repo)
```

### Debug Environment Variables

| Variable | Purpose |
| --- | --- |
| `SHORTCUTBOX_DATA_DIR` | Overrides the data folder (default `%APPDATA%\ShortcutBox`) |
| `SHORTCUTBOX_DESKTOP_DIR` | Overrides the desktop-entry folder (default: current user's Desktop) |

Both the self-tests and UI verification use these variables to keep sandbox data and entries away from the real desktop and data folder.

## Known Limitations

- Windows 10 / 11 only.
- Group windows can be resized and remember their size per group (min 540×420); the manager window has a fixed size. A scrollbar appears when shortcuts exceed the visible grid.
- Dark mode applies to the app's custom-drawn UI (windows, icon grid, dialogs, context menus). Native file dialogs, the system "Change Icon" dialog and message boxes follow Windows' own appearance.
- The app UI supports five languages, but text inside native dialogs and message boxes follows the Windows display language; the README is available in Simplified Chinese and English only.
- Resize handles cover 5 px along edges and 12 px at corners (at 100% scaling; scaled with DPI).
- When importing a `.lnk`, its target and arguments are resolved, but the advanced "Run as administrator" flag is not inherited (the app provides its own right-click "Run as administrator" instead).
- No autostart or cloud sync.

## License

MIT License. See [LICENSE](LICENSE).
