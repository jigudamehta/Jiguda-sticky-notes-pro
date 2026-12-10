# Feature list

## Notes

* Rich-text editing using the Windows Rich Edit control. RTF is stored
  verbatim, so bold, italics, fonts, colours and embedded formatting survive
  save, restore and sync.
* Eight note colours, several transparency steps, always-on-top, lock contents.
* Drag the title bar to move; drag any edge or corner to resize.
* Double-click the title bar to roll the note up to its title bar and back.
* The full note menu opens from the `...` button, a right-click on the title
  bar, or a right-click inside the note text.
* Each note stores its own position, size, colour and state, so restoring or
  syncing preserves the desktop layout.
* A note can be **closed** (removed from the desktop but kept in Manage notes >
  Closed) or **deleted** (moved to a tombstone so other PCs do not resurrect it).
* Duplicate note; search across title and text.

## Text formatting

* A toolbar directly under the note title bar: **B** (bold), **I** (italic),
  **U** (underline), **S** (strike-through) and **•** (bullet list).
* Keyboard shortcuts: `Ctrl+Shift+S` for strike-through, `Ctrl+Shift+L` for
  bullets; `Ctrl+B`, `Ctrl+I` and `Ctrl+U` are handled by the text control.
* Formatting is stored in the note's RTF, so it survives saving, backup,
  restore, sync and closing/reopening the note.
* The toolbar adapts to the note colour.

## Typing helpers

* `Ctrl+B` bold, `Ctrl+I` italic, `Ctrl+U` underline,
  `Ctrl+Shift+S` strike-through, `Ctrl+Shift+L` bullet list.
* Typing `- ` at the start of a line turns it into a bullet; typing `1) ` turns
  it into a numbered item and Enter continues the numbering.
* Inline calculator: type an arithmetic expression and press `=` to append the
  answer, e.g. `1000+(350*3)-(500*2)+(100+(20*2) =` → `1190`.
* A vertical scroll bar appears automatically when the note text is taller
  than the note.
* Note titles show the content's first line plus `dd-MM-yy - HH:mm`.
* **Check spelling...** on the note menu uses the spell checker built into
  Windows, with suggestions, Replace, Ignore and Cancel.

## Printing

* `Ctrl+P` in a note, or **Print...** on its menu, opens the Windows print
  dialog.
* In Manage notes, **Print...** prints every selected note.
* Text is word-wrapped to the printable width and a long note continues on
  further pages; nothing is cut off at the right edge or after page one.
* Notes are printed as plain text, so pictures embedded in a note are not
  printed.

## Pictures

* Paste an image straight into a note with `Ctrl+V`, or press the **Image**
  toolbar button. The picture is stored in the note itself as a PNG.
* Drag a picture to move it; drag its bottom-right corner to resize it.
* **Rotate** turns the selected picture 90° at a time; **Remove** deletes it.
* Pictures travel with the note through backups, restore, sync and duplicate.

## Always on top

* Notes start **always on top** by default.
* Notes created by older builds are switched on automatically on load; once
  you toggle *Always on top* yourself, your choice is remembered.
* Settings has a *Keep notes always on top by default* checkbox.
* While a modal dialog is open, notes are temporarily lowered so they cannot
  cover it, then restored.

## Alarms and sounds

* One-off alarms and repeating daily / weekly / monthly / yearly alarms, or
  every N minutes/hours/days/weeks/months/years.
* Nine built-in WAV sounds generated on first run: **Dong** (default), Chime,
  Bell, Beep, Digital, Marimba, Ping, Alarm, Soft.
* Wake and alarm sounds, looping, jiggle and title-bar flash are set on
  Settings > Alerts; **Browse** imports any `.wav` file into the profile.
* When an alarm fires, the note itself opens and its sound plays. The note
  menu then offers **Dismiss alarm** (moving a repeating alarm to its next
  occurrence) and **Snooze** (5 minutes, 15 minutes or 1 hour).

## Sleep

* Stickies-style `Sleep` submenu on the note menu: amounts
  1, 2, 3, 4, 5, 6, 10, 12, 15, 20, 30, 45, 90, each opening a submenu of
  minutes / hours / days / weeks / months / years.
