# Troubleshooting

## Log files

| Situation | Log |
| --- | --- |
| Installed app | `%APPDATA%\JigudasStickies\jigudas-stickies.log` |
| Portable app | `<portable folder>\Data\jigudas-stickies.log` |
| Installer | `%TEMP%\jigudas-stickies-install.log` |
| Self-test | `%TEMP%\jigudas-stickies-selftest-<timestamp>\selftest.log` |

The app log records backups, restores, sync results, imports, migrations, the
hotkey combinations actually registered and any unhandled UI exception.

## "Jiguda's Stickies is already running"

A single-instance mutex prevents two copies using the same profile. Close the
other copy from the tray. If a stale lock is suspected, log off/on or reboot;
do not delete user data to work around this.

## Notes disappeared

1. Open **Backup & sync... > Restore...** and look for the newest `auto-*.xml`.
   Restoring takes a `prerestore-*` safety copy first.
2. Check Manage notes > **Closed** — the notes may have been closed rather
   than deleted.
3. Check Manage notes > **Search** — a section limit may be hiding them;
   set the limit back to `0`.
4. Check the log for a sync merge that may have carried a deletion from the
   other PC.

## A note is off-screen

Drag it back by its title bar, or delete its `X`/`Y` values in `notes.xml`
while the app is closed. Notes imported from a larger monitor are clamped onto
the current screen at import time.

## Backups pile up

Automatic backups are pruned to the newest N (Settings, default 20). Manual,
pre-restore, pre-sync and pre-import copies are intentionally never pruned —
delete old ones from the Restore dialog when you no longer need them.

## Sync failed

* Check the folder path or WebDAV URL and that the folder is writable.
* WebDAV passwords are tied to the Windows account. A copied `settings.xml`
  from another account cannot decrypt it; enter the password again.
* Look at the balloon message and the log. A `presync-*` copy is taken before
  every merge, so a bad merge can be undone by restoring it.

## Hotkeys do not work

Another program may own the combination. The app falls back to
`Ctrl+Shift+…` and `Ctrl+Alt+Shift+…`; check the log for the combination it
registered. All actions are also in the tray and note menus.

## Taskbar pinning

Windows 11 does not let a program pin itself. The installer creates a taskbar
shortcut; right-click it and choose **Pin to taskbar** if you want a permanent
icon. The notification-area icon is always present while the app runs.

## Build problems

See [BUILD.md](BUILD.md). In short: stop the running app before rebuilding,
check the compiler path, and read the newest `selftest.log` if checks fail.

## Data locations

| Mode | Location |
| --- | --- |
| Installed | `%APPDATA%\JigudasStickies` |
| Portable | `<app folder>\Data` |
| Test / custom | value of `JIGUDAS_STICKIES_HOME` or `STICKIESCLONE_HOME` |

The internal XML root element is `<StickiesClone>` and the C# namespace is
`StickiesClone` by design, for compatibility with notes created by earlier
builds. This does not affect branding or functionality.
