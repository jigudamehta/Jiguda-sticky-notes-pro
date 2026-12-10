using System;
using System.Collections.Generic;
using System.IO;
using System.Xml.Serialization;

namespace StickiesClone
{
    /// <summary>
    /// A note's tombstone: it records that a note was deleted, so a merge with
    /// another PC does not bring it back.
    /// </summary>
    public class Tombstone
    {
        public string Id = "";
        public DateTime DeletedUtc = DateTime.UtcNow;

        public DateTime Stamp
        {
            get
            {
                DateTime u = DeletedUtc;
                if (u.Kind == DateTimeKind.Local) u = u.ToUniversalTime();
                return DateTime.SpecifyKind(u, DateTimeKind.Utc);
            }
        }
    }

    /// <summary>An image that floats on a note. The PNG bytes are stored in
    /// the note itself, so backups, restore and sync carry the picture too.</summary>
    public class NoteImage
    {
        public string Id = Guid.NewGuid().ToString("N");
        public string Data = "";       // base64 PNG
        public int X = 20;
        public int Y = 34;
        public int Width = 160;
        public int Height = 120;
        public int Rotation = 0;       // 0, 90, 180 or 270 degrees
    }

    public class Note
    {
        public string Id = Guid.NewGuid().ToString("N");
        public string Rtf = "";
        public string PlainText = "";
        public string CustomTitle = "";
        public int Colour = unchecked((int)0xFFFFF9B1);
        public double Opacity = 1.0;
        public bool TopMost = true;
        // False on notes created by older builds: the current default is
        // applied on load until the user explicitly changes the setting.
        public bool TopMostSet = false;
        public bool Rolled = false;
        public bool Locked = false;
        public int X = -1;
        public int Y = -1;
        public int Width = 300;
        public int Height = 260;
        public int UnrolledHeight = 260;
        public DateTime Created = DateTime.Now;
        public DateTime Modified = DateTime.Now;
        public DateTime ModifiedUtc = DateTime.UtcNow;
        public DateTime? AlarmTime = null;
        public string AlarmRepeat = "none";
        public string AlarmSound = "Dong";

        // A closed note stays in the store (and in Manage notes > Closed), it
        // just is not shown on the desktop. It can be restored at any time.
        public bool Closed = false;
        public DateTime ClosedAt = DateTime.MinValue;

        // --- Recurrence details (the "Set recurrence" dialog) --------------
        public bool RecurEnabled = true;
        public string RecurDays = "";        // "Mon,Tue,Wed", used by weekly
        public int RecurMonthDay = 1;        // day of month, or day of year
        public int RecurNth = 0;             // 0 = day number, 1..5 = first..fifth
        public int RecurWeekday = 1;         // 0 = Sunday ... 6 = Saturday
        public int RecurYearMonth = 1;
        public int RecurEvery = 1;
        public string RecurEveryUnit = "hour";
        public DateTime? RecurEnd = null;

        public List<NoteImage> Images = new List<NoteImage>();

        // --- Sleep ---------------------------------------------------------
        // "until"   : SleepUntil is an absolute date and time
        // "for"     : SleepHours/SleepMinutes hold the duration that was asked for
        // "alarm"   : the note wakes when its alarm sounds
        public DateTime? SleepUntil = null;
        public string SleepType = "until";
        public int SleepHours = 1;
        public int SleepMinutes = 0;
        public bool SleepTriggerAlarm = false;
        public bool SleepSoundOnWake = false;
        public bool SleepTopOnWake = false;

        [XmlIgnore]
        public bool Dirty = false;

        public string DisplayTitle
        {
            get
            {
                if (!string.IsNullOrEmpty(CustomTitle)) return CustomTitle;
                string t = PlainText;
                if (t == null) return "Sticky";
                t = t.Replace("\r", "\n");
                int nl = t.IndexOf('\n');
                if (nl >= 0) t = t.Substring(0, nl);
                t = t.Trim();
                if (t.Length == 0) return "Sticky";
                if (t.Length > 48) t = t.Substring(0, 48) + "...";
                return t;
            }
        }

        public bool IsSleeping
        {
            get { return SleepUntil.HasValue && SleepUntil.Value > DateTime.Now; }
        }

        /// <summary>True when the sleep time has passed and the note should wake.</summary>
        public bool IsSleepDue(DateTime now)
        {
            return SleepUntil.HasValue && SleepUntil.Value <= now;
        }

