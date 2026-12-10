# Importing notes from Stickies 10.x

Open **Backup & sync... > Backup tab > Import from Stickies...**.

The file picker is prefilled with:

```
%APPDATA%\Stickies\stickies.db
```

That is the database Zhorn Stickies 10.x uses. You can choose another copy if
needed.

## What happens

1. A `preimport-*.xml` safety copy of the current Jiguda's Stickies notes is
   created.
2. The database is **copied to a temporary file** and read from there using
   Windows' own SQLite library (`winsqlite3.dll`). The original database is
   never modified and is never locked by the app.
3. Every note is converted: text and RTF formatting, colour (BGR → RGB),
   position, size, created/modified times (Unix epoch → .NET DateTime) and
   rolled-up state.
4. Imported notes get IDs like `stickies-25`. Running the import again skips
   notes that are already present, so it is safe to repeat.
5. The note windows are rebuilt from the saved file and a summary is shown.

## First run

On the first run, if the Stickies database exists, the app asks whether to
import it. Choosing **Yes** runs the same safe import. Choosing **No** leaves
the notes untouched; you can import later from the Backup tab.

## Notes

* Empty notes with no text and no RTF are skipped.
* Very wide notes saved on a larger monitor are shifted/clamped onto the
  current screen so they are not lost off-screen.
* The import checks in the self-test run against the real database when one
  is installed; otherwise they are skipped with a message in `selftest.log`.
