# Cloud sync between PCs

Open **Backup & sync... > Cloud sync**. Two transports are supported.

## 1. A folder that already syncs

Point the app at a folder synced by OneDrive, Dropbox, Google Drive, iCloud,
Synology Drive or a network share. Use the same folder on every PC. The app
writes:

```
jigudas-stickies-notes.xml
jigudas-stickies-notes.previous.xml
```

## 2. WebDAV

Enter the WebDAV folder URL plus user name and password (for Nextcloud,
ownCloud, Synology, Box, …). The password is encrypted with Windows DPAPI for
the current user before it is written to `settings.xml`, so copying that file
to another account does not expose it.

## What "Sync now" does

1. Takes a `presync-*.xml` safety copy of the local notes.
2. Reads the local `notes.xml` and the remote copy.
3. Merges **per note**, not per file:
   * a note present on only one side is added;
   * if both sides changed the same note, the newest edit (UTC `ModifiedUtc`)
     wins;
   * a deletion on either side wins and is remembered by a tombstone for
     180 days, so the deleted note does not reappear;
   * the window position and size on the PC doing the merge are kept, so notes
     do not move on screen.
4. Saves the merged set locally, keeps the previous remote copy and uploads
   the merged file.

Two PCs can edit offline and later both converge without losing work.

## One-way tools

* **Upload...** replaces the cloud copy with the local notes (keeps the
  previous cloud copy).
* **Download...** replaces the local notes with the cloud copy (takes a local
  backup first).

## Automatic sync

Settings / the Cloud sync tab can run sync every N minutes, at app start and
at app exit. `0` minutes means "only when I press Sync now". The last run and
its result are stored in `settings.xml`.

## Security note

The cloud file is ordinary, readable XML. Use a location you trust. It does
not contain the WebDAV password; passwords are never stored in the notes file.