        /// <summary>Clears the sleep state; the caller shows the window again.</summary>
        public void WakeUp()
        {
            if (!SleepUntil.HasValue) return;
            SleepUntil = null;
            Touch();
        }

        /// <summary>Files the note under Closed (reversible) instead of deleting it.</summary>
        public void MarkClosed(DateTime when)
        {
            Closed = true;
            ClosedAt = when;
            SleepUntil = null;
            Touch();
        }

        /// <summary>Marks the note as changed now, in local and in UTC time.</summary>
        public void Touch()
        {
            Modified = DateTime.Now;
            ModifiedUtc = DateTime.UtcNow;
        }

        /// <summary>Last change as UTC, used when merging two copies of the store.</summary>
        [XmlIgnore]
        public DateTime SyncStamp
        {
            get
            {
                DateTime u = ModifiedUtc;
                if (u == DateTime.MinValue)
                    return DateTime.SpecifyKind(Modified, DateTimeKind.Local).ToUniversalTime();
                if (u.Kind == DateTimeKind.Local) u = u.ToUniversalTime();
                return DateTime.SpecifyKind(u, DateTimeKind.Utc);
            }
            set { ModifiedUtc = value.ToUniversalTime(); }
        }

        /// <summary>Next wake time for a recurring note, or null when it ends.</summary>
        public DateTime? NextAlarm(DateTime after)
        {
            if (!RecurEnabled || !AlarmTime.HasValue) return null;
            DateTime seed = AlarmTime.Value;
            DateTime t;

            if (AlarmRepeat == "daily")
            {
                t = after.Date.Add(seed.TimeOfDay);
                while (t <= after) t = t.AddDays(1);
            }
            else if (AlarmRepeat == "weekly")
            {
                bool[] days = new bool[7];
                string[] wanted = (RecurDays ?? "").Split(',');
                for (int i = 0; i < wanted.Length; i++)
                {
                    int d = Array.IndexOf(new string[] { "Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat" }, wanted[i].Trim());
                    if (d >= 0) days[d] = true;
                }
                t = after.Date.Add(seed.TimeOfDay);
                int guard = 0;
                while (guard++ < 370 && !(t > after && days[(int)t.DayOfWeek])) t = t.AddDays(1);
                if (guard >= 370) return null;
            }
            else if (AlarmRepeat == "monthly")
            {
                t = new DateTime(after.Year, after.Month, 1).Add(seed.TimeOfDay);
                int guard = 0;
                while (guard++ < 26)
                {
                    DateTime c = RecurNth == 0
                        ? new DateTime(t.Year, t.Month, Math.Min(Math.Max(1, RecurMonthDay), DateTime.DaysInMonth(t.Year, t.Month))).Add(seed.TimeOfDay)
                        : NthWeekday(t.Year, t.Month, RecurNth, RecurWeekday).Add(seed.TimeOfDay);
                    if (c > after) { t = c; break; }
                    t = t.AddMonths(1);
                }
            }
            else if (AlarmRepeat == "yearly")
            {
                int year = after.Year;
                int guard = 0;
                t = new DateTime(year, 1, 1).Add(seed.TimeOfDay);
                while (guard++ < 6)
                {
                    int month = Math.Max(1, Math.Min(12, RecurYearMonth));
                    t = new DateTime(year, month, Math.Min(Math.Max(1, RecurMonthDay), DateTime.DaysInMonth(year, month))).Add(seed.TimeOfDay);
                    if (t > after) break;
                    year++;
                }
            }
            else if (AlarmRepeat == "every")
            {
                t = seed;
                int guard = 0;
                while (t <= after && guard++ < 100000)
                {
                    int n = Math.Max(1, RecurEvery);
                    string unit = RecurEveryUnit ?? "hour";
                    if (unit == "minute") t = t.AddMinutes(n);
                    else if (unit == "day") t = t.AddDays(n);
                    else if (unit == "week") t = t.AddDays(7 * n);
                    else if (unit == "month") t = t.AddMonths(n);
                    else if (unit == "year") t = t.AddYears(n);
                    else t = t.AddHours(n);
                }
                if (guard >= 100000) return null;
            }
            else
            {
                return null;
            }

            if (RecurEnd.HasValue && t.Date > RecurEnd.Value.Date) return null;
            return t;
        }

