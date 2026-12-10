# Changelog

## 1.7.0.1

* Printing works. **Ctrl+P** in a note (or **Print...** on its menu) opens the
  Windows print dialog; **Print...** in Manage notes prints every selected
  note.
* The printer word-wraps to the printable width and continues long notes on
  further pages. Previously a note could not be printed from its own window at
  all, and text ran off the right edge of the page.
* The note's menu now shows **Print...** with its `Ctrl+P` shortcut.
* Manage notes now shows the note's text in the preview even when the note has
  no RTF formatting (older or imported notes), instead of an empty panel.
* Added `--screenshots`, which renders the documentation pictures with demo
  notes, and `--printtest`, which prints a sample note through a real printer
  driver. `--uismoke` now has 50 checks and captures rich-text content too.
* Self-test now has 70 checks, including page splitting, no text lost at a
  page break, every page fitting the margins, and a long unbroken word being
  broken across pages instead of cut off.

## 1.7.0.0

* Closing a note with its **X** or Alt+F4 now files it under Manage notes >
  Closed (asking first when Settings > Desktop says so) instead of deleting
  it; Delete note remains the separate, confirmed, permanent action.
* Fixed expired sleep never clearing: a note that reached its wake time now
  wakes once, instead of being re-shown and re-sounding on every timer tick.
* Set recurrence: all five modes (daily, weekly, monthly, yearly, every) and
  the monthly "day of month / nth weekday" choice now survive being selected.
  The first alarm is the first matching occurrence on or after the start date,
  so weekly/monthly/yearly alarms no longer fire immediately, and an end date
  before the start is refused with an explanation.
* Sleep: an impossible period (for example 9999 years) is refused with a
  message instead of "Something went wrong". A saved 90 minutes is shown as
  90 minutes rather than being rounded to 1 hour. The first-use on-wake
  choices come from Settings > Alerts.
* Settings that were saved but ignored are now honoured: wake sound, play
  sound / trigger alarm / On Top when a slept note wakes, the sounding-alarm
  sound, jiggle and flash, the "Until tomorrow" wake time and the Closed-notes
  limit from Section limits.
* Manage notes: the live preview no longer paints over the list, the search
  box is no longer pushed outside the window, all four columns fit, and the
  Settings section rail is in the intended order. The footer buttons size to
  their captions, so New and Open are no longer pushed off the left edge and
  Backup & sync... is no longer cut down to Backup. Wake now, Sleep and
  Recurring act on every selected note (not only the first), and Wake brings
  back just the chosen notes even when all notes were hidden. The footer says
  "1 note" rather than "1 notes".
* Notes: the formatting toolbar wraps onto a second row instead of cutting off
  Image/Rotate/Remove on a normal-width note; a long title ends in an ellipsis
  with a tooltip instead of wrapping out of the title bar. The note menu now
  offers Snooze (5 minutes, 15 minutes, 1 hour) next to Dismiss alarm, so the
  balloon no longer mentions a snooze that was not there.
* Settings: removed the placeholder Appearance page and the "Prevent duplicate
  recurring notes" switch, which had no effect; the Alerts page now exposes
  the wake and alarm controls it describes, and "Backup & sync" is no longer
  displayed as "Backup sync". The Backup page's sounds button now says
  "Sounds..." instead of "Import sounds...".
* The app no longer freezes when Windows or a cloud folder is slow. Automatic
  backups run on a worker instead of the window thread, writes to `notes.xml`
  and `settings.xml` are serialised, and Exit waits only a moment for the
  optional sync/backup before closing instead of blocking until a disconnected
  drive answers (Windows could report "not responding" and kill the app).
* Manual **Back up now** (the button, the Manage button and the hotkey) also
  runs on a worker, so a missing cloud drive cannot freeze the window while
  the copy is attempted.
* **Sync now**, **Test**, **Upload** and **Download** run on a worker too, and
  report back through the balloon or the Backup & sync window, so a folder or
  WebDAV server that has gone away cannot leave the app "not responding" for
  the length of its network timeout.
* A database and settings save can no longer collide with a backup or sync
  running at the same time; interrupted backups leave a `.part` file rather
  than a half-written `.xml` that looks restorable.
* Keeping notes on every virtual desktop now asks a helper thread, so a busy
  Explorer cannot block the notes or their close button; the same shell error
  is written to the log once instead of on every check.
* Added `--uismoke`: renders every window to a PNG, checks for overlapping or
  clipped controls, and drives the recurrence and sleep dialogs. Self-test now
  has 65 checks.

## 1.6.0.0

* An alarm now opens the note itself (and plays its sound) instead of a
  separate reminder window; the note menu has Dismiss alarm.
* Notes can follow the active Windows virtual desktop (setting on by default)
  so they appear to be present on all desktops.
* The Custom sleep dialog starts with Play sound, Trigger alarm and On top
  all ticked.
* Sleep is now the first item on the note menu and the Manage context menus.
* Added Rename title... and a CustomTitle field shown in the title bar.
* Right-clicking anywhere on the title bar, including its labels, opens the
  full note menu.
* Formatting gained left/centre/right alignment, text colour and highlight
  colour, on the toolbar and in the Format menu.
* Self-test now has 43 checks.

## 1.5.3.0

* Right-clicking the tray icon now always opens the menu directly. The menu
  is no longer assigned to `NotifyIcon.ContextMenuStrip`, so it cannot be
  confused with the left/double-click handlers.
* Left-click still follows the configured single-click action (menu by
  default) and double-click always creates a new note.

## 1.5.2.0

