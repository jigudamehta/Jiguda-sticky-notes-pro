using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace StickiesClone
{
    public class ImportResult
    {
        public int Added;
        public int Skipped;
        public int Empty;
        public int Failed;
        public string Error = "";

        public bool Ok
        {
            get { return Error.Length == 0; }
        }

        public string Summary
        {
            get
            {
                if (!Ok) return Error;
                string text = string.Format("Imported {0} note{1}.", Added, Added == 1 ? "" : "s");
                if (Skipped > 0) text += " " + Skipped + " already imported.";
                if (Empty > 0) text += " " + Empty + " empty note" + (Empty == 1 ? " was" : "s were") + " skipped.";
                if (Failed > 0) text += " " + Failed + " could not be read.";
                return text;
            }
        }
    }

    /// <summary>
    /// Reads notes from the Stickies 10.x SQLite database
    /// (%APPDATA%\Stickies\stickies.db) and adds them to the current store.
    /// The old database is never modified.
    /// </summary>
    public static class LegacyImport
    {
        public static string DefaultDatabasePath
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "Stickies", "stickies.db");
            }
        }

        public static ImportResult Import(string dbPath, NoteStore store)
        {
            ImportResult result = new ImportResult();
            if (store == null) { result.Error = "There is no note store to import into."; return result; }
            if (string.IsNullOrEmpty(dbPath) || !File.Exists(dbPath))
            {
                result.Error = "The Stickies database was not found at:\n" + dbPath;
                return result;
            }

            string workPath = dbPath;
            string tempPath = null;
            try
            {
                // Stickies keeps the live database open, so read a copy.
                tempPath = Path.Combine(Path.GetTempPath(),
                    "jigudas-legacy-" + Guid.NewGuid().ToString("N") + ".db");
                File.Copy(dbPath, tempPath, true);
                workPath = tempPath;
            }
            catch (Exception ex)
            {
                Log.Write("Could not copy the Stickies database: " + ex.Message);
                tempPath = null;
            }

            try
            {
                using (SqliteDb db = SqliteDb.OpenReadOnly(workPath))
                {
                    List<Dictionary<string, string>> notes =
                        db.Query("select key, noteclass, colour, title from stickies");
                    List<Dictionary<string, string>> props = db.Query(
                        "select key, type, " +
                        "coalesce(t_i, cast(t_d as integer), t_b) as v " +
                        "from stickiesproperties");
                    List<Dictionary<string, string>> contents =
                        db.Query("select key, rtf from content_rtf");

                    Dictionary<string, string> rtfByKey = new Dictionary<string, string>();
                    for (int i = 0; i < contents.Count; i++)
                    {
                        rtfByKey[Value(contents[i], "key")] = Value(contents[i], "rtf");
                    }

                    Dictionary<string, Dictionary<string, long>> propsByKey =
                        new Dictionary<string, Dictionary<string, long>>();
                    for (int i = 0; i < props.Count; i++)
                    {
                        string key = Value(props[i], "key");
                        string type = Value(props[i], "type");
                        long v;
                        if (!long.TryParse(Value(props[i], "v"), out v)) continue;
                        Dictionary<string, long> map;
                        if (!propsByKey.TryGetValue(key, out map))
                        {
                            map = new Dictionary<string, long>();
                            propsByKey[key] = map;
                        }
                        map[type] = v;
                    }

                    for (int i = 0; i < notes.Count; i++)
                    {
                        string key = Value(notes[i], "key");
                        if (key.Length == 0) { result.Failed++; continue; }

                        string id = "stickies-" + key;
                        if (store.Find(id) != null) { result.Skipped++; continue; }

                        string rtf;
                        rtfByKey.TryGetValue(key, out rtf);
                        if (rtf == "<null>" || rtf == null) rtf = "";

                        string plain = PlainTextFromRtf(rtf);
                        if (plain.Trim().Length == 0)
                        {
                            string title = Value(notes[i], "title");
                            if (title != "<null>") plain = title;
                        }
                        if (plain.Trim().Length == 0 && rtf.Length == 0)
                        {
                            result.Empty++;
                            continue;
                        }

                        Note note = new Note();
                        note.Id = id;
                        note.Rtf = rtf;
                        note.PlainText = plain;
                        // Imported notes are filed away, not popped open on
                        // the desktop: reopen them one by one from Manage.
                        note.Closed = true;
                        note.ClosedAt = DateTime.Now;

                        long colour;
                        if (long.TryParse(Value(notes[i], "colour"), out colour))
                            note.Colour = ConvertColour((int)colour);
                        else
                            note.Colour = Theme.Palette[0].ToArgb();

                        Dictionary<string, long> map;
                        propsByKey.TryGetValue(key, out map);

                        int width = (int)Prop(map, 18, 360);
                        int height = (int)Prop(map, 19, 260);
                        int x = (int)Prop(map, 23, 140 + (i % 10) * 24);
                        int y = (int)Prop(map, 24, 120 + (i % 10) * 24);
                        if (width < 140) width = 140;
                        if (width > 2000) width = 2000;
                        if (height < 30) height = 30;
                        if (height > 2000) height = 2000;

                        Rectangle wa = Screen.PrimaryScreen.WorkingArea;
                        if (x < wa.Left - 60 || x > wa.Right - 80)
                            x = wa.Left + 120 + (i % 10) * 26;
                        if (y < wa.Top - 30 || y > wa.Bottom - 80)
                            y = wa.Top + 110 + (i % 10) * 26;

                        // Keep the whole note on screen; Stickies notes often used
                        // a wider desktop than the one they are imported on.
                        if (width > wa.Width - 40) width = Math.Max(200, wa.Width - 40);
                        if (height > wa.Height - 60) height = Math.Max(120, wa.Height - 60);
                        if (x + width > wa.Right - 10) x = wa.Right - 10 - width;
                        if (y + height > wa.Bottom - 10) y = wa.Bottom - 10 - height;
                        if (x < wa.Left + 10) x = wa.Left + 10;
                        if (y < wa.Top + 10) y = wa.Top + 10;

                        note.X = x;
                        note.Y = y;
                        note.Width = width;
                        if (height <= 42)
                        {
                            // Stickies' rolled-up/stored notes.
                            note.Rolled = true;
                            note.Height = 30;
                            note.UnrolledHeight = 240;
                        }
                        else
                        {
                            note.Rolled = false;
                            note.Height = height;
                            note.UnrolledHeight = height;
                        }

                        DateTime created = FromUnix(Prop(map, 20, 0));
                        DateTime modified = FromUnix(Prop(map, 21, 0));
                        if (modified < created) modified = created;
                        if (created.Year < 1980) created = DateTime.Now;
                        if (modified.Year < 1980) modified = created;

                        note.Created = created;
                        note.Modified = modified;
                        note.ModifiedUtc = modified.ToUniversalTime();
                        note.Opacity = 1.0;
                        note.AlarmSound = Sounds.DefaultName;

                        store.Notes.Add(note);
                        result.Added++;
                    }
                }
            }
            catch (DllNotFoundException)
            {
                result.Error = "Windows' SQLite library (winsqlite3.dll) is not available.";
            }
            catch (Exception ex)
            {
                Log.Write("Stickies import failed: " + ex);
                result.Error = "The import failed: " + ex.Message;
            }
            finally
            {
                if (tempPath != null)
                {
                    try { File.Delete(tempPath); } catch { }
                }
            }

            return result;
        }

        /// <summary>Stickies stores colours as Windows COLORREF (0x00BBGGRR).</summary>
        public static int ConvertColour(int colorRef)
        {
            int r = colorRef & 0xFF;
            int g = (colorRef >> 8) & 0xFF;
            int b = (colorRef >> 16) & 0xFF;
            if (r == 0 && g == 0 && b == 0) return Theme.Palette[0].ToArgb();
            return Color.FromArgb(255, r, g, b).ToArgb();
        }

        public static DateTime FromUnix(long seconds)
        {
            if (seconds <= 0) return DateTime.MinValue;
            try
            {
                return new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                    .AddSeconds(seconds).ToLocalTime();
            }
            catch { return DateTime.MinValue; }
        }

        /// <summary>Rich text to plain text, without needing a window.</summary>
        public static string PlainTextFromRtf(string rtf)
        {
            if (string.IsNullOrEmpty(rtf)) return "";
            try
            {
                using (RichTextBox box = new RichTextBox())
                {
                    box.Rtf = rtf;
                    return box.Text.TrimEnd('\r', '\n', ' ', '\t');
                }
            }
            catch
            {
                return StripRtf(rtf);
            }
        }

        /// <summary>Very small RTF fallback for a damaged or unusual stream.</summary>
        private static string StripRtf(string rtf)
        {
            StringBuilder sb = new StringBuilder();
            bool skipGroup = false;
            for (int i = 0; i < rtf.Length; i++)
            {
                char c = rtf[i];
                if (c == '{') { skipGroup = false; continue; }
                if (c == '}') { continue; }
                if (c == '\\')
                {
                    int start = i + 1;
                    while (i + 1 < rtf.Length && char.IsLetter(rtf[i + 1])) i++;
                    string word = rtf.Substring(start, i - start + 1);
                    if (word == "par" || word == "line") sb.Append('\n');
                    else if (word == "tab") sb.Append('\t');
                    else if (word == "fonttbl" || word == "colortbl" || word == "stylesheet" ||
                             word == "info" || word == "pict" || word == "generator")
                        skipGroup = true;
                    continue;
                }
                if (!skipGroup && c != '\r' && c != '\n') sb.Append(c);
            }
            return sb.ToString().Trim();
        }

        private static long Prop(Dictionary<string, long> map, int type, long fallback)
        {
            if (map == null) return fallback;
            long v;
            return map.TryGetValue(type.ToString(), out v) ? v : fallback;
        }

        private static string Value(Dictionary<string, string> row, string name)
        {
            string v;
            return row.TryGetValue(name, out v) ? v : "";
        }
    }

    /// <summary>Minimal read-only SQLite access through Windows' own library.</summary>
    internal class SqliteDb : IDisposable
    {
        private IntPtr db;

        [DllImport("winsqlite3.dll")]
        private static extern int sqlite3_open_v2(byte[] filename, out IntPtr db, int flags, IntPtr vfs);

        [DllImport("winsqlite3.dll")]
        private static extern int sqlite3_prepare_v2(IntPtr db, byte[] sql, int length, out IntPtr stmt, IntPtr tail);

        [DllImport("winsqlite3.dll")]
        private static extern int sqlite3_step(IntPtr stmt);

        [DllImport("winsqlite3.dll")]
        private static extern IntPtr sqlite3_column_text(IntPtr stmt, int column);

        [DllImport("winsqlite3.dll")]
        private static extern int sqlite3_column_bytes(IntPtr stmt, int column);

        [DllImport("winsqlite3.dll")]
        private static extern int sqlite3_column_type(IntPtr stmt, int column);

        [DllImport("winsqlite3.dll")]
        private static extern long sqlite3_column_int64(IntPtr stmt, int column);

        [DllImport("winsqlite3.dll")]
        private static extern int sqlite3_column_count(IntPtr stmt);

        [DllImport("winsqlite3.dll")]
        private static extern IntPtr sqlite3_column_name(IntPtr stmt, int column);

        [DllImport("winsqlite3.dll")]
        private static extern int sqlite3_finalize(IntPtr stmt);

        [DllImport("winsqlite3.dll")]
        private static extern int sqlite3_close(IntPtr db);

        [DllImport("winsqlite3.dll")]
        private static extern IntPtr sqlite3_errmsg(IntPtr db);

        private SqliteDb(IntPtr handle)
        {
            db = handle;
        }

        public static SqliteDb OpenReadOnly(string path)
        {
            IntPtr handle;
            byte[] name = Encoding.UTF8.GetBytes(path + "\0");
            // SQLITE_OPEN_READONLY = 1
            int rc = sqlite3_open_v2(name, out handle, 1, IntPtr.Zero);
            if (rc != 0)
            {
                string message = "";
                try { message = Marshal.PtrToStringAnsi(sqlite3_errmsg(handle)); }
                catch { }
                throw new IOException("SQLite could not open the Stickies database: " + message);
            }
            return new SqliteDb(handle);
        }

        public List<Dictionary<string, string>> Query(string sql)
        {
            List<Dictionary<string, string>> rows = new List<Dictionary<string, string>>();
            IntPtr stmt = IntPtr.Zero;
            byte[] bytes = Encoding.UTF8.GetBytes(sql + "\0");
            int rc = sqlite3_prepare_v2(db, bytes, bytes.Length, out stmt, IntPtr.Zero);
            if (rc != 0) throw new IOException("SQLite could not read the Stickies database.");

            try
            {
                int columns = sqlite3_column_count(stmt);
                string[] names = new string[columns];
                for (int c = 0; c < columns; c++)
                {
                    names[c] = Marshal.PtrToStringAnsi(sqlite3_column_name(stmt, c));
                }

                while (sqlite3_step(stmt) == 100) // SQLITE_ROW
                {
                    Dictionary<string, string> row = new Dictionary<string, string>();
                    for (int c = 0; c < columns; c++)
                    {
                        row[names[c]] = ColumnText(stmt, c);
                    }
                    rows.Add(row);
                }
            }
            finally
            {
                sqlite3_finalize(stmt);
            }
            return rows;
        }

        private static string ColumnText(IntPtr stmt, int column)
        {
            int type = sqlite3_column_type(stmt, column);
            if (type == 5) return "<null>"; // SQLITE_NULL
            if (type == 1 || type == 2) return sqlite3_column_int64(stmt, column).ToString();

            IntPtr text = sqlite3_column_text(stmt, column);
            int length = sqlite3_column_bytes(stmt, column);
            if (text == IntPtr.Zero) return "";
            byte[] buffer = new byte[length];
            Marshal.Copy(text, buffer, 0, length);
            return Encoding.UTF8.GetString(buffer);
        }

        public void Dispose()
        {
            if (db != IntPtr.Zero)
            {
                try { sqlite3_close(db); } catch { }
                db = IntPtr.Zero;
            }
        }
    }
}
