# Jiguda's Stickies — user guide

This is the same information shown by the app's **Quick guide** window
(`Ctrl+Alt+G` or the tray menu), expanded for reading here.

## Everyday notes

| Action | How |
| --- | --- |
| New note | `Ctrl+Alt+N`, tray double-click, note menu, or Manage > New |
| Manage notes | `Ctrl+Alt+M`, tray menu, or note menu > Manage notes... |
| Move / resize | drag the title bar / drag any edge or corner |
| Roll up or down | double-click the title bar |
| Full note menu | the `...` button, right-click the title bar, or right-click in the text |
| Always on top | note menu > Always on top |
| Colour / opacity | note menu > Colour / Transparency |
| Lock contents | note menu > Lock contents |
| Close note | note menu > Close note, or the note's **X** — filed under Manage > Closed |
| Delete note | note menu > Delete note (with confirmation) |
| Show / hide all | `Ctrl+Alt+H` |
| Back up now | `Ctrl+Alt+B` |
| Sync now | `Ctrl+Alt+S` |
| Quick guide | `Ctrl+Alt+G` |
| Exit | tray menu > Exit |

If another program owns a `Ctrl+Alt` combination, the app quietly uses
`Ctrl+Shift+…` and then `Ctrl+Alt+Shift+…` instead; see the log.

## Formatting and pictures

Select text in a note, then use the toolbar under its title bar: **B** bold,
**I** italic, **U** underline, **S** strike-through and **≡** bullet list.
`Ctrl+Shift+S` and `Ctrl+Shift+L` do the same for strike and bullets. The
formatting is saved with the note's RTF.

Press `Ctrl+V` with an image on the clipboard (or click **Image**) to put a
picture on the note. Drag it to move it, drag the bottom-right corner to
resize it, and use **Rotate** (90° at a time) or **Remove**. Pictures are saved
inside the note, so backups and sync carry them too.

Notes start **always on top**. Turn this off for an individual note from its
menu, or change the default in Settings.

Typing `- ` makes a bullet and `1) ` makes a numbered item (Enter continues
the numbers). Type an arithmetic expression and press `=` to append its
answer, e.g. `100+(20*2) =` → `140`. Note titles show the first line plus
`dd-MM-yy - HH:mm`, and a scroll bar appears when the text is taller than the
note. Use **Check spelling...** on the note menu to correct words using the
spell checker built into Windows.

## Recurrence

Note menu > **Alarm / recurring...** (or Sleep > **Recurring...**) opens the
**Set recurrence** window: Daily, Weekly with day checkboxes, Monthly with a
day number or nth weekday, Yearly, or Every N minutes/hours/days/weeks/months/
years. The right side has Repeat (clear it for a single alarm), Play sound on
wake, Trigger alarm on wake, On top on wake, a First alarm date/time and an
optional Last alarm date/time. Press **Recur** to save; the first alarm is the
first matching occurrence on or after the date you chose, and an end date
before the start is refused with an explanation.


## Sleep and alarms

**Sleep** is on the note menu. Choose an amount (1, 2, 3, 4, 5, 6, 10, 12,
15, 20, 30, 45, 90) and then a unit (minutes, hours, days, weeks, months,
years). There are also `Until tomorrow`, `Recurring...`, `Custom...` (full
sleep dialog), `Until alarm sounds` and `Wake now`.

A sleeping note disappears from the desktop and shows its wake time in Manage.
It comes back by itself; an alarm wakes it early. On wake you can trigger the
alarm, play a sound and put the note on top.

For an alarm, use note menu > **Alarm...**. Choose one-off or daily / weekly /
monthly, pick a built-in sound (Dong is the default) or browse to any `.wav`,
and press Test to hear it. When it fires, a popup offers Open note, Snooze 5
min, Snooze 15 min and Dismiss.

## Manage notes

The manager has a section rail: All notes, Notes, Sleeping, Recurring, Closed,
Calendar and Search. Each section shows its count, a sort choice and a live
preview. Right-click a note for actions such as wake, close or restore,
recurring alarm, colour, print, save content and properties.

**Section limits...** at the top sets how many notes each section lists;
`0` means no limit. The newest notes are listed first, the rest stay saved and
can still be found with Search. Closed notes stay saved and can be restored.

## Printing

`Ctrl+P` in a note, or **Print...** on its menu, opens the Windows print
dialog. In Manage notes, **Print...** prints every selected note. Text is
wrapped to the page and a long note continues on further pages.

## Backup and restore

Backup & sync > Backup tab:

* **Back up now** writes a complete copy of every note.
* **Restore...** lists every backup, newest first. A safety copy of the
  current notes is taken before every restore.
* **Open folder** opens the backup folder.
* **Import from Stickies...** brings in notes from Stickies 10.x.
* Automatic backups are configured in Settings (interval and how many to
  keep).

## Sync between PCs

Backup & sync > Cloud sync tab. Choose a folder that already syncs itself
(OneDrive, Dropbox, Google Drive, a network share) or a WebDAV server, then
press **Sync now** on each PC.

Sync is a real two-way merge per note: new notes from either PC are kept, the
newest edit wins, and deletions stay deleted. **Upload...** and **Download...**
are one-way escape hatches. Sync can also run on a timer, at start and at exit.
The WebDAV password is encrypted for your Windows account only.

## Coming from Stickies 10.x

Backup & sync > **Import from Stickies...** reads
`%APPDATA%\Stickies\stickies.db` and copies every note with its text,
formatting, colour and position. The old database is only read. Imported
notes are filed away in Manage > Closed instead of being opened on the
desktop; open the ones you want from there. Running the import again only
imports notes that are not here yet.

## Settings

Tray menu → **Settings...** opens a category window:

* **Desktop** — start hidden, confirm closure, click-one-note-shows-all,
  snapping distance/gap, double-click-title action and the transparency and
  lock behaviour options.
* **New notes** — default width, height, title-bar height, opacity, colour,
  always-on-top, tray single-click action and Start with Windows.
* **Alerts** — tomorrow wake time, wake/alarm sounds (browse or import WAV),
  sound loop, jiggle and flash options.
* **App** — taskbar button and closed-notes retention.
* **Hotkeys** — enable hotkeys and set any combination of
  Shift / Win / Ctrl / Alt plus a key; Reset defaults restores the usual ones.
* **Backup & sync** and **Sounds** — backups, cloud sync and the built-in /
  imported sound library.

Double `.stt` and `.ssk` notes files in Windows Explorer to open them; the
installer registers the association. Windows Settings > Apps can uninstall
the app without deleting notes.

## Installing and portable use

`Install-JigudasStickies.exe` sets up the app on any Windows PC: desktop icon,
Start Menu, taskbar shortcut and optional Start with Windows. It registers
with Windows Settings > Apps for uninstalling.

The **Portable** folder (or zip) keeps notes, settings and backups in its
`Data` folder, so the whole folder can live on a USB drive or in Google Drive
and be opened on any device.

## Where things live

Installed: `%APPDATA%\JigudasStickies`
Portable: `Data\` beside `JigudasStickies.exe`

Inside: `notes.xml`, `settings.xml`, `Backups\`, `Sounds\` and
`jigudas-stickies.log`.