* Fixed tray icon click handling: left-click now opens the tray menu by
  default, double-click always creates a new note, and right-click no longer
  triggers the single-click action.
* A short delay distinguishes a single click from a double click; the
  single-click action remains configurable (menu / new note / toggle notes).

## 1.5.1.0

* Settings window is now resizable with a larger minimum size; OK / Cancel
  stay visible at the bottom right.
* Fixed "Input string was not in a correct format" when saving settings
  (opacity value parsing).
* Sounds settings: auto-play a sound when it is selected, plus Play and Stop
  controls on the Alerts page as well as the Sounds page.

## 1.5.0.0

* Replaced Settings with a category window (Desktop, New notes, Appearance,
  Alerts, App, Hotkeys, Backup & sync, Sounds) modelled on Stickies.
* Added configurable title-bar height, default note width/height/opacity,
  snapping options, double-click-title action, lock/tray/close behaviour and
  a taskbar-button switch.
* Global hotkeys are now configurable (Shift / Win / Ctrl / Alt + key) with a
  fallback chain and an enable switch.
* Sounds settings list all built-in and imported WAVs; added Browse, Play,
  Stop and Import WAV.
* Added Windows file associations for `.stt` and `.ssk`; opening such a file
  merges its notes into the current profile.
* Self-test now has 42 checks. Added `docs/IDEAS.md` with suggested next
  features.

## 1.4.0.0

* Replaced the alarm dialog with a **Set recurrence** window matching
  Stickies 10.2a: Daily, Weekly (day checkboxes), Monthly (day or nth
  weekday), Yearly, Every N units, plus Enabled / sound / alarm / on-top and
  Start / End times. Weekly, monthly, yearly and "every" schedules now compute
  their next wake time.
* Keyboard formatting: `Ctrl+B/I/U` and `Ctrl+Shift+S/L`; typing `- ` turns a
  line into a bullet and `1) ` into a numbered item (auto-increments on Enter).
* Inline calculator: type an expression and press `=` to append the answer,
  including brackets and a missing closing bracket.
* Notes show a scroll bar automatically when their text exceeds the note size.
* Note titles now include the content title plus `dd-MM-yy - HH:mm`.
* Added **Check spelling...** using the spell checker built into Windows.
* Self-test now has 40 checks.

## 1.3.0.0

* Reworked Sleep to match Stickies 10.2a: amount first (1, 2, 3, 4, 5, 6,
  10, 12, 15, 20, 30, 45, 90), then a minutes / hours / days / weeks /
  months / years submenu, plus Until tomorrow, Recurring..., Custom...,
  Until alarm sounds and Wake now. The Custom dialog now uses a value plus
  a unit drop-down.
* Added Format and Picture entries to the note's right-click menu so
  bold/italic/underline/strike/bullets and paste/rotate/remove image are
  available there too.
* Right-click on the title bar reliably opens the full note menu; double-click
  the title bar still rolls up/down, and double-clicking a note edge now fits
  the note to its text and pictures.
* Importing from Stickies files the notes away in Manage > Closed instead of
  opening every note on the desktop.
* The note's **X** now closes the note into Manage > Closed; **Delete note**
  remains a separate, confirmed action.
* Self-test now has 37 checks.

## 1.2.0.0

* Added a text-formatting toolbar to notes: bold, italic, underline,
  strike-through and bullet lists (`Ctrl+Shift+S` / `Ctrl+Shift+L` shortcuts).
* Added pictures inside notes: paste from the clipboard (or the Image button),
  drag to move, drag the corner to resize, Rotate and Remove. Pictures are
  stored in `notes.xml` and travel with backups, restore and sync.
* Notes now start **always on top** by default, with a Settings checkbox and
  per-note override. Older notes follow the new default until explicitly
  toggled.
* In-app guide updated; self-test now has 35 checks.

## 1.1.0.0

* Renamed the app to **Jiguda's Stickies**: new exe name, icon, data folder
  `%APPDATA%\JigudasStickies`, log name and cloud file names. Old profiles are
  migrated once.
* Added a Stickies-style **Sleep** submenu with Minutes, Hours, Days, Weeks,
  Months and Years submenus using the 1, 2, 5, 7, 10, 15 … amount list, plus
  "Until tomorrow 9:00", "Until alarm sounds", "Other time..." and "Wake now".
* Double-click the title bar to roll a note up/down.
* Added nine synthesized built-in alarm sounds (Dong default), a sound picker,
  Browse and Test.
* Consolidated backup, cloud sync, import and guide into one tabbed
  **Backup & sync** window; added a standalone Quick guide.
* Added global hotkeys with automatic fallback chains.
* Added **Import from Stickies 10.x** with a pre-import safety copy and
  idempotent note IDs.
* Reworked **Manage notes**: section rail (All, Notes, Sleeping, Recurring,
  Closed, Calendar, Search), counts, sorting, live preview, calendar and a
  section-aware context menu.
* Added per-section limits for how many notes each section lists.
* Added a reversible **Closed** state (Close / Restore).
* Added a self-contained setup program with desktop / Start Menu / taskbar
  shortcuts, Start with Windows and uninstall support.
* Added a portable single-folder edition carrying all data in `Data\`.
* Fixed modal dialogs being destroyed when notes were rebuilt (import,
  restore) by giving them a stable hidden owner; notes drop out of
  always-on-top while a dialog is open.
* Extended the headless self-test to 33 checks.

## Earlier builds

* Initial Stickies Clone: notes, alarms, backups, restore, folder/WebDAV
  cloud sync, tray icon and basic manager.
