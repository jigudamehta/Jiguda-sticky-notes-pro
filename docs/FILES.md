# Every file in this folder

## Root

| File | Purpose |
| --- | --- |
| `README.md` | Overview, screenshots, quick start, folder layout and documentation index |
| `LICENSE` | MIT licence |
| `CHANGELOG.md` | Version history |
| `CONTRIBUTING.md` | How to report a problem, build and send a change |
| `SECURITY.md` | How to report a security problem privately |
| `.gitignore` | Files Git should not track |
| `.gitattributes` | Line-ending normalization rules |
| `build.ps1` | Compiles the app + installer, runs 70 headless checks, refreshes the portable edition and zip |

## `src\` — application source (C# 5)

| File | Purpose |
| --- | --- |
| `Brand.cs` | Assembly attributes and all user-visible brand strings, data folder name, env var names, portable marker |
| `AppPaths.cs` | Resolves the data root: env override → portable `Data\` → `%APPDATA%`; one-time migration from the old profile |
| `AppSettings.cs` | Preferences, cloud sync settings, per-section limits, DPAPI password encryption, XML load/save |
| `Model.cs` | `Note`, `NoteImage`, `Tombstone`, `NoteStore` and the sync merge engine; `notes.xml` root is `<StickiesClone>` for compatibility |
| `StickyApp.cs` | Application controller: startup, save scheduling, note windows, tray, hotkeys, backup, restore, sync, import, dialogs and topmost handling |
| `Program.cs` | Entry point, single-instance mutex, and the `--selftest`, `--smoke`, `--manage`, `--uismoke`, `--screenshots` and `--printtest` switches |
| `NoteForm.cs` | A note window: title bar, drag/resize, roll up/down, formatting toolbar (bold/italic/underline/strike/bullet), pasted pictures with move/resize/rotate, full context menu, Sleep submenu, alarm editing |
| `StickyApp`-related dialogs below | |
| `AlarmForm.cs` | Legacy single-alarm dialog, kept for reference; alarms are set with `RecurrenceForm` |
| `AlarmPopup.cs` | Legacy reminder window, kept for reference; the note itself now opens and rings |
| `SleepForm.cs` | The "Other time..." sleep dialog (for / until / until alarm + wake options) |
| `SettingsForm.cs` | Category windows and settings pages for desktop, new notes, alerts, app, hotkeys, backup & sync and sounds |
| `SectionLimitsForm.cs` | "How many notes stay in each section" dialog |
| `RecurrenceForm.cs` | Stickies-style Set recurrence window (daily/weekly/monthly/yearly/every + wake options) |
| `ExpressionEvaluator.cs` | Safe arithmetic parser for the inline `=` calculator |
| `SpellingForm.cs` | Suggestion / Replace / Ignore dialog for spell check |
| `WindowsSpellCheck.cs` | COM wrapper around the spell checker built into Windows |
| `ManageForm.cs` | The Stickies-style manager: section rail, list, sort, preview, calendar, section-aware context menu |
| `BackupSyncForm.cs` | Tabbed Backup / Cloud sync / Quick guide window |
| `RestoreForm.cs` | Lists backups with date, kind and size; restores with a safety copy |
| `GuideForm.cs` | Full guide text and the short `GuideBrief()` used in the Backup & sync tab |
| `TrayController.cs` | Notification-area icon and its menu |
| `HotkeyWindow.cs` | Global hotkey registration with fallback chains |
| `Theme.cs` | Note colours, names and contrasting text colour |
| `Sounds.cs` | Generates the nine built-in WAV files, resolves custom sounds, plays/stops audio |
| `BackupService.cs` | Timestamped backups, retention pruning, listing and restore |
| `CloudSync.cs` | Folder and WebDAV transports plus the two-way merge orchestration |
| `LegacyImport.cs` | Reads the Stickies 10.x SQLite database via `winsqlite3.dll`, converts RTF/colour/time/geometry |
| `SelfTest.cs` | 70 headless checks for storage, backups, merge, sounds, section limits, closed notes, recurrence, sleep, printing and real DB import |
| `NotePrinter.cs` | Prints one or more notes: plain text word-wrapped to the page, paginated so nothing is lost, shared by the note and Manage print commands |
| `PrintTest.cs` | `--printtest`: prints a long sample note through a real printer driver (Microsoft Print to PDF) to verify the whole print path |
| `RecurrencePlan.cs` | Recurrence rules (daily/weekly/monthly/yearly/every), first-occurrence maths and validation, tested headlessly |
| `UiSmoke.cs` | `--uismoke`: renders every window to a PNG, flags overlapping/clipped controls and drives the recurrence and sleep dialogs; `--screenshots` adds demo notes for the documentation pictures |
| `VirtualDesktops.cs` | Keeps note windows on the active virtual desktop; the shell COM calls run on a helper thread so a busy Explorer cannot freeze the notes |
| `app.manifest` | DPI awareness and Common Controls 6 |
| `app.ico` | Multi-size application icon (16–256 px) |

## `installer\`

| File | Purpose |
| --- | --- |
| `Installer.cs` | Self-contained setup program: embeds the app + icon, installs files, creates shortcuts, Start with Windows, uninstall registration and removal |

## `dist\` — ready-to-use binaries

| File | Purpose |
| --- | --- |
| `JigudasStickies.exe` | The application |
| `Install-JigudasStickies.exe` | Setup program for this or another PC |
| `JigudasStickies-Portable.zip` | Zipped portable edition for a drive or cloud folder |
| `Portable\JigudasStickies.exe` | Portable copy of the app |
| `Portable\portable.txt` | Marker that switches the app to portable mode |
| `Portable\Data\README.txt` | Explains what lives in the portable data folder |

`build.ps1` recreates everything in `dist\`; you can delete the folder and
rebuild it at any time.

## `docs\`

| File | Purpose |
| --- | --- |
| `FEATURES.md` | Complete feature list |
| `GUIDE.md` | User guide, matching the in-app Quick guide |
| `BUILD.md` | Requirements, build steps, switches and build troubleshooting |
| `INSTALL.md` | Installer options, shortcuts, autostart and uninstall |
| `PORTABLE.md` | Single-folder edition and cloud-folder usage |
| `MANAGE.md` | Manage notes sections, limits and context menu |
| `SLEEP.md` | Sleep submenu and persistence |
| `SYNC.md` | Sync transports and merge rules |
| `IMPORT.md` | Stickies 10.x import |
| `HOTKEYS.md` | Global hotkeys and fallbacks |
| `FILES.md` | This document |
| `TROUBLESHOOTING.md` | Problems, log files and recovery |
| `IDEAS.md` | Ranked list of suggested future features |

## `screenshots\`

Pictures used by `README.md` and the docs. They are produced with
`JigudasStickies.exe --screenshots screenshots` against a throw-away demo
profile, so they contain no real notes.

## `.github\workflows\`

| File | Purpose |
| --- | --- |
| `build.yml` | GitHub Actions: builds on Windows, runs the self-test and uploads the binaries as workflow artifacts |
