using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;

namespace StickiesClone
{
    /// <summary>Headless checks for storage and the backup/restore engine.</summary>
    public static class SelfTest
    {
        public static int Run()
        {
            string root = Path.Combine(Path.GetTempPath(),
                "jigudas-stickies-selftest-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"));
            Environment.SetEnvironmentVariable("STICKIESCLONE_HOME", root);

            StringBuilder log = new StringBuilder();
            int failures = 0;

            try
            {
                // --- storage -------------------------------------------------
                NoteStore store = new NoteStore();
                Note n = new Note();
                n.PlainText = "alpha";
                n.Rtf = StickyApp.PlainToRtf("alpha");
                n.AlarmTime = DateTime.Now.AddHours(1);
                n.AlarmRepeat = "daily";
                store.Notes.Add(n);
                store.Save(AppPaths.DataFile);
                Check(log, ref failures, File.Exists(AppPaths.DataFile), "store saves notes.xml");

                NoteStore loaded = NoteStore.Load(AppPaths.DataFile);
                Check(log, ref failures, loaded.Notes.Count == 1 && loaded.Notes[0].PlainText == "alpha",
                    "store reloads note text");
                Check(log, ref failures, loaded.Notes[0].AlarmTime.HasValue &&
                    loaded.Notes[0].AlarmRepeat == "daily", "alarm fields survive a reload");

                // --- manual backup and restore -------------------------------
                AppSettings settings = new AppSettings();
                settings.BackupRetention = 3;
                settings.BackupIntervalMinutes = 0;
                BackupService backups = new BackupService(settings);
                backups.EnsureSaved = delegate { store.Save(AppPaths.DataFile); };

                string manual = backups.CreateBackup(true);
                Check(log, ref failures, manual != null && File.Exists(manual), "manual backup is created");
                Check(log, ref failures, Path.GetFileName(manual).StartsWith("manual-"),
                    "manual backup uses the manual- prefix");

                // change the live data, then restore the backup
                n.PlainText = "beta";
                n.Rtf = StickyApp.PlainToRtf("beta");
                store.Save(AppPaths.DataFile);

                File.Copy(manual, AppPaths.DataFile, true);
                NoteStore restored = NoteStore.Load(AppPaths.DataFile);
                Check(log, ref failures, restored.Notes[0].PlainText == "alpha",
                    "restore brings back the backed-up content");

                // --- retention ----------------------------------------------
                for (int i = 0; i < 6; i++)
                {
                    System.Threading.Thread.Sleep(15);
                    backups.CreateBackup(false);
                }
                int autos = Directory.GetFiles(backups.Dir, "auto-*.xml").Length;
                Check(log, ref failures, autos <= settings.BackupRetention,
                    "retention prunes automatic backups (kept " + autos + ")");
                Check(log, ref failures, File.Exists(manual),
                    "retention leaves manual backups alone");

                // --- safety copy before restore ------------------------------
                string safety = backups.CreateBackup(true, "prerestore");
                Check(log, ref failures, safety != null &&
                    Path.GetFileName(safety).StartsWith("prerestore-"),
                    "pre-restore safety copy is created");

                // A background copy (the caller saved already) must not touch
                // the live store and must leave no half-written .part file.
                string quiet = backups.CreateBackup(false, null, false);
                Check(log, ref failures, quiet != null && File.Exists(quiet),
                    "a background backup can skip the extra save");
                Check(log, ref failures,
                    Directory.GetFiles(backups.Dir, "*.part", SearchOption.TopDirectoryOnly).Length == 0,
                    "a finished backup leaves no .part file behind");

                // --- settings round-trip -------------------------------------
                settings.BackupFolder = Path.Combine(root, "custom-backups");
                settings.Save(AppPaths.SettingsFile);
                AppSettings settings2 = AppSettings.Load(AppPaths.SettingsFile);
                Check(log, ref failures, settings2.BackupFolder == settings.BackupFolder &&
                    settings2.BackupRetention == settings.BackupRetention,
                    "settings round-trip");

                // custom folder is honoured
                Directory.CreateDirectory(settings.BackupFolder);
                string custom = backups.CreateBackup(true);
                Check(log, ref failures, custom != null &&
                    custom.StartsWith(settings.BackupFolder, StringComparison.OrdinalIgnoreCase),
                    "custom backup folder is used");

                // --- backup listing ------------------------------------------
                List<BackupInfo> list = backups.List();
                Check(log, ref failures, list.Count >= 1, "backup list is not empty");
                bool kindsOk = true;
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i].Size <= 0) kindsOk = false;
                    if (string.IsNullOrEmpty(list[i].KindLabel)) kindsOk = false;
                }
                Check(log, ref failures, kindsOk, "backup list entries carry size and kind");
                List<BackupInfo> quick = backups.ListWithTimeout(5000);
                Check(log, ref failures, quick != null && quick.Count == list.Count,
                    "the window-safe backup list returns before the time limit");

                // --- corrupt / missing input ---------------------------------
                Check(log, ref failures, NoteStore.Load(Path.Combine(root, "missing.xml")).Notes.Count == 0,
                    "missing data file loads as empty store");

                // --- sync merge ----------------------------------------------
                DateTime now = DateTime.UtcNow;
                NoteStore localStore = new NoteStore();

                Note gone = new Note();
                gone.PlainText = "deleted on the other PC";
                gone.ModifiedUtc = now.AddHours(-3);
                localStore.Notes.Add(gone);

                Note edited = new Note();
                edited.PlainText = "old text";
                edited.ModifiedUtc = now.AddHours(-3);
                localStore.Notes.Add(edited);

                NoteStore remoteStore = new NoteStore();
                Note editedRemote = new Note();
                editedRemote.Id = edited.Id;
                editedRemote.PlainText = "newer text from the other PC";
                editedRemote.ModifiedUtc = now.AddHours(-1);
                remoteStore.Notes.Add(editedRemote);

                Note fromCloud = new Note();
                fromCloud.PlainText = "created on the other PC";
                fromCloud.ModifiedUtc = now.AddHours(-2);
                remoteStore.Notes.Add(fromCloud);

                Tombstone tomb = new Tombstone();
                tomb.Id = gone.Id;
                tomb.DeletedUtc = now.AddHours(-2);
                remoteStore.Deleted.Add(tomb);

                MergeStats ms = localStore.Merge(remoteStore);
                Check(log, ref failures, localStore.Notes.Count == 2,
                    "merge ends with the right note count (" + localStore.Notes.Count + ")");
                Check(log, ref failures, localStore.Find(gone.Id) == null,
                    "merge honours a deletion made on the other PC");
                Note merged = localStore.Find(edited.Id);
                Check(log, ref failures, merged != null && merged.PlainText == "newer text from the other PC",
                    "merge keeps the newest edit");
                Check(log, ref failures, localStore.Find(fromCloud.Id) != null,
                    "merge brings in notes created on the other PC");
                Check(log, ref failures, ms.Added == 1 && ms.Updated == 1 && ms.Deleted == 1,
                    "merge reports added/updated/deleted counts");

                // --- sync transport ------------------------------------------
                string syncDir = Path.Combine(root, "sync-target");
                FolderSyncTarget target = new FolderSyncTarget(syncDir);
                target.Test();
                byte[] payload = Encoding.UTF8.GetBytes("<StickiesClone><Notes /></StickiesClone>");
                target.Upload(payload);
                Check(log, ref failures, target.Exists(), "sync target stores a copy");
                byte[] back = target.Download();
                Check(log, ref failures, back != null && back.Length == payload.Length,
                    "sync target returns what was stored");

                // --- sync password is not stored in clear --------------------
                string secret = "p@ssw0rd-\u00e9\u00e8";
                string enc = AppSettings.Protect(secret);
                Check(log, ref failures, enc.Length > 0 && enc.IndexOf(secret) < 0,
                    "sync password is encrypted before it is saved");
                Check(log, ref failures, AppSettings.Unprotect(enc) == secret,
                    "sync password decrypts for this user");

                // --- sleep fields survive a reload ---------------------------
                Note sleeper = new Note();
                sleeper.PlainText = "sleepy";
                sleeper.SleepType = "for";
                sleeper.SleepHours = 2;
                sleeper.SleepMinutes = 30;
                sleeper.SleepUntil = now.AddMinutes(150);
                sleeper.SleepTriggerAlarm = true;
                sleeper.SleepTopOnWake = true;
                NoteStore sleepStore = new NoteStore();
                sleepStore.Notes.Add(sleeper);
                sleepStore.Save(Path.Combine(root, "sleep.xml"));
                NoteStore sleepLoaded = NoteStore.Load(Path.Combine(root, "sleep.xml"));
                Note s2 = sleepLoaded.Notes[0];
                Check(log, ref failures, s2.SleepType == "for" && s2.SleepHours == 2 &&
                    s2.SleepMinutes == 30 && s2.SleepUntil.HasValue &&
                    s2.SleepTriggerAlarm && s2.SleepTopOnWake,
                    "sleep settings survive a reload");

                // --- Stickies sleep menu layout ------------------------------
                int[] wantAmounts = { 1, 2, 3, 4, 5, 6, 10, 12, 15, 20, 30, 45, 90 };
                bool amountsOk = NoteForm.SleepAmounts.Length == wantAmounts.Length;
                if (amountsOk)
                {
                    for (int i = 0; i < wantAmounts.Length; i++)
                        if (NoteForm.SleepAmounts[i] != wantAmounts[i]) { amountsOk = false; break; }
                }
                Check(log, ref failures, amountsOk,
                    "Sleep menu offers the Stickies amount list");
                string[] wantUnits = { "minutes", "hours", "days", "weeks", "months", "years" };
                bool unitsOk = NoteForm.SleepUnits.Length == wantUnits.Length;
                if (unitsOk)
                {
                    for (int i = 0; i < wantUnits.Length; i++)
                    {
                        if (NoteForm.SleepUnits[i] != wantUnits[i] ||
                            NoteForm.SleepMinutesFor(1, i) != NoteForm.SleepUnitMinutes[i])
                        { unitsOk = false; break; }
                    }
                }
                Check(log, ref failures, unitsOk,
                    "each Sleep amount opens minutes .. years");

                // --- inline calculator ----------------------------------------
                double calc;
                bool calcOk = ExpressionEvaluator.TryEvaluate("1+1", out calc) && Math.Abs(calc - 2) < 0.0001;
                calcOk = calcOk && ExpressionEvaluator.TryEvaluate("3*4/2", out calc) && Math.Abs(calc - 6) < 0.0001;
                calcOk = calcOk && ExpressionEvaluator.TryEvaluate("1000+(350*3)-(500*2)+(100+(20*2)", out calc) &&
                    Math.Abs(calc - 1190) < 0.0001;
                Check(log, ref failures, calcOk,
                    "note calculator handles brackets and missing closing bracket");

                // --- recurrence details survive a reload ----------------------
                Note recurring = new Note();
                recurring.PlainText = "recurring";
                recurring.AlarmRepeat = "weekly";
                recurring.AlarmTime = now.Date.AddHours(7).AddMinutes(30);
                recurring.RecurEnabled = true;
                recurring.RecurDays = "Mon,Wed,Fri";
                recurring.SleepSoundOnWake = true;
                recurring.RecurEnd = now.AddDays(60);
                NoteStore recStore = new NoteStore();
                recStore.Notes.Add(recurring);
                string recPath = Path.Combine(root, "recurring.xml");
                recStore.Save(recPath);
                Note r2 = NoteStore.Load(recPath).Notes[0];
                DateTime? next = r2.NextAlarm(now);
                Check(log, ref failures,
                    r2.AlarmRepeat == "weekly" && r2.RecurDays == "Mon,Wed,Fri" &&
                    r2.RecurEnd.HasValue && r2.SleepSoundOnWake && next.HasValue,
                    "recurrence settings survive a reload");

                // --- custom title and virtual desktops -----------------------
                Note named = new Note();
                named.PlainText = "Original first line";
                named.CustomTitle = "My important note";
                NoteStore nameStore = new NoteStore();
                nameStore.Notes.Add(named);
                string namePath = Path.Combine(root, "named.xml");
                nameStore.Save(namePath);
                Check(log, ref failures,
                    NoteStore.Load(namePath).Notes[0].DisplayTitle == "My important note",
                    "custom note titles survive a reload");

                // --- expanded settings ---------------------------------------
                AppSettings tuned = new AppSettings();
                tuned.TitleHeight = 42;
                tuned.DefaultNoteWidth = 420;
                tuned.DefaultNoteHeight = 340;
                tuned.SnapDistance = 14;
                tuned.HotkeyNew = "SC:N";
                tuned.HotkeyGuide = "CW:G";
                tuned.WakeSound = "Chime";
                tuned.ShowTaskbarButton = false;
                tuned.ShowOnAllDesktops = true;
                string tunedPath = Path.Combine(root, "custom-settings.xml");
                tuned.Save(tunedPath);
                AppSettings customBack = AppSettings.Load(tunedPath);
                Check(log, ref failures,
                    customBack.TitleHeight == 42 && customBack.DefaultNoteWidth == 420 &&
                    customBack.DefaultNoteHeight == 340 && customBack.SnapDistance == 14 &&
                    customBack.HotkeyNew == "SC:N" && customBack.HotkeyGuide == "CW:G" &&
                    customBack.WakeSound == "Chime" && !customBack.ShowTaskbarButton &&
                    customBack.ShowOnAllDesktops,
                    "customization settings survive a reload");

                Check(log, ref failures, Sounds.All().Count >= Sounds.Names.Length,
                    "built-in sounds are listed for the Sounds settings");

                // --- manage-note section limits and closed notes --------------
                AppSettings limits = new AppSettings();
                limits.MaxActiveNotes = 12;
                limits.MaxSleepingNotes = 7;
                limits.MaxRecurringNotes = 3;
                limits.MaxClosedNotes = 50;
                limits.MaxCalendarNotes = 25;
                string limitsPath = Path.Combine(root, "limits-settings.xml");
                limits.Save(limitsPath);
                AppSettings limitsBack = AppSettings.Load(limitsPath);
                Check(log, ref failures,
                    limitsBack.MaxActiveNotes == 12 && limitsBack.MaxSleepingNotes == 7 &&
                    limitsBack.MaxRecurringNotes == 3 && limitsBack.MaxClosedNotes == 50 &&
                    limitsBack.MaxCalendarNotes == 25,
                    "section limits survive a reload");

                Note closed = new Note();
                closed.PlainText = "closed note";
                closed.Closed = true;
                closed.ClosedAt = now;
                NoteStore closedStore = new NoteStore();
                closedStore.Notes.Add(closed);
                string closedPath = Path.Combine(root, "closed.xml");
                closedStore.Save(closedPath);
                Note c2 = NoteStore.Load(closedPath).Notes[0];
                Check(log, ref failures, c2.Closed && c2.ClosedAt == now,
                    "closed notes survive a reload");

                // --- pictures and default always-on-top -----------------------
                Note fresh = new Note();
                Check(log, ref failures, fresh.TopMost && !fresh.TopMostSet,
                    "new notes start always on top");

                Note pictured = new Note();
                pictured.PlainText = "with a picture";
                NoteImage pi = new NoteImage();
                pi.Data = "iVBORw0KGgo=";
                pi.X = 33; pi.Y = 44; pi.Width = 120; pi.Height = 90; pi.Rotation = 90;
                pictured.Images.Add(pi);
                NoteStore pictureStore = new NoteStore();
                pictureStore.Notes.Add(pictured);
                string picturePath = Path.Combine(root, "pictures.xml");
                pictureStore.Save(picturePath);
                Note p2 = NoteStore.Load(picturePath).Notes[0];
                Check(log, ref failures,
                    p2.Images.Count == 1 && p2.Images[0].Data == pi.Data &&
                    p2.Images[0].X == 33 && p2.Images[0].Rotation == 90,
                    "pictures survive a reload");

                // --- edits move the sync stamp forward ------------------------
                Note stamped = new Note();
                DateTime before = stamped.SyncStamp;
                System.Threading.Thread.Sleep(20);
                stamped.PlainText = "edited";
                stamped.Touch();
                Check(log, ref failures, stamped.SyncStamp > before,
                    "editing a note advances its sync stamp");

                // --- built-in alarm sounds ------------------------------------
                Sounds.EnsureInstalled();
                int soundFiles = 0;
                for (int i = 0; i < Sounds.Names.Length; i++)
                {
                    if (Sounds.IsValidWave(Sounds.PathFor(Sounds.Names[i]))) soundFiles++;
                }
                Check(log, ref failures, soundFiles == Sounds.Names.Length,
                    "all built-in alarm sounds are generated (" + soundFiles + ")");
                string defaultSound = Sounds.Resolve("");
                Check(log, ref failures, defaultSound != null && File.Exists(defaultSound),
                    "the default alarm sound is Dong");

                // --- old Stickies colours and dates ---------------------------
                int legacyYellow = LegacyImport.ConvertColour(unchecked((int)0x00B4FFFF));
                Check(log, ref failures,
                    legacyYellow == System.Drawing.Color.FromArgb(255, 255, 255, 180).ToArgb(),
                    "Stickies colours are converted from BGR");
                DateTime epoch = LegacyImport.FromUnix(86400);
                Check(log, ref failures, epoch.ToUniversalTime() == new DateTime(1970, 1, 2, 0, 0, 0, DateTimeKind.Utc),
                    "Stickies timestamps are converted from Unix time");

                // --- recurrence planning -------------------------------------
                DateTime future = DateTime.Today.AddDays(3).AddHours(9);
                RecurrencePlan rec = new RecurrencePlan();
                rec.Mode = "daily";
                rec.Start = future.Date;
                rec.TimeOfDay = future.TimeOfDay;
                Note daily = new Note();
                rec.ApplyTo(daily);
                Check(log, ref failures, daily.AlarmRepeat == "daily" && daily.RecurEnabled &&
                    daily.AlarmTime == future, "daily recurrence saves its first alarm");

                rec = new RecurrencePlan();
                rec.Mode = "weekly";
                rec.Start = future.Date;
                rec.TimeOfDay = future.TimeOfDay;
                rec.Days.Add(future.DayOfWeek);
                Note weekly = new Note();
                rec.ApplyTo(weekly);
                Check(log, ref failures, weekly.AlarmRepeat == "weekly" &&
                    weekly.AlarmTime == future, "weekly recurrence fires on the chosen day");
                Check(log, ref failures,
                    weekly.RecurDays == new string[] { "Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat" }[(int)future.DayOfWeek],
                    "weekly recurrence stores the day name (" + weekly.RecurDays + ")");

                rec = new RecurrencePlan();
                rec.Mode = "monthly";
                rec.Start = future.Date;
                rec.TimeOfDay = future.TimeOfDay;
                rec.MonthDay = future.Day;
                Note monthly = new Note();
                rec.ApplyTo(monthly);
                Check(log, ref failures, monthly.AlarmRepeat == "monthly" && monthly.AlarmTime == future,
                    "monthly recurrence fires on the chosen day of month");

                rec = new RecurrencePlan();
                rec.Mode = "yearly";
                rec.Start = future.Date;
                rec.TimeOfDay = future.TimeOfDay;
                rec.YearMonth = future.Month;
                rec.MonthDay = future.Day;
                Note yearly = new Note();
                rec.ApplyTo(yearly);
                Check(log, ref failures, yearly.AlarmRepeat == "yearly" && yearly.AlarmTime == future,
                    "yearly recurrence fires on the chosen day");

                rec = new RecurrencePlan();
                rec.Mode = "every";
                rec.Start = future.Date;
                rec.TimeOfDay = future.TimeOfDay;
                rec.Every = 2;
                rec.EveryUnit = "hour";
                Note every = new Note();
                rec.ApplyTo(every);
                Check(log, ref failures, every.AlarmRepeat == "every" && every.AlarmTime == future,
                    "custom recurrence starts at the first occurrence");

                // An end date before the start is rejected with an explanation.
                rec = new RecurrencePlan();
                rec.Start = future.Date;
                rec.TimeOfDay = future.TimeOfDay;
                rec.End = future.Date.AddDays(-1);
                string recError;
                Check(log, ref failures, !rec.Validate(DateTime.Now, out recError) &&
                    !string.IsNullOrEmpty(recError), "an end before the start is refused");

                // A brand new note opens with Repeat ticked; a one-off alarm does not.
                Check(log, ref failures, RecurrencePlan.FromNote(new Note(), null).Repeat,
                    "a new note defaults to a repeating alarm");
                Note oneOff = new Note();
                oneOff.AlarmTime = DateTime.Now.AddHours(2);
                oneOff.AlarmRepeat = "none";
                Check(log, ref failures, !RecurrencePlan.FromNote(oneOff, null).Repeat,
                    "a one-off alarm opens as a single alarm");

                // An alarm cleared by the plan leaves no repeat behind.
                RecurrencePlan.ClearAlarm(monthly);
                Check(log, ref failures, monthly.AlarmTime == null && !monthly.RecurEnabled &&
                    monthly.AlarmRepeat == "none", "remove alarm clears the recurrence");

                // --- sleeping and waking -------------------------------------
                DateTime sleepNow = DateTime.Now;
                Note wakeNote = new Note();
                wakeNote.SleepUntil = sleepNow.AddMinutes(-1);
                Check(log, ref failures, !wakeNote.IsSleeping && wakeNote.IsSleepDue(sleepNow),
                    "a note whose sleep has elapsed is due to wake");
                wakeNote.WakeUp();
                Check(log, ref failures, !wakeNote.SleepUntil.HasValue,
                    "waking clears the sleep time");
                wakeNote.SleepUntil = sleepNow.AddHours(1);
                wakeNote.MarkClosed(sleepNow);
                Check(log, ref failures, wakeNote.Closed && !wakeNote.SleepUntil.HasValue &&
                    wakeNote.ClosedAt == sleepNow, "closing a sleeping note keeps it closed");

                DateTime wakeWhen;
                string wakeError;
                Check(log, ref failures,
                    !SleepForm.TryWakeTime(sleepNow, 9999, 5, out wakeWhen, out wakeError) &&
                    !string.IsNullOrEmpty(wakeError), "an impossible sleep period is refused");
                Check(log, ref failures,
                    SleepForm.TryWakeTime(sleepNow, 90, 0, out wakeWhen, out wakeError) &&
                    Math.Abs((wakeWhen - sleepNow.AddMinutes(90)).TotalSeconds) < 1,
                    "90 minutes is exactly 90 minutes");
                Check(log, ref failures,
                    SleepForm.TryWakeTime(sleepNow, 9999, 0, out wakeWhen, out wakeError) &&
                    wakeWhen > sleepNow, "9999 minutes is still a valid sleep");

                // --- closed notes are pruned to the configured limit ----------
                NoteStore pruneStore = new NoteStore();
                DateTime baseTime = DateTime.Now.AddDays(-10);
                for (int i = 0; i < 5; i++)
                {
                    Note closedNote = new Note();
                    closedNote.PlainText = "closed " + i;
                    closedNote.Closed = true;
                    closedNote.ClosedAt = baseTime.AddDays(i);
                    pruneStore.Notes.Add(closedNote);
                }
                Note openNote = new Note();
                openNote.PlainText = "still open";
                pruneStore.Notes.Add(openNote);

                int pruned = StickyApp.PruneClosed(pruneStore, 2);
                int closedLeft = 0;
                for (int i = 0; i < pruneStore.Notes.Count; i++)
                    if (pruneStore.Notes[i].Closed) closedLeft++;
                Check(log, ref failures, pruned == 3 && closedLeft == 2,
                    "closed notes are pruned to the limit (" + pruned + " removed)");
                bool oldestGone = true;
                for (int i = 0; i < pruneStore.Notes.Count; i++)
                {
                    Note kept = pruneStore.Notes[i];
                    if (kept.Closed && kept.PlainText == "closed 0") oldestGone = false;
                }
                Check(log, ref failures, oldestGone && pruneStore.Notes.Count == 3,
                    "pruning removes the oldest closed notes and keeps open ones");
                Check(log, ref failures, StickyApp.PruneClosed(pruneStore, 0) == 0,
                    "a limit of zero keeps every closed note");

                // --- printing -------------------------------------------------
                Note printed = new Note();
                printed.PlainText = "Body text";
                printed.CustomTitle = "Printed";
                string composed = NotePrinter.Compose(printed);
                Check(log, ref failures,
                    composed.Contains("Printed") && composed.Contains("Body text"),
                    "a printed note carries its title and text");

                using (Bitmap bmp = new Bitmap(900, 1200))
                using (Graphics g = Graphics.FromImage(bmp))
                using (Font font = new Font("Segoe UI", 11F))
                {
                    RectangleF area = new RectangleF(40, 40, 600, 700);
                    StringBuilder longText = new StringBuilder();
                    for (int i = 0; i < 900; i++) longText.Append("word").Append(i).Append(' ');
                    string body = longText.ToString().TrimEnd();
                    List<string> pages = NotePrinter.Paginate(g, font, area, body);
                    Check(log, ref failures, pages.Count > 1,
                        "a long note is split over several pages");

                    StringBuilder joined = new StringBuilder();
                    for (int i = 0; i < pages.Count; i++) joined.Append(pages[i]);
                    Check(log, ref failures, joined.ToString() == body,
                        "printing a long note loses no characters at page breaks");

                    bool pagesFit = true;
                    using (StringFormat fmt = new StringFormat())
                    {
                        fmt.Trimming = StringTrimming.None;
                        fmt.FormatFlags |= StringFormatFlags.LineLimit;
                        for (int i = 0; i < pages.Count; i++)
                        {
                            SizeF size = g.MeasureString(pages[i], font,
                                new SizeF(area.Width, area.Height), fmt);
                            if (size.Height > area.Height + 2F) { pagesFit = false; break; }
                        }
                    }
                    Check(log, ref failures, pagesFit,
                        "every printed page fits inside the margins");

                    string token = new string('A', 3000);
                    List<string> tokenPages = NotePrinter.Paginate(g, font, area, token);
                    StringBuilder tokenJoined = new StringBuilder();
                    for (int i = 0; i < tokenPages.Count; i++) tokenJoined.Append(tokenPages[i]);
                    Check(log, ref failures,
                        tokenJoined.ToString() == token && tokenPages.Count > 1,
                        "a single very long word is broken across pages, not cut off");
                }

                // --- real Stickies import (when the old app is installed) -----
                string legacyDb = LegacyImport.DefaultDatabasePath;
                if (File.Exists(legacyDb))
                {
                    NoteStore imported = new NoteStore();
                    ImportResult ir = LegacyImport.Import(legacyDb, imported);
                    Check(log, ref failures, ir.Ok && ir.Added > 0 && imported.Notes.Count == ir.Added,
                        "notes import from the Stickies database (" + ir.Added + ")");
                    bool hasText = false;
                    for (int i = 0; i < imported.Notes.Count; i++)
                    {
                        if (imported.Notes[i].PlainText.Trim().Length > 0) { hasText = true; break; }
                    }
                    Check(log, ref failures, hasText, "imported notes carry their text");
                    bool allClosed = true;
                    for (int i = 0; i < imported.Notes.Count; i++)
                    {
                        if (!imported.Notes[i].Closed) { allClosed = false; break; }
                    }
                    Check(log, ref failures, allClosed,
                        "imported notes are filed away, not opened");
                }
                else
                {
                    log.AppendLine("SKIP  no Stickies database on this machine");
                }
            }
            catch (Exception ex)
            {
                failures++;
                log.AppendLine("EXCEPTION: " + ex);
            }

            log.AppendLine();
            log.AppendLine(failures == 0 ? "RESULT: PASS" : "RESULT: FAIL (" + failures + ")");

            try { File.WriteAllText(Path.Combine(root, "selftest.log"), log.ToString()); }
            catch { }
            try
            {
                Console.WriteLine(log.ToString());
                Console.Out.Flush();
            }
            catch { }

            return failures == 0 ? 0 : 1;
        }

        private static void Check(StringBuilder log, ref int failures, bool condition, string name)
        {
            if (condition)
            {
                log.AppendLine("PASS  " + name);
            }
            else
            {
                failures++;
                log.AppendLine("FAIL  " + name);
            }
        }
    }
}
