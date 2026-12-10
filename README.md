# Jiguda's Stickies

**A fast, offline-first sticky-notes app for Windows, modelled on Stickies 10.2a.**

![Platform](https://img.shields.io/badge/platform-Windows%2010%20%7C%2011-0078D6?style=flat-square)
![.NET Framework](https://img.shields.io/badge/.NET%20Framework-4.8-512BD4?style=flat-square)
![C#](https://img.shields.io/badge/C%23-5.0-239120?style=flat-square)
![Licence](https://img.shields.io/badge/licence-MIT-green?style=flat-square)
![Version](https://img.shields.io/badge/version-1.7.0.1-blue?style=flat-square)

<p align="center">
  <img src="screenshots/note.png" width="330" alt="A note with rich text, formatting toolbar and title bar">
  <img src="screenshots/manage-notes.png" width="620" alt="Manage notes with a section rail, search, sorting and a live preview">
</p>

Jiguda's Stickies keeps your notes on the desktop and out of your way. It lives
in the notification area, opens instantly, and stores everything in plain,
readable XML that you own. Notes can be always on top, rolled up, locked,
coloured, made transparent and arranged anywhere on screen. They support rich
text, pasted pictures, recurring alarms, sleep timers, a full manager with
sections and a calendar, local backups, two-way sync between PCs, and import
from the original Stickies 10.x.

It is written from scratch in C# 5 for .NET Framework 4.8. There is no
Electron, no runtime to install, no account, no telemetry and no third-party
package.

---

## At a glance

| | |
| --- | --- |
| **Platform** | Windows 10 and Windows 11 |
| **Runtime** | .NET Framework 4.8 (included with Windows) |
| **Download size** | ~250 KB application, ~285 KB installer |
| **Data format** | Human-readable XML |
| **Default storage** | `%APPDATA%\JigudasStickies` |
| **Portable mode** | Everything in a `Data` folder beside the exe |
| **Network access** | None unless you enable cloud sync |
| **Licence** | MIT |

---

## Screenshots

The pictures below use demo notes rendered by `--screenshots` against a
throw-away profile; they contain no real note data.

### Notes on the desktop

<p align="center">
  <img src="screenshots/note.png" width="360" alt="A green note showing bold and italic rich text, a formatting toolbar and a title bar">
</p>

Each note has its own colour, size, position, opacity, always-on-top state and
roll-up state. The toolbar carries bold, italic, underline, strike, alignment,
text colour, bullets and pictures. Everything is saved as it changes.

### Manage notes

![Manage notes](screenshots/manage-notes.png)

The manager has a section rail (All notes, Notes, Sleeping, Recurring, Closed,
Calendar, Search), counts, sorting, a live preview and section-specific
actions. Multi-select lets you wake, sleep, recolour, print or delete several
notes at once.

### Recurring alarms and sleep

<p align="center">
  <img src="screenshots/recurrence.png" width="420" alt="Set recurrence window with daily, weekly, monthly, yearly and every options">
  <img src="screenshots/sleep.png" width="300" alt="Sleep note window with for, until and until-alarm choices">
</p>

Five recurrence modes with real calendar maths, and the full Stickies sleep
menu with custom periods, "until tomorrow", "until the alarm sounds" and
on-wake behaviour.

### Settings and backup

<p align="center">
  <img src="screenshots/settings-desktop.png" width="330" alt="Settings desktop page">
  <img src="screenshots/settings-alerts.png" width="330" alt="Settings alerts page with wake and alarm sounds">
  <img src="screenshots/backup-sync.png" width="330" alt="Backup and sync window">
</p>

Settings control desktop behaviour, new-note defaults, alerts, hotkeys, backup
and sounds. Backup, restore and cloud sync share one tabbed window.

---

## Features

### Notes

* Rich text: bold, italic, underline, strike-through, bullets, numbered lists,
  alignment, text colour and highlight colour.
* Eight note colours, adjustable transparency, always-on-top, lock contents
  and roll-up to the title bar.
* Pictures: paste with `Ctrl+V` or the **Image** button, then drag to move,
  drag the corner to resize, rotate in 90° steps or remove. Pictures are stored
  inside the note and travel with backups and sync.
* Inline calculator: type an expression and press `=` to append the result.
* Spell check using the checker built into Windows, with suggestions,
  Replace, Ignore and Cancel.
* Per-note custom titles, plus automatic titles from the first line and the
  time the note was last changed.
* Automatic scroll bar when the text outgrows the note.
* Snap notes together while moving and resizing, with configurable distance
  and gap.
* Notes can follow the active virtual desktop, so they appear to be present
  on all desktops.

### Alarms and sleep

* One-off alarms or repeating alarms: **daily**, **weekly** (pick weekdays),
  **monthly** (day of month, or "first/second/… Tuesday"), **yearly**, or
  **every N** minutes, hours, days, weeks, months or years.
* An optional start and end date, with validation: an end before the start is
  refused with an explanation, and the first alarm is the first real
  occurrence on or after the start.
* When an alarm fires, the note itself opens and its sound plays. Dismiss it,
  or snooze for 5, 15 or 60 minutes. Optional jiggle, title-bar flash and a
  looping sound.
* Nine built-in alarm sounds, or browse to any `.wav` file.
* The full Stickies **Sleep** menu: minutes, hours, days, weeks, months and
  years in the familiar amount list, "Until tomorrow 9:00", "Until alarm
  sounds", "Other time…" and "Wake now".
* On wake you can trigger the alarm, play a sound and put the note on top.
* Sleeping notes disappear and come back by themselves; their title shows the
  wake time, and alarms wake them immediately.

### Manage notes

* Section rail with All notes, Notes, Sleeping, Recurring, Closed, Calendar and
  Search, each with a count.
* Sorting by title, date modified, wake date or date closed.
* Live preview with the note's text, colour, alarm and sleep information.
* Calendar month view showing the notes due on the selected day.
* Search across titles and text.
* Section limits control how many notes each list shows; `0` means no limit.
  Nothing is deleted when a limit changes.
* Multi-select actions: wake permanently, wake a copy, clear recurring, lock,
  print, save content, sleep, recurrence, close, restore, delete, duplicate,
  recolour and properties.
* Closing a note with its **X**, Alt+F4 or **Close note** files it under
  **Closed**, where it can be restored. **Delete note** remains the separate,
  confirmed, permanent action.

### Backup, restore and sync

* One-click local backups, automatic backups on a timer and retention pruning.
* Restore from any backup, with a `prerestore` safety copy taken first.
* Two-way sync between PCs through a synced folder (OneDrive, Google Drive,
  Dropbox, a network share) or a WebDAV server (Nextcloud, ownCloud, Synology,
  Box…).
* The sync merge works per note: new notes on either side are kept, the newest
  edit wins, and deletions are remembered as tombstones so they do not come
  back.
* WebDAV passwords are encrypted with Windows DPAPI for the current user.
* Upload and download escape hatches, plus optional sync on start and exit.
* All cloud, backup, restore and import work runs on worker threads, so an
  offline drive cannot freeze the windows.

### Import from Stickies 10.x

* Reads `%APPDATA%\Stickies\stickies.db` (or another file) through the SQLite
  library that ships with Windows.
* Keeps text, formatting, colour, position, size and timestamps.
* Read-only on the old database, and safe to run again: notes already imported
  are skipped.
* A `preimport` safety copy of your current notes is taken first.

### Printing

* `Ctrl+P` in a note, or **Print...** on its menu, opens the Windows print
  dialog.
* **Print...** in Manage notes prints every selected note.
* Text is word-wrapped to the printable width and long notes continue on
  further pages instead of being cut off.
* A friendly message appears when no printer is installed or the Print Spooler
  is stopped, and the reason is written to the log.

### System integration

* Global hotkeys that work while another program is in front, with automatic
  fallback combinations.
* Tray icon with a full menu and configurable single-click behaviour.
* Optional Start with Windows (set by the installer or in Settings).
* File associations for `.stt` and `.ssk`.
* Single instance per profile.
* Keeps notes on the active virtual desktop without blocking on Explorer.
* DPI-aware, with high-contrast title bars on every note colour.

---

## Requirements

* Windows 10 or Windows 11.
* .NET Framework 4.8 — already present on a fully updated Windows 10/11.
* No administrator rights are needed to run the portable build. The installer
  offers a per-user installation by default.

---

## Install

### Installer (recommended)

Download or copy **`dist/Install-JigudasStickies.exe`** and run it. It is a
single self-contained file: the application and its icon are embedded.

The setup window lets you choose:

* the install folder (default `%LOCALAPPDATA%\Programs\Jiguda's Stickies`),
* a desktop shortcut, a Start Menu entry and a taskbar shortcut,
* **Start with Windows**,
* launching the app when setup finishes.

It registers an **Uninstall** entry in Windows Settings > Apps and writes
`Uninstall.exe` into the install folder. Your notes are never touched by
installing, upgrading or uninstalling.

### Portable / USB / cloud folder

Download **`dist/JigudasStickies-Portable.zip`**, extract it anywhere — a USB
stick, a synced folder, a network share — and run `JigudasStickies.exe`.

The folder looks like this:

```
Portable\
  JigudasStickies.exe
  portable.txt        switches the app to portable mode
  Data\
    notes.xml         every note; created on first run
    settings.xml      preferences and sync settings; created on first run
    Backups\          local backups
    Sounds\           the nine built-in alarm sounds
```

Because `portable.txt` sits next to the exe, all data stays in `Data\`: no
registry entries and no `%APPDATA%` files. Move the folder to another PC and
your notes come with it.

### From source

```
git clone <repository-url>
cd Jiguda-Stickies
powershell -ExecutionPolicy Bypass -File build.ps1
```

The build needs no SDK, MSBuild, NuGet or Visual Studio — only the C# compiler
that ships with .NET Framework. See [Building and testing](#building-and-testing).

---

## Quick start

| Action | How |
| --- | --- |
| New note | `Ctrl+Alt+N`, tray double-click, note menu, or Manage > New |
| Manage notes | `Ctrl+Alt+M`, tray menu, or note menu > **Manage notes...** |
| Move / resize a note | drag the title bar / drag any edge or corner |
| Roll up or down | double-click the title bar, or the note menu |
| Full note menu | the `...` button, right-click the title bar, or right-click in the text |
| Always on top, colour, opacity, lock | the note menu |
| Alarm / recurrence | note menu > **Alarm...** |
| Sleep | note menu > **Sleep** |
| Print the note | `Ctrl+P`, or note menu > **Print...** |
| Backup, restore, sync, import, guide | note menu or tray menu > **Backup & sync...** |
| Show / hide every note | `Ctrl+Alt+H` |
| Back up now | `Ctrl+Alt+B` |
| Sync now | `Ctrl+Alt+S` |
| Quick guide | `Ctrl+Alt+G` |
| Exit | tray menu > **Exit** |

Global hotkeys work while another program has focus. If another program owns a
`Ctrl+Alt` combination (remote-control and mouse-sharing tools often do), the
app falls back to `Ctrl+Shift+…` and then `Ctrl+Alt+Shift+…`. The combination
actually registered is written to the log.

---

## Where your data lives

Everything is in `%APPDATA%\JigudasStickies` (or the portable `Data\` folder):

```
notes.xml             every note and its state
settings.xml          preferences and sync settings
Backups\              timestamped backup copies
Sounds\               the built-in alarm sounds, created on first run
jigudas-stickies.log  diagnostics
```

* Notes are ordinary XML — you can read, copy and back them up with any tool.
* No telemetry, no accounts, no analytics and no network access unless you
  turn on cloud sync.
* The cloud copy is *not* encrypted at rest; use storage you trust. WebDAV
  passwords are encrypted with Windows DPAPI for your Windows account.
* Set `JIGUDAS_STICKIES_HOME` to use a different data folder (the test harness
  uses this to keep throwaway profiles).

---

## Building and testing

```
powershell -ExecutionPolicy Bypass -File build.ps1
```

The script:

1. compiles every `src\*.cs` into `dist\JigudasStickies.exe`;
2. runs the headless self-test (70 checks) and fails the build on any error;
3. compiles `installer\Installer.cs` into `dist\Install-JigudasStickies.exe`,
   embedding the app and icon;
4. refreshes `dist\Portable\` and `dist\JigudasStickies-Portable.zip`.

The sources are deliberately **C# 5** compatible (no interpolation, no null
conditional operator, no tuples, no auto-property initializers) so the
framework's built-in `csc.exe` can compile them without a modern SDK.

Useful switches:

```
JigudasStickies.exe --selftest [log]       70 headless checks
JigudasStickies.exe --smoke                start the real UI, then exit
JigudasStickies.exe --uismoke [folder]     render every window, check layout, drive dialogs
JigudasStickies.exe --screenshots [folder] render the documentation pictures
JigudasStickies.exe --printtest [file.pdf] print a sample note through a real driver
```

`--uismoke` currently runs **50 checks**, including layout checks for clipped
or overlapping controls, and writes PNGs of every window. `--printtest` prints
to **Microsoft Print to PDF** when that printer is installed and skips
cleanly when it is not.

---

## Project layout

```
src\            application source, one file per component
installer\      self-contained setup program
docs\           user guide, feature list, build notes and troubleshooting
screenshots\    pictures used by this README
dist\           ready-to-run builds (exe, installer, portable zip)
build.ps1       build + self-test + packaging
```

See [`docs/FILES.md`](docs/FILES.md) for a description of every file.

---

## Documentation

| Document | What it covers |
| --- | --- |
| [`docs/FEATURES.md`](docs/FEATURES.md) | Complete feature list |
| [`docs/GUIDE.md`](docs/GUIDE.md) | User guide, matching the in-app Quick guide |
| [`docs/MANAGE.md`](docs/MANAGE.md) | Sections, limits, search and the context menu |
| [`docs/SLEEP.md`](docs/SLEEP.md) | Sleep amounts, custom periods and waking |
| [`docs/SYNC.md`](docs/SYNC.md) | Sync transports and merge rules |
| [`docs/IMPORT.md`](docs/IMPORT.md) | Importing from Stickies 10.x |
| [`docs/INSTALL.md`](docs/INSTALL.md) | Installer, shortcuts and uninstall |
| [`docs/PORTABLE.md`](docs/PORTABLE.md) | Portable edition and cloud folders |
| [`docs/HOTKEYS.md`](docs/HOTKEYS.md) | Global hotkeys and fallback combinations |
| [`docs/BUILD.md`](docs/BUILD.md) | Building, switches and build problems |
| [`docs/TROUBLESHOOTING.md`](docs/TROUBLESHOOTING.md) | Diagnostics, logs and recovery |
| [`docs/IDEAS.md`](docs/IDEAS.md) | Possible future features |

See [`CHANGELOG.md`](CHANGELOG.md) for the version history.

---

## Compatibility and limitations

* Windows only. The UI is WinForms and the integration uses Win32 APIs.
* Notes are plain XML and are not encrypted. If you need encryption at rest,
  use an encrypted volume for the data folder.
* Printing is text-only; pictures in a note are not printed.
* One instance runs per profile. Use a second profile via
  `JIGUDAS_STICKIES_HOME` if you need two independent sets of notes.
* The cloud file is a complete `notes.xml`; very large note collections mean a
  larger upload, although the merge itself is per note.
* Deliberately out of scope (present in the original Stickies): skins, a
  global text-search hotkey, a COM/`WM_COPYDATA` automation API, attachments
  and encrypted backups.

---

## Troubleshooting

| Problem | Fix |
| --- | --- |
| Nothing appears after starting | Look in the notification area. Double-click the tray icon, or press `Ctrl+Alt+H`. |
| A note "disappeared" | It may be sleeping or closed: open Manage notes and check **Sleeping** / **Closed**. |
| Global hotkey does nothing | Another program owns the combination. The log shows the fallback that was registered; change it in Settings > Hotkeys. |
| A dialog is behind a note | Notes drop out of always-on-top while a dialog is open; if a third-party always-on-top tool is involved, close it or use the taskbar. |
| Sync fails | Check the folder or WebDAV URL, user name and password with **Test**. Offline drives simply time out; nothing is lost. |
| Print does nothing | Make sure a printer is installed and the Print Spooler service is running. The reason is written to `jigudas-stickies.log`. |
| Build says the exe is in use | The app is running. Exit it from the tray and rebuild. |

The log at `jigudas-stickies.log` records startup, hotkeys, backup/sync results,
printing and errors. Attach it (with any private note text removed) to a bug
report.

---

## Contributing

Bug reports and pull requests are welcome. Please read
[`CONTRIBUTING.md`](CONTRIBUTING.md) first. In short:

* search existing issues before opening a new one;
* include the version, Windows version and the relevant log lines;
* run `build.ps1` before sending a change — the self-test must stay green;
* keep the code C# 5 compatible and dependency-free.

Security problems should be reported privately as described in
[`SECURITY.md`](SECURITY.md).

---

## Licence

MIT. See [`LICENSE`](LICENSE).

Jiguda's Stickies is an independent rewrite inspired by the behaviour of
Stickies 10.2a. It is not affiliated with, endorsed by or derived from the
original Stickies application; no original code or assets are included.
