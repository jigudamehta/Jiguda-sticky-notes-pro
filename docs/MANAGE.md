# Manage notes

Open with `Ctrl+Alt+M`, the tray menu, the note menu, or
`JigudasStickies.exe --manage`.

## Layout

* **Section rail (left):** All notes, Notes, Sleeping, Recurring, Closed,
  Calendar, Search. The active section is highlighted.
* **Header:** section name and `Count: N` (the number of notes in the section
  before any limit).
* **Sort drop-down:** Title (a-z), Modified (newest at top), Wake date
  (soonest at top), Date closed (most recent at top). Sleeping defaults to
  wake date and Closed to date closed.
* **Section limits... button:** sets how many notes each section lists.
* **Search box:** filters the current section by title or note text; typing
  switches to the Search section.
* **List:** note title, relevant date, alarm/wake information and colour.
* **Preview (right):** a live, read-only view of the selected note's RTF with
  a short line showing alarm/sleep state and modification time.
* **Bottom bar:** New, Open, Duplicate, Delete, Sync now, Backup now,
  Backup & sync..., Restore..., Settings, Close.

## Sections

| Section | Contents |
| --- | --- |
| All notes | every note, whether open, sleeping or closed |
| Notes | notes that are not closed and not sleeping |
| Sleeping | notes with a future wake time |
| Recurring | notes with a daily / weekly / monthly alarm |
| Closed | notes that were closed instead of deleted; can be restored |
| Calendar | notes whose alarm, sleep or closed date falls on the selected day |
| Search | results matching the query across all notes |

## Section limits

The **Section limits...** dialog has one number for each of Active, Sleeping,
Recurring, Closed and Calendar:

* `0` means no limit (the default).
* A positive number lists only the newest N notes in that section.
* Notes beyond the limit are **not deleted**; they stay in the file and can be
  found with Search or by lowering the limit again.
* Waking, restoring or editing a note brings it straight back into its section.

The setting is saved in `settings.xml` as `MaxActiveNotes`,
`MaxSleepingNotes`, `MaxRecurringNotes`, `MaxClosedNotes` and
`MaxCalendarNotes`.

## Right-click actions

| Section | Actions |
| --- | --- |
| All / Notes | Open / Edit..., Wake a copy, Wake permanently (if sleeping), Lock contents, Print..., Save content..., Sleep..., Recurring..., Close, Duplicate, Set colour..., Properties... |
| Sleeping | Wake permanently, Wake a copy, plus the common actions above |
| Recurring | Clear recurring, Wake a copy, plus the common actions above |
| Closed | Restore, Delete, Lock contents, Print..., Save content..., Duplicate, Set colour..., Properties... |

* **Save content...** writes RTF or plain text.
* **Print...** prints the note title and text through the Windows print dialog.
* **Properties...** shows dates, alarm, sleep, colour, size, character count
  and note ID.

## Closed versus deleted

* **Close** (note menu or Manage) sets `Closed = true` and `ClosedAt`. The note
  leaves the desktop and goes to Manage > Closed. It can be restored.
* **Delete** writes a tombstone with a UTC timestamp so a sync with another PC
  does not bring the note back. A backup is taken before restores and syncs,
  not before each delete, so use Close when unsure.