        private static DateTime NthWeekday(int year, int month, int nth, int weekday)
        {
            DateTime first = new DateTime(year, month, 1);
            int offset = ((weekday - (int)first.DayOfWeek + 7) % 7);
            int day = 1 + offset + (nth - 1) * 7;
            while (day > DateTime.DaysInMonth(year, month)) day -= 7;
            return new DateTime(year, month, day);
        }

        public void CopyLayoutFrom(Note other)
        {
            X = other.X;
            Y = other.Y;
            Width = other.Width;
            Height = other.Height;
            UnrolledHeight = other.UnrolledHeight;
            Rolled = other.Rolled;
        }
    }

    public class MergeStats
    {
        public int Added;
        public int Updated;
        public int Deleted;

        public bool Changed
        {
            get { return Added + Updated + Deleted > 0; }
        }

        public string Summary
        {
            get
            {
                if (!Changed) return "already up to date";
                return string.Format("{0} added, {1} updated, {2} deleted", Added, Updated, Deleted);
            }
        }
    }

    [XmlRoot("StickiesClone")]
    public class NoteStore
    {
        private static readonly object saveLock = new object();

        public List<Note> Notes = new List<Note>();
        public List<Tombstone> Deleted = new List<Tombstone>();
        public DateTime RevisionUtc = DateTime.UtcNow;
        public string RevisionDevice = "";

        [XmlIgnore]
        public static string DeviceName
        {
            get { return Environment.MachineName; }
        }

        public static NoteStore Load(string path)
        {
            if (!File.Exists(path)) return new NoteStore();
            try
            {
                XmlSerializer ser = new XmlSerializer(typeof(NoteStore));
                using (FileStream fs = File.OpenRead(path))
                {
                    NoteStore s = (NoteStore)ser.Deserialize(fs);
                    if (s == null) return new NoteStore();
                    if (s.Notes == null) s.Notes = new List<Note>();
                    for (int i = 0; i < s.Notes.Count; i++)
                    {
                        if (s.Notes[i] == null) { s.Notes.RemoveAt(i--); continue; }
                        if (s.Notes[i].Images == null) s.Notes[i].Images = new List<NoteImage>();
                    }
                    if (s.Deleted == null) s.Deleted = new List<Tombstone>();
                    return s;
                }
            }
            catch (Exception ex)
            {
                Log.Write("Could not read notes file: " + ex.Message);
                return new NoteStore();
            }
        }

        public void Save(string path)
        {
            lock (saveLock)
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                RevisionUtc = DateTime.UtcNow;
                if (string.IsNullOrEmpty(RevisionDevice)) RevisionDevice = DeviceName;

                string tmp = path + ".tmp";
                XmlSerializer ser = new XmlSerializer(typeof(NoteStore));
                using (FileStream fs = new FileStream(tmp, FileMode.Create, FileAccess.Write))
                {
                    ser.Serialize(fs, this);
                }
                if (File.Exists(path))
                {
                    try { File.Replace(tmp, path, null); }
                    catch
                    {
                        File.Copy(tmp, path, true);
                        try { File.Delete(tmp); } catch { }
                    }
                }
                else
                {
                    File.Move(tmp, path);
                }
            }
        }

        public Note Find(string id)
        {
            for (int i = 0; i < Notes.Count; i++)
            {
                if (Notes[i].Id == id) return Notes[i];
            }
            return null;
        }

        /// <summary>Deletes a note and records a tombstone so sync keeps it deleted.</summary>
        public void RemoveNote(Note note)
        {
            if (note == null) return;
            Notes.Remove(note);
            Tombstone t = new Tombstone();
            t.Id = note.Id;
            t.DeletedUtc = DateTime.UtcNow;
            Deleted.Add(t);
        }

        public Note Duplicate(Note source)
        {
            Note n = new Note();
            n.Colour = source.Colour;
            n.Opacity = source.Opacity;
            n.TopMost = source.TopMost;
            n.TopMostSet = source.TopMostSet;
            n.Locked = source.Locked;
            n.Rtf = source.Rtf;
            n.PlainText = source.PlainText;
            for (int i = 0; i < source.Images.Count; i++)
            {
                NoteImage src = source.Images[i];
                NoteImage copy = new NoteImage();
                copy.Data = src.Data;
                copy.X = src.X + 26;
                copy.Y = src.Y + 26;
                copy.Width = src.Width;
                copy.Height = src.Height;
                copy.Rotation = src.Rotation;
                n.Images.Add(copy);
            }
            n.Width = source.Width;
            n.Height = source.Height;
            n.UnrolledHeight = source.UnrolledHeight;
            n.X = source.X + 26;
            n.Y = source.Y + 26;
            n.Created = DateTime.Now;
            n.Touch();
            Notes.Add(n);
            return n;
        }