* `Until tomorrow`, `Recurring...`, `Custom...` (full sleep dialog with a
  value and unit), `Until alarm sounds` and `Wake now`.
* On wake: optionally trigger the alarm, play a sound and put the note on top.
* A sleeping note disappears, is excluded from "show all notes", shows its
  wake time in the title, and returns automatically. An alarm wakes it early.

## Manage notes

* Section rail: All notes, Notes, Sleeping, Recurring, Closed, Calendar, Search.
* Per-section **Count**, sorting and a live preview of the selected note.
* Calendar month view with notes on the selected day.
* Section-aware right-click menu: open/edit, wake permanently, wake a copy,
  clear recurring, lock, print, save content, sleep, recurring alarm, close,
  restore, delete, duplicate, set colour, properties.
* **Section limits** for how many notes each section lists (`0` = no limit).
  Limits only affect display; nothing is deleted.
* Bottom bar: New, Open, Duplicate, Delete, Sync now, Backup now,
  Backup & sync, Restore, Settings, Close.

## Backup and restore

* `Back up now` writes a complete, timestamped copy of `notes.xml` on a
  worker, so an unavailable cloud folder cannot freeze the window.
* Automatic backups on a timer (default every 60 minutes, `0` = off), pruned
  to the newest N copies (default 20).
* Prefix names record why a copy was made: `manual-`, `auto-`, `prerestore-`,
  `presync-`, `preimport-`. Non-automatic copies are never pruned.
* Restore lists every backup newest first, with date, kind and size, and
  accepts an external file. A `prerestore-*` safety copy is always taken.
* The backup folder can be a network share or a cloud-synced folder.

## Cloud sync

* Two transports: an already-synced **folder** (OneDrive, Dropbox, Google
  Drive, network share) or a **WebDAV** server (Nextcloud, ownCloud, Synology,
  Box…).
* Real two-way **per-note** merge: new notes from either PC kept, newest edit
  wins, deletions stay deleted via 180-day tombstones, local window layout
  preserved.
* `presync-*` safety copy before a merge; previous cloud copy kept as
  `*.previous.xml`.
* Optional automatic sync on a timer, at startup and at exit.
* `Sync now`, `Test`, `Upload...` and `Download...` run in the background and
  report when they finish, so an unavailable folder or server cannot freeze
  the window.
* `Upload...` / `Download...` one-way escape hatches.
* WebDAV password encrypted with Windows DPAPI for the current user.

## Import from Stickies 10.x

* Reads `%APPDATA%\Stickies\stickies.db` (or a chosen file) using Windows'
  own SQLite library, from a temporary copy so the original is never locked or
  changed.
* Keeps text, RTF formatting, colour, position, size, created/modified times
  and rolled-up state.
* `preimport-*` safety copy first. Note IDs `stickies-<key>` make re-running
  the import safe (already imported notes are skipped).
* Offered automatically on first run when the old database exists.

## Hotkeys

* Global: `Ctrl+Alt+N` new, `M` manage, `H` hide/show all, `B` back up,
  `S` sync, `G` guide.
* Automatic fallback chain `Ctrl+Shift+…` then `Ctrl+Alt+Shift+…` when another
  program owns the combination; the chosen combination is written to the log.

## Installation and portability

* `Install-JigudasStickies.exe`: self-contained setup, no admin rights
  required. Desktop shortcut, Start Menu entry, taskbar shortcut, optional
  Start with Windows, Windows Uninstall registration, Uninstall button.
* `dist\Portable\`: one folder carrying exe, `portable.txt` and `Data\` with
  notes, settings, backups and sounds. Copy it to a USB drive or Google Drive.
* Zipped portable edition ready to distribute.

## Safety and diagnostics

* Single-instance mutex so two copies cannot corrupt the same profile.
* Every note edit advances a UTC sync stamp.
* `jigudas-stickies.log` records backups, syncs, migrations, import results and
  UI exceptions.
* `JigudasStickies.exe --selftest` runs 70 headless checks; `--smoke` starts
  the UI against a throwaway profile; `--manage` opens straight into Manage
  notes (useful for support and testing).
