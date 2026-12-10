using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace StickiesClone
{
    /// <summary>
    /// Smoke test for the windows: renders each dialog to a PNG, reports
    /// overlapping or clipped controls, and then drives the recurrence and
    /// sleep dialogs the way a user would. Run the built exe with
    /// <c>--uismoke [output folder]</c>; nothing in the real profile is touched.
    /// <c>--screenshots [folder]</c> renders the same windows with demo notes
    /// for the documentation.
    /// </summary>
    public static class UiSmoke
    {
        private static StringBuilder log;
        private static int failures;
        private static string outputDir;
        private static string progressPath;

        private static void Step(string name)
        {
            try
            {
                Console.WriteLine("STEP  " + name);
                Console.Out.Flush();
                if (progressPath != null) File.AppendAllText(progressPath, DateTime.Now.ToString("HH:mm:ss.fff") + "  " + name + "\r\n");
            }
            catch { }
        }

        public static int Run(string output)
        {
            return RunCore(output, false);
        }

        /// <summary>
        /// Renders the windows with realistic sample notes and no behaviour
        /// checks. Used to produce the pictures shown in the documentation.
        /// </summary>
        public static int RunShots(string output)
        {
            return RunCore(output, true);
        }

        private static int RunCore(string output, bool shots)
        {
            log = new StringBuilder();
            failures = 0;

            string root = Path.Combine(Path.GetTempPath(),
                "jigudas-stickies-" + (shots ? "shots-" : "uismoke-") +
                DateTime.Now.ToString("yyyyMMdd-HHmmss"));
            Environment.SetEnvironmentVariable("STICKIESCLONE_HOME", root);
            Directory.CreateDirectory(root);
            outputDir = string.IsNullOrEmpty(output) ? Path.Combine(root, "screens") : output;
            Directory.CreateDirectory(outputDir);
            progressPath = Path.Combine(root, "progress.txt");
            Step("start");

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            AppSettings settings = new AppSettings();
            settings.FirstRun = false;
            settings.StartHidden = true;
            settings.ShowTaskbarButton = false;
            settings.BackupIntervalMinutes = 0;
            settings.SyncOnStart = false;
            settings.SyncOnExit = false;
            settings.TrayTipShown = true;
            if (shots) settings.BackupFolder = @"D:\Note backups";
            settings.Save(AppPaths.SettingsFile);

            StickyApp app = null;
            try
            {
                app = new StickyApp(false);
                Step("app started");

                if (shots)
                {
                    Note[] demo = SeedDemoNotes(app);
                    Render(new RecurrenceForm(demo[1], app.Settings), "recurrence-weekly");
                    Render(new SleepForm(demo[2], app.Settings), "sleep");
                    Render(new BackupSyncForm(app), "backup-sync");
                    Render(new ManageForm(app), "manage");
                    RenderNote(app, demo[0]);
                    RenderSettings(app);
                    Step("screenshots done");
                }
                else
                {
                    Note sample = SampleNote();
                    app.Store.Notes.Add(sample);
                    app.SaveNow();

                    Render(new RecurrenceForm(sample, app.Settings), "recurrence-weekly");
                    Render(new RecurrenceForm(new Note(), app.Settings), "recurrence-new");
                    Render(new SleepForm(sample, app.Settings), "sleep");
                    Render(new SleepForm(new Note(), app.Settings), "sleep-new");
                    Render(new SectionLimitsForm(app.Settings), "section-limits");
                    Render(new TextPrompt("Rename title", "New title:", "A sample title"), "text-prompt");
                    Render(new RestoreForm(app), "restore");
                    Render(new BackupSyncForm(app), "backup-sync");
                    Render(new GuideForm(app), "guide");
                    Render(new ManageForm(app), "manage");
                    RenderNote(app, sample);
                    RenderSettings(app);

                    TestRecurrence(app);
                    TestSleep(app);
                    TestWakeAndClose(app);
                    Step("behaviour checks done");
                }
            }
            catch (Exception ex)
            {
                failures++;
                log.AppendLine("EXCEPTION: " + ex);
            }
            finally
            {
                Step("shutdown");
                try { if (app != null) app.ShutdownQuietly(); } catch (Exception ex) { Log.Write("uismoke shutdown: " + ex.Message); }
            }

            log.AppendLine();
            log.AppendLine(failures == 0 ? "RESULT: PASS" : "RESULT: FAIL (" + failures + ")");
            try { File.WriteAllText(Path.Combine(root, "uismoke.log"), log.ToString()); } catch { }
            try { Console.WriteLine(log.ToString()); } catch { }
            return failures == 0 ? 0 : 1;
        }

        private static Note SampleNote()
        {
            Note n = new Note();
            n.PlainText = "Smoke test note\r\nsecond line";
            n.CustomTitle = "Smoke test";
            n.AlarmTime = DateTime.Now.AddDays(2).Date.AddHours(9).AddMinutes(30);
            n.AlarmRepeat = "weekly";
            n.RecurEnabled = true;
            n.RecurDays = "Mon,Wed,Fri";
            n.RecurMonthDay = 12;
            n.RecurNth = 2;
            n.RecurWeekday = 3;
            n.RecurYearMonth = 7;
            n.RecurEvery = 2;
            n.RecurEveryUnit = "day";
            n.SleepType = "for";
            n.SleepHours = 2;
            n.SleepMinutes = 30;
            n.SleepUntil = DateTime.Now.AddHours(2);
            n.SleepSoundOnWake = true;
            n.Touch();
            return n;
        }

        /// <summary>
        /// Demo content for the documentation pictures: ordinary sticky notes
        /// in several colours, one sleeping, one recurring and one closed.
        /// Nothing here comes from a real profile.
        /// </summary>
        private static Note[] SeedDemoNotes(StickyApp app)
        {
            app.Store.Notes.Clear();

            Note weekend = DemoNote("Weekend plan",
                "Saturday\r\nFarmers market\r\nFix the bike\r\n\r\nSunday\r\nLong walk\r\nCall family",
                "{\\rtf1\\ansi\\deff0{\\fonttbl{\\f0\\fswiss Segoe UI;}}" +
                "\\f0\\fs22 \\b Weekend plan\\b0\\par\\par" +
                "\\i Saturday\\i0\\par Farmers market\\par Fix the bike\\par\\par" +
                "\\i Sunday\\i0\\par Long walk\\par Call family\\par}",
                1, 340, 340, 0);
            Note groceries = DemoNote("Groceries",
                "Milk\r\nEggs\r\nSourdough bread\r\nCoffee beans\r\nOlive oil",
                null, 0, 300, 260, 1);
            Note ideas = DemoNote("Project ideas",
                "1. Offline sync\r\n2. Calendar view\r\n3. Quick capture hotkey",
                null, 2, 300, 240, 2);
            Note dentist = DemoNote("Call the dentist",
                "Thursday at 10:30\r\nAsk about a check-up",
                null, 3, 300, 220, 3);
            dentist.AlarmTime = DateTime.Now.AddDays(1).Date.AddHours(10).AddMinutes(30);
            dentist.AlarmRepeat = "none";
            Note plants = DemoNote("Water the plants",
                "The ferns and the basil",
                null, 1, 300, 220, 4);
            plants.SleepUntil = DateTime.Now.AddHours(9);
            plants.SleepType = "until";
            Note insurance = DemoNote("Renew home insurance",
                "Policy ends next month",
                null, 5, 300, 230, 5);
            insurance.AlarmTime = DateTime.Now.AddDays(20).Date.AddHours(9);
            insurance.AlarmRepeat = "weekly";
            insurance.RecurEnabled = true;
            insurance.RecurDays = "Mon,Wed,Fri";
            Note closed = DemoNote("Old shopping list",
                "Batteries\r\nLight bulbs",
                null, 6, 300, 220, 8);
            closed.Closed = true;
            closed.ClosedAt = DateTime.Now.AddDays(-6);

            app.Store.Notes.Add(weekend);
            app.Store.Notes.Add(groceries);
            app.Store.Notes.Add(ideas);
            app.Store.Notes.Add(dentist);
            app.Store.Notes.Add(plants);
            app.Store.Notes.Add(insurance);
            app.Store.Notes.Add(closed);
            app.SaveNow();
            return new Note[] { weekend, insurance, plants };
        }

        private static Note DemoNote(string title, string body, string rtf,
            int colour, int width, int height, int daysOld)
        {
            Note n = new Note();
            n.CustomTitle = title;
            n.PlainText = body;
            n.Rtf = rtf == null ? "" : rtf;
            n.Colour = Theme.Palette[colour].ToArgb();
            n.Width = width;
            n.Height = height;
            n.UnrolledHeight = height;
            n.X = 60;
            n.Y = 60;
            n.TopMost = false;
            n.TopMostSet = true;
            n.Created = DateTime.Now.AddDays(-daysOld - 1);
            n.Touch();
            n.Created = DateTime.Now.AddDays(-daysOld - 1);
            n.Modified = DateTime.Now.AddDays(-daysOld);
            n.ModifiedUtc = n.Modified.ToUniversalTime();
            return n;
        }

        private static void RenderSettings(StickyApp app)
        {
            Step("render settings");
            SettingsForm form = new SettingsForm(app);
            try
            {
                form.ShowInTaskbar = false;
                form.StartPosition = FormStartPosition.Manual;
                form.Location = new Point(-4000, -4000);
                form.Show();
                Application.DoEvents();
                string[] pages = { "Desktop", "New notes", "Alerts", "App", "Hotkeys", "Backup & sync", "Sounds" };
                for (int i = 0; i < pages.Length; i++)
                {
                    form.ShowPage(pages[i]);
                    Application.DoEvents();
                    CheckLayout(form, "settings-" + pages[i]);
                    SavePicture(form, "settings-" + Slug(pages[i]));
                }
            }
            finally
            {
                form.Hide();
                form.Dispose();
            }
        }

        private static void RenderNote(StickyApp app, Note note)
        {
            Step("render note");
            int x = note.X, y = note.Y;
            NoteForm form = new NoteForm(app, note);
            try
            {
                Prepare(form);
                form.Show();
                Application.DoEvents();
                CheckLayout(form, "note");
                SavePicture(form, "note");
            }
            finally
            {
                form.Hide();
                form.Dispose();
                note.X = x;
                note.Y = y;
            }
        }

        private static void Render(Form form, string name)
        {
            Step("render " + name);
            try
            {
                Prepare(form);
                form.Show();
                Application.DoEvents();
                CheckLayout(form, name);
                SavePicture(form, name);
            }
            catch (Exception ex)
            {
                failures++;
                log.AppendLine("FAIL  " + name + " could not be rendered: " + ex.Message);
            }
            finally
            {
                try { form.Hide(); form.Dispose(); } catch { }
            }
        }

        private static void Prepare(Form form)
        {
            form.ShowInTaskbar = false;
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(-4000, -4000);
        }

        [DllImport("user32.dll")]
        private static extern bool PrintWindow(IntPtr hwnd, IntPtr hdc, uint flags);

        private static void SavePicture(Form form, string name)
        {
            try
            {
                int width = Math.Max(1, form.Width);
                int height = Math.Max(1, form.Height);
                using (Bitmap bitmap = new Bitmap(width, height))
                {
                    // PrintWindow asks the window to paint itself, so unlike
                    // DrawToBitmap it also captures a RichTextBox's contents.
                    bool printed = false;
                    using (Graphics g = Graphics.FromImage(bitmap))
                    {
                        IntPtr hdc = g.GetHdc();
                        try { printed = PrintWindow(form.Handle, hdc, 0); }
                        finally { g.ReleaseHdc(hdc); }
                    }
                    if (!printed)
                        form.DrawToBitmap(bitmap, new Rectangle(0, 0, width, height));
                    bitmap.Save(Path.Combine(outputDir, name + ".png"), ImageFormat.Png);
                }
            }
            catch (Exception ex)
            {
                log.AppendLine("INFO  could not save " + name + ".png: " + ex.Message);
            }
        }

        private static string Slug(string text)
        {
            return text.ToLowerInvariant().Replace(" ", "-").Replace("&", "and");
        }

        // --- layout checks ---------------------------------------------------

        private static void CheckLayout(Control parent, string formName)
        {
            List<Control> kids = new List<Control>();
            foreach (Control c in parent.Controls)
                if (c.Visible) kids.Add(c);

            for (int i = 0; i < kids.Count; i++)
            {
                Rectangle a = kids[i].Bounds;
                for (int j = i + 1; j < kids.Count; j++)
                {
                    Rectangle b = kids[j].Bounds;
                    if (!a.IntersectsWith(b)) continue;
                    if (DeliberateOverlap(kids[i], kids[j])) continue;
                    failures++;
                    log.AppendLine("FAIL  overlap in " + formName + ": " + Describe(kids[i]) +
                        "  <->  " + Describe(kids[j]));
                }
            }

            ScrollableControl scroll = parent as ScrollableControl;
            if (scroll == null || !scroll.AutoScroll)
            {
                Rectangle client = parent.ClientRectangle;
                for (int i = 0; i < kids.Count; i++)
                {
                    Rectangle b = kids[i].Bounds;
                    if (b.Right > client.Right + 1 || b.Bottom > client.Bottom + 1 ||
                        b.Left < client.Left - 1 || b.Top < client.Top - 1)
                    {
                        failures++;
                        log.AppendLine("FAIL  clipped in " + formName + ": " + Describe(kids[i]) +
                            " (" + b + " outside " + client + ")");
                    }
                }
            }

            // A fixed-width button silently cuts its caption ("Backup & sync..."
            // appeared as "Backup"). Any button whose text needs more room than
            // it has is a layout bug unless it asks for an ellipsis.
            for (int i = 0; i < kids.Count; i++)
            {
                Button button = kids[i] as Button;
                if (button == null || button.AutoEllipsis || string.IsNullOrEmpty(button.Text)) continue;
                // Measure the caption itself, not the control's preferred size:
                // the small title-bar buttons are deliberately compact and a
                // single glyph fits even though the default button padding is
                // wider than the button.
                int textWidth = TextRenderer.MeasureText(button.Text, button.Font).Width;
                if (textWidth > button.Width - 4)
                {
                    failures++;
                    log.AppendLine("FAIL  text clipped in " + formName + ": " + Describe(button) +
                        " needs " + textWidth + " px");
                }
            }

            // "Backup & sync" must not be shown as "Backup sync": a single
            // unprotected "&" is an accelerator marker, not part of the text.
            for (int i = 0; i < kids.Count; i++)
            {
                Label label = kids[i] as Label;
                if (label != null && label.UseMnemonic && HasSingleAmpersand(label.Text))
                {
                    failures++;
                    log.AppendLine("FAIL  caption hides & in " + formName + ": " + Describe(label));
                }
                Button b = kids[i] as Button;
                if (b != null && b.UseMnemonic && HasSingleAmpersand(b.Text))
                {
                    failures++;
                    log.AppendLine("FAIL  caption hides & in " + formName + ": " + Describe(b));
                }
            }

            for (int i = 0; i < parent.Controls.Count; i++)
            {
                Control c = parent.Controls[i];
                if (c.Visible && c.Controls.Count > 0) CheckLayout(c, formName);
            }
        }

        /// <summary>True when the text has an "&amp;" that would be swallowed as a mnemonic.</summary>
        private static bool HasSingleAmpersand(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] != '&') continue;
                if (i + 1 < text.Length && text[i + 1] == '&') { i++; continue; }
                return true;
            }
            return false;
        }

        /// <summary>Labels may sit next to a container; everything else must not overlap.</summary>
        private static bool DeliberateOverlap(Control a, Control b)
        {
            if (a is Label && b is Label) return true;
            if (a is Label && b is GroupBox) return true;
            if (a is GroupBox && b is Label) return true;
            return false;
        }

        private static string Describe(Control c)
        {
            string text = c.Text;
            if (text != null && text.Length > 34) text = text.Substring(0, 34) + "...";
            return c.GetType().Name + "[" + text + "]" + c.Bounds;
        }

        private static void Check(bool condition, string name)
        {
            if (condition) log.AppendLine("PASS  " + name);
            else { failures++; log.AppendLine("FAIL  " + name); }
        }

        private static void Check(bool condition, string name, string detail)
        {
            Check(condition, name + (condition ? "" : " - " + detail));
        }

        // --- dialog behaviour -------------------------------------------------

        private static void TestRecurrence(StickyApp app)
        {
            Step("test recurrence");
            // Choosing Monthly must survive the "day of month" option, and must
            // be saved as a monthly alarm rather than falling through to "every".
            Note note = new Note();
            RecurrenceForm form = new RecurrenceForm(note, app.Settings);
            try
            {
                Prepare(form);
                form.Show();
                Application.DoEvents();

                RadioButton monthly = FindRadio(form, "Monthly");
                Check(monthly != null, "recurrence dialog offers Monthly");
                if (monthly == null) return;
                monthly.Checked = true;
                Check(monthly.Checked, "Monthly stays selected when its options are shown");

                string error;
                bool saved = form.TrySave(out error);
                if (!saved) log.AppendLine("INFO  monthly not saved: " + error);
                Check(saved && note.AlarmRepeat == "monthly", "Monthly is saved as a monthly alarm",
                    saved ? "saved '" + note.AlarmRepeat + "'" : error);
                Check(note.AlarmTime.HasValue && note.AlarmTime.Value > DateTime.Now,
                    "the monthly alarm is in the future",
                    note.AlarmTime.HasValue ? note.AlarmTime.Value.ToString() : "no alarm");
            }
            finally
            {
                form.Hide();
                form.Dispose();
            }

            // Weekly needs at least one day and keeps the chosen days.
            Note weekly = new Note();
            form = new RecurrenceForm(weekly, app.Settings);
            try
            {
                Prepare(form);
                form.Show();
                Application.DoEvents();
                RadioButton w = FindRadio(form, "Weekly");
                CheckBox mon = FindCheck(form, "Mon");
                Check(w != null && mon != null, "recurrence dialog offers Weekly and day names");
                if (w == null || mon == null) return;
                w.Checked = true;
                mon.Checked = true;
                string error;
                bool saved = form.TrySave(out error);
                if (!saved) log.AppendLine("INFO  weekly not saved: " + error);
                Check(saved && weekly.AlarmRepeat == "weekly" && weekly.RecurDays == "Mon",
                    "Weekly saves only the ticked day",
                    saved ? "saved '" + weekly.AlarmRepeat + "' / '" + weekly.RecurDays + "'" : error);
            }
            finally
            {
                form.Hide();
                form.Dispose();
            }

            // Clearing "Repeat" leaves a single alarm at the chosen time.
            Note single = new Note();
            form = new RecurrenceForm(single, app.Settings);
            try
            {
                Prepare(form);
                form.Show();
                Application.DoEvents();
                CheckBox repeat = FindCheck(form, "Repeat");
                Check(repeat != null && repeat.Checked, "a new note opens with Repeat ticked");
                if (repeat == null) return;
                repeat.Checked = false;
                string error;
                bool saved = form.TrySave(out error);
                if (!saved) log.AppendLine("INFO  single alarm not saved: " + error);
                Check(saved && single.AlarmRepeat == "none", "clearing Repeat saves a single alarm",
                    saved ? "saved '" + single.AlarmRepeat + "'" : error);
                Check(single.AlarmTime.HasValue, "the single alarm keeps a time");
            }
            finally
            {
                form.Hide();
                form.Dispose();
            }

            // Yearly and custom ("every N units") modes save as themselves.
            Note yearly = new Note();
            form = new RecurrenceForm(yearly, app.Settings);
            try
            {
                Prepare(form);
                form.Show();
                Application.DoEvents();
                RadioButton yearlyMode = FindRadio(form, "Yearly");
                Check(yearlyMode != null, "recurrence dialog offers Yearly");
                if (yearlyMode == null) return;
                yearlyMode.Checked = true;
                string error;
                bool saved = form.TrySave(out error);
                if (!saved) log.AppendLine("INFO  yearly not saved: " + error);
                Check(saved && yearly.AlarmRepeat == "yearly" &&
                    yearly.AlarmTime.HasValue && yearly.AlarmTime.Value > DateTime.Now,
                    "Yearly is saved as a yearly alarm",
                    saved ? "saved '" + yearly.AlarmRepeat + "'" : error);
            }
            finally
            {
                form.Hide();
                form.Dispose();
            }

            Note every = new Note();
            form = new RecurrenceForm(every, app.Settings);
            try
            {
                Prepare(form);
                form.Show();
                Application.DoEvents();
                RadioButton everyMode = FindRadio(form, "Every");
                Check(everyMode != null, "recurrence dialog offers Every");
                if (everyMode == null) return;
                everyMode.Checked = true;
                string error;
                bool saved = form.TrySave(out error);
                if (!saved) log.AppendLine("INFO  every not saved: " + error);
                Check(saved && every.AlarmRepeat == "every" &&
                    every.AlarmTime.HasValue && every.AlarmTime.Value > DateTime.Now,
                    "custom recurrence is saved",
                    saved ? "saved '" + every.AlarmRepeat + "'" : error);
            }
            finally
            {
                form.Hide();
                form.Dispose();
            }

            // An end date before the start is refused instead of saving.
            Note badEnd = new Note();
            form = new RecurrenceForm(badEnd, app.Settings);
            try
            {
                Prepare(form);
                form.Show();
                Application.DoEvents();
                CheckBox last = FindCheck(form, "Last");
                DateTimePicker endPicker = FindLastDatePicker(form);
                Check(last != null && endPicker != null, "recurrence dialog has an end date");
                if (last == null || endPicker == null) return;
                last.Checked = true;
                endPicker.Value = DateTime.Today.AddDays(-2);
                string error;
                bool saved = form.TrySave(out error);
                Check(!saved && !string.IsNullOrEmpty(error) && badEnd.AlarmTime == null,
                    "an end before the start is refused in the dialog",
                    saved ? "saved anyway" : (error ?? "no message"));
            }
            finally
            {
                form.Hide();
                form.Dispose();
            }

            // Multi-select in Manage gives every chosen note the same rule.
            Note source = new Note();
            source.AlarmTime = DateTime.Now.AddDays(1);
            source.AlarmRepeat = "weekly";
            source.RecurEnabled = true;
            source.RecurDays = "Mon,Wed";
            source.RecurEnd = DateTime.Today.AddMonths(2);
            Note target = new Note();
            app.CopyRecurrence(source, target);
            Check(target.RecurEnabled && target.AlarmRepeat == "weekly" &&
                target.AlarmTime == source.AlarmTime && target.RecurDays == "Mon,Wed" &&
                target.RecurEnd == source.RecurEnd,
                "a recurrence can be copied to another note",
                target.AlarmRepeat + " " + target.RecurDays);
        }

        private static DateTimePicker FindLastDatePicker(Control parent)
        {
            DateTimePicker result = null;
            foreach (Control c in parent.Controls)
            {
                DateTimePicker p = c as DateTimePicker;
                if (p != null && p.Format == DateTimePickerFormat.Custom &&
                    p.CustomFormat != null && p.CustomFormat.IndexOf("MMM") >= 0)
                {
                    if (result == null || p.Value > result.Value) result = p;
                }
                DateTimePicker found = FindLastDatePicker(c);
                if (found != null && (result == null || found.Value > result.Value)) result = found;
            }
            return result;
        }

        private static void TestWakeAndClose(StickyApp app)
        {
            Step("test wake and close");

            // An elapsed sleep must clear once and not fire again on the next tick.
            Note sleeper = new Note();
            sleeper.PlainText = "wake me";
            sleeper.X = -4000;
            sleeper.Y = -4000;
            sleeper.SleepUntil = DateTime.Now.AddSeconds(-1);
            sleeper.SleepSoundOnWake = false;
            sleeper.SleepTriggerAlarm = false;
            sleeper.SleepTopOnWake = false;
            sleeper.Touch();
            app.Store.Notes.Add(sleeper);
            app.AllHidden = false;
            app.CheckWake();
            Check(!sleeper.SleepUntil.HasValue, "an elapsed sleep is cleared");
            Check(app.EnsureForm(sleeper).Visible, "a woken note is shown");
            app.CheckWake();
            Check(!sleeper.SleepUntil.HasValue, "the wake is not repeated");

            // The X / Alt+F4 route: close files the note under Closed, restore
            // brings it back. Confirmation is off so no dialog can block.
            bool ask = app.Settings.ConfirmNoteClosure;
            app.Settings.ConfirmNoteClosure = false;
            Note closer = new Note();
            closer.PlainText = "close me";
            closer.X = -4000;
            closer.Y = -4000;
            closer.Touch();
            app.Store.Notes.Add(closer);
            app.CloseNote(closer);
            Check(closer.Closed, "closing a note marks it closed");
            Check(!app.EnsureForm(closer).Visible, "a closed note leaves the desktop");
            app.ShowNote(closer);
            Check(!closer.Closed, "a closed note can be restored");
            app.Settings.ConfirmNoteClosure = ask;

            // Manage > Wake must show the chosen note even when every note is
            // hidden, and must not pop the others back on screen.
            Note hiddenOther = new Note();
            hiddenOther.PlainText = "stay hidden";
            hiddenOther.X = -4000;
            hiddenOther.Y = -4000;
            hiddenOther.Touch();
            app.Store.Notes.Add(hiddenOther);

            Note sleepingForWake = new Note();
            sleepingForWake.PlainText = "wake from manage";
            sleepingForWake.X = -4000;
            sleepingForWake.Y = -4000;
            sleepingForWake.SleepUntil = DateTime.Now.AddHours(2);
            sleepingForWake.SleepType = "for";
            sleepingForWake.Touch();
            app.Store.Notes.Add(sleepingForWake);

            app.ShowAllNotes();
            app.HideAllNotes();
            app.WakeNotes(new List<Note> { sleepingForWake });
            Check(!sleepingForWake.SleepUntil.HasValue, "waking from the manager ends the sleep");
            Check(app.EnsureForm(sleepingForWake).Visible, "waking from the manager shows the note");
            Check(!app.EnsureForm(hiddenOther).Visible, "waking one note leaves the others hidden");

            // An alarm opens its note; dismissing a repeating alarm schedules
            // the next occurrence, while a one-off alarm is cleared.
            bool sound = app.Settings.SoundingAlarmPlaySound;
            app.Settings.SoundingAlarmPlaySound = false;
            Note ringing = new Note();
            ringing.PlainText = "ring";
            ringing.X = -4000;
            ringing.Y = -4000;
            ringing.AlarmTime = DateTime.Now.AddSeconds(-1);
            ringing.AlarmRepeat = "daily";
            ringing.RecurEnabled = true;
            ringing.Touch();
            app.Store.Notes.Add(ringing);
            app.CheckAlarms();
            Check(app.EnsureForm(ringing).Visible, "an alarm opens its note");
            app.DismissAlarm(ringing);
            Check(ringing.AlarmTime.HasValue && ringing.AlarmTime.Value > DateTime.Now,
                "dismissing a repeating alarm schedules the next one",
                ringing.AlarmTime.HasValue ? ringing.AlarmTime.Value.ToString() : "no alarm");

            Note once = new Note();
            once.PlainText = "once";
            once.X = -4000;
            once.Y = -4000;
            once.AlarmTime = DateTime.Now.AddSeconds(-1);
            once.AlarmRepeat = "none";
            once.RecurEnabled = false;
            once.Touch();
            app.Store.Notes.Add(once);
            app.CheckAlarms();
            app.DismissAlarm(once);
            Check(!once.AlarmTime.HasValue, "dismissing a one-off alarm clears it");

            Note snoozer = new Note();
            snoozer.PlainText = "snooze";
            snoozer.X = -4000;
            snoozer.Y = -4000;
            snoozer.AlarmTime = DateTime.Now.AddSeconds(-1);
            snoozer.AlarmRepeat = "none";
            snoozer.Touch();
            app.Store.Notes.Add(snoozer);
            app.CheckAlarms();
            app.AlarmSnooze(snoozer, 5);
            bool snoozed = snoozer.AlarmTime.HasValue &&
                snoozer.AlarmTime.Value > DateTime.Now.AddMinutes(4) &&
                snoozer.AlarmTime.Value < DateTime.Now.AddMinutes(6);
            Check(snoozed, "snoozing an alarm sets it five minutes ahead",
                snoozer.AlarmTime.HasValue ? snoozer.AlarmTime.Value.ToString() : "no alarm");
            app.Settings.SoundingAlarmPlaySound = sound;

            // A backup or sync saves from a worker thread; that must not throw
            // or corrupt the store.
            Exception saveError = null;
            System.Threading.Thread saver = new System.Threading.Thread(
                (System.Threading.ThreadStart)delegate
                {
                    try { app.SaveNow(); }
                    catch (Exception ex) { saveError = ex; }
                });
            saver.IsBackground = true;
            saver.Start();
            saver.Join(5000);
            Check(saveError == null, "a background save completes without error",
                saveError == null ? "ok" : saveError.Message);
            Check(app.Store.Notes.Count > 0, "notes survive a background save");

            // Manual backup must also leave the window thread free: it returns
            // at once and reports through a callback after the copy is done.
            string made = null;
            DateTime asked = DateTime.Now;
            app.BackupNow(true, delegate(string p) { made = p; });
            TimeSpan returnedIn = DateTime.Now - asked;
            DateTime deadline = DateTime.Now.AddSeconds(10);
            while (made == null && DateTime.Now < deadline)
            {
                Application.DoEvents();
                System.Threading.Thread.Sleep(20);
            }
            Check(made != null && File.Exists(made), "manual backup completes on a worker",
                made == null ? "no backup was reported" : made);
            Check(returnedIn < TimeSpan.FromSeconds(2),
                "manual backup returns before the copy finishes",
                returnedIn.TotalMilliseconds.ToString("0") + " ms");

            // Cloud sync runs off the UI thread too, so a folder or server
            // that has gone away cannot freeze the window for its timeout.
            string syncDir = Path.Combine(Path.GetDirectoryName(AppPaths.DataFile), "sync-target");
            app.Settings.SyncMode = "folder";
            app.Settings.SyncFolder = syncDir;
            SyncResult syncResult = null;
            DateTime syncAsked = DateTime.Now;
            app.SyncNowAsync(delegate(SyncResult r) { syncResult = r; });
            TimeSpan syncReturnedIn = DateTime.Now - syncAsked;
            DateTime syncDeadline = DateTime.Now.AddSeconds(15);
            while (syncResult == null && DateTime.Now < syncDeadline)
            {
                Application.DoEvents();
                System.Threading.Thread.Sleep(20);
            }
            Check(syncResult != null && syncResult.Ok, "cloud sync completes on a worker",
                syncResult == null ? "no result" : syncResult.Message);
            Check(File.Exists(Path.Combine(syncDir, CloudSync.RemoteFileName)),
                "cloud sync writes the remote copy");
            Check(syncReturnedIn < TimeSpan.FromSeconds(2),
                "cloud sync returns before it finishes",
                syncReturnedIn.TotalMilliseconds.ToString("0") + " ms");
            app.Settings.SyncMode = "off";
            app.Settings.SyncFolder = "";

            // Printing: Ctrl+P is handled by the note form, and the command is
            // also discoverable in the note menu.
            NoteForm printable = app.EnsureForm(snoozer);
            Check(NoteForm.IsPrintShortcut(Keys.Control | Keys.P),
                "Ctrl+P is the print shortcut");
            Check(!NoteForm.IsPrintShortcut(Keys.P),
                "a plain P is not the print shortcut");
            Check(printable.PrintMenuItem != null &&
                printable.PrintMenuItem.Text == "Print..." &&
                printable.PrintMenuItem.ShortcutKeyDisplayString == "Ctrl+P",
                "the note menu offers Print... with Ctrl+P");
        }

        private static void TestSleep(StickyApp app)
        {
            Step("test sleep");
            DateTime now = DateTime.Now;

            Note note = new Note();
            SleepForm form = new SleepForm(note, app.Settings);
            try
            {
                Prepare(form);
                form.Show();
                Application.DoEvents();

                RadioButton forPeriod = FindRadio(form, "Sleep for");
                Check(forPeriod != null, "sleep dialog offers a custom period");
                if (forPeriod == null) return;
                forPeriod.Checked = true;

                NumericUpDown amount = FindNumber(form);
                ComboBox unit = FindUnit(form, "hours");
                Check(amount != null && unit != null, "sleep dialog has an amount and a unit");
                if (amount == null || unit == null) return;
                amount.Value = 5;
                unit.SelectedIndex = IndexOfUnit(unit, "hours");

                string sleepError;
                bool accepted = form.TryAccept(out sleepError);
                if (!accepted) log.AppendLine("INFO  sleep period not accepted: " + sleepError);
                Check(accepted && note.SleepType == "for", "sleeping for a period stores the type",
                    accepted ? "stored '" + note.SleepType + "'" : sleepError);
                Check(note.SleepHours == 5 && note.SleepMinutes == 0,
                    "five hours is stored as five hours",
                    note.SleepHours + "h " + note.SleepMinutes + "m");
                bool near = note.SleepUntil.HasValue &&
                    Math.Abs((note.SleepUntil.Value - now.AddHours(5)).TotalMinutes) < 2;
                Check(near, "five hours from now is the wake time",
                    note.SleepUntil.HasValue ? note.SleepUntil.Value.ToString() : "no wake time");
            }
            finally
            {
                form.Hide();
                form.Dispose();
            }

            // A huge sleep must be refused, not throw an overflow.
            DateTime when;
            string error;
            bool ok = SleepForm.TryWakeTime(now, 9999, 5, out when, out error);
            Check(!ok && !string.IsNullOrEmpty(error), "9999 years is refused with a message");
            ok = SleepForm.TryWakeTime(now, 90, 0, out when, out error);
            Check(ok && Math.Abs((when - now.AddMinutes(90)).TotalMinutes) < 1,
                "90 minutes is exactly 90 minutes");

            // "Sleep until" keeps the chosen date and time.
            Note untilNote = new Note();
            form = new SleepForm(untilNote, app.Settings);
            try
            {
                Prepare(form);
                form.Show();
                Application.DoEvents();
                RadioButton until = FindRadio(form, "Sleep until");
                if (until != null && until.Enabled)
                {
                    until.Checked = true;
                    DateTimePicker picker = FindTimePicker(form);
                    Check(picker != null, "sleep dialog has a date and time picker");
                    if (picker != null)
                    {
                        DateTime wanted = now.AddHours(3).AddMinutes(7);
                        picker.Value = wanted;
                        string untilError;
                        bool accepted = form.TryAccept(out untilError);
                        if (!accepted) log.AppendLine("INFO  sleep until not accepted: " + untilError);
                        bool closeEnough = untilNote.SleepUntil.HasValue &&
                            Math.Abs((untilNote.SleepUntil.Value - wanted).TotalMinutes) < 2;
                        Check(accepted && untilNote.SleepType == "until" && closeEnough,
                            "sleep until a date keeps the chosen time",
                            accepted
                                ? (untilNote.SleepUntil.HasValue ? untilNote.SleepUntil.Value.ToString() : "none")
                                : untilError);
                    }
                }
            }
            finally
            {
                form.Hide();
                form.Dispose();
            }

            // "Sleep until the alarm sounds" is enabled only with a future
            // alarm, and sleeps exactly until that alarm.
            Note alarmNote = new Note();
            alarmNote.AlarmTime = now.AddHours(2).AddMinutes(3);
            alarmNote.SleepType = "alarm";
            form = new SleepForm(alarmNote, app.Settings);
            try
            {
                Prepare(form);
                form.Show();
                Application.DoEvents();
                RadioButton untilAlarm = FindRadio(form, "Sleep until the alarm sounds");
                Check(untilAlarm != null && untilAlarm.Enabled,
                    "sleep until the alarm sounds is offered when an alarm is set");
                if (untilAlarm != null && untilAlarm.Enabled)
                {
                    untilAlarm.Checked = true;
                    string alarmError;
                    bool accepted = form.TryAccept(out alarmError);
                    Check(accepted && alarmNote.SleepType == "alarm" &&
                        alarmNote.SleepUntil == alarmNote.AlarmTime,
                        "sleeping until the alarm uses the alarm time",
                        accepted ? "wake " + alarmNote.SleepUntil : alarmError);
                }
            }
            finally
            {
                form.Hide();
                form.Dispose();
            }
        }

        private static void PressAccept(Form form)
        {
            Button button = form.AcceptButton as Button;
            if (button != null) button.PerformClick();
            Application.DoEvents();
        }

        private static RadioButton FindRadio(Control parent, string text)
        {
            foreach (Control c in parent.Controls)
            {
                RadioButton r = c as RadioButton;
                if (r != null && r.Text != null && r.Text.StartsWith(text, StringComparison.OrdinalIgnoreCase))
                    return r;
                RadioButton found = FindRadio(c, text);
                if (found != null) return found;
            }
            return null;
        }

        private static CheckBox FindCheck(Control parent, string text)
        {
            foreach (Control c in parent.Controls)
            {
                CheckBox b = c as CheckBox;
                if (b != null && b.Text != null && b.Text.StartsWith(text, StringComparison.OrdinalIgnoreCase))
                    return b;
                CheckBox found = FindCheck(c, text);
                if (found != null) return found;
            }
            return null;
        }

        private static NumericUpDown FindNumber(Control parent)
        {
            foreach (Control c in parent.Controls)
            {
                NumericUpDown n = c as NumericUpDown;
                if (n != null) return n;
                NumericUpDown found = FindNumber(c);
                if (found != null) return found;
            }
            return null;
        }

        private static ComboBox FindUnit(Control parent, string item)
        {
            foreach (Control c in parent.Controls)
            {
                ComboBox b = c as ComboBox;
                if (b != null && b.Items.Contains(item)) return b;
                ComboBox found = FindUnit(c, item);
                if (found != null) return found;
            }
            return null;
        }

        private static int IndexOfUnit(ComboBox combo, string item)
        {
            for (int i = 0; i < combo.Items.Count; i++)
                if (string.Equals((string)combo.Items[i], item, StringComparison.OrdinalIgnoreCase)) return i;
            return 0;
        }

        private static DateTimePicker FindTimePicker(Control parent)
        {
            foreach (Control c in parent.Controls)
            {
                DateTimePicker p = c as DateTimePicker;
                if (p != null && p.Format == DateTimePickerFormat.Custom &&
                    p.CustomFormat != null && p.CustomFormat.IndexOf("yyyy") >= 0)
                    return p;
                DateTimePicker found = FindTimePicker(c);
                if (found != null) return found;
            }
            return null;
        }
    }
}