        /// <summary>
        /// Merges another copy of the store (typically the one in the cloud) into
        /// this one. Per note the newest edit wins; deletions win over edits that
        /// are older than the deletion.
        /// </summary>
        public MergeStats Merge(NoteStore other)
        {
            MergeStats stats = new MergeStats();
            if (other == null) return stats;

            Dictionary<string, Note> mine = new Dictionary<string, Note>();
            for (int i = 0; i < Notes.Count; i++)
            {
                Note n = Notes[i];
                if (n == null || string.IsNullOrEmpty(n.Id)) continue;
                mine[n.Id] = n;
            }

            Dictionary<string, Note> theirs = new Dictionary<string, Note>();
            if (other.Notes != null)
            {
                for (int i = 0; i < other.Notes.Count; i++)
                {
                    Note n = other.Notes[i];
                    if (n == null || string.IsNullOrEmpty(n.Id)) continue;
                    theirs[n.Id] = n;
                }
            }

            // Newest copy of every note wins.
            foreach (KeyValuePair<string, Note> kv in theirs)
            {
                Note incoming = kv.Value;
                Note existing;
                if (!mine.TryGetValue(kv.Key, out existing))
                {
                    mine[kv.Key] = incoming;
                    stats.Added++;
                }
                else if (incoming.SyncStamp > existing.SyncStamp.AddSeconds(1))
                {
                    // Keep this machine's screen position so a sync does not
                    // shuffle the notes the user is looking at.
                    incoming.CopyLayoutFrom(existing);
                    mine[kv.Key] = incoming;
                    stats.Updated++;
                }
            }

            // Union of tombstones.
            Dictionary<string, DateTime> tombs = new Dictionary<string, DateTime>();
            CollectTombs(Deleted, tombs);
            CollectTombs(other.Deleted, tombs);

            // Deletions older than this are dropped so the file stays small.
            DateTime cutoff = DateTime.UtcNow.AddDays(-180);
            List<Tombstone> kept = new List<Tombstone>();
            foreach (KeyValuePair<string, DateTime> kv in tombs)
            {
                if (kv.Value < cutoff) continue;
                if (mine.ContainsKey(kv.Key))
                {
                    Note n = mine[kv.Key];
                    if (n.SyncStamp <= kv.Value)
                    {
                        mine.Remove(kv.Key);
                        stats.Deleted++;
                    }
                }
                Tombstone t = new Tombstone();
                t.Id = kv.Key;
                t.DeletedUtc = kv.Value;
                kept.Add(t);
            }
            kept.Sort(delegate (Tombstone a, Tombstone b) { return a.Stamp.CompareTo(b.Stamp); });

            // Keep the user's existing order, then append what was added.
            List<Note> ordered = new List<Note>();
            for (int i = 0; i < Notes.Count; i++)
            {
                Note n = Notes[i];
                if (n == null) continue;
                Note keep;
                if (mine.TryGetValue(n.Id, out keep) && keep == n) ordered.Add(n);
            }
            foreach (KeyValuePair<string, Note> kv in mine)
            {
                if (!ordered.Contains(kv.Value)) ordered.Add(kv.Value);
            }

            Notes = ordered;
            Deleted = kept;
            return stats;
        }

        private static void CollectTombs(List<Tombstone> list, Dictionary<string, DateTime> into)
        {
            if (list == null) return;
            for (int i = 0; i < list.Count; i++)
            {
                Tombstone t = list[i];
                if (t == null || string.IsNullOrEmpty(t.Id)) continue;
                DateTime when = t.Stamp;
                DateTime current;
                if (!into.TryGetValue(t.Id, out current) || when > current) into[t.Id] = when;
            }
        }
    }

    public static class Log
    {
        private static readonly object writeLock = new object();

        public static void Write(string message)
        {
            try
            {
                lock (writeLock)
                {
                    File.AppendAllText(AppPaths.LogFile,
                        DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + message + Environment.NewLine);
                }
            }
            catch { }
        }
    }
}
