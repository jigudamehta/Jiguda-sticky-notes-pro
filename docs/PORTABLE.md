# Portable / single-folder edition

## What it is

`dist\JigudasStickies-Portable.zip` contains one self-contained folder you can
put on a USB stick, in Google Drive, OneDrive, Dropbox, iCloud Drive or any
other synced folder:

```
JigudasStickies-Portable\
  JigudasStickies.exe
  portable.txt            tells the app to use the local Data folder
  Data\
    README.txt
```

After the first run, `Data\` also contains:

```
notes.xml                 notes, formatting, alarms, sleep times
settings.xml              preferences and cloud sync settings
Backups\                  timestamped backups
Sounds\                   the nine built-in alarm sounds
jigudas-stickies.log       diagnostics
```

No files are written to `%APPDATA%` and no registry keys are created in
portable mode, except the optional **Start with Windows** setting if you tick
it in Settings. Everything the app needs travels with the folder.

## How to use it

1. Copy the zip to the device or cloud folder.
2. Extract it there (so `portable.txt` sits beside the exe).
3. Run `JigudasStickies.exe`.

To move to another device, copy the whole folder including `Data\`. If you
only copy the exe you will get a fresh, empty profile.

## Cloud-folder use on several devices

If the folder itself is in Google Drive / OneDrive / Dropbox, the `Data`
folder syncs automatically. Because notes are merged per note only by the
app's **cloud sync** feature, avoid editing on two machines at exactly the same
time with only folder sync. For simultaneous use, configure `Backup & sync >
Cloud sync` in the app on both devices: it merges per note, resolves conflicts
by newest edit and keeps tombstones for deletions.

## Turning portable mode off

Remove `portable.txt` and the app will use `%APPDATA%\JigudasStickies` again.
Copy `Data\` there first if you want to keep the notes. Conversely, add an
empty `portable.txt` beside an installed exe to make that copy portable.

## Environment override

`JIGUDAS_STICKIES_HOME` (or the legacy `STICKIESCLONE_HOME`) takes priority
over portable mode. This is used by the self-test and smoke test to run against
throwaway profiles.
