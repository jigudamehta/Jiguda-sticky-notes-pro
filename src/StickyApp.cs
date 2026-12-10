using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace StickiesClone
{
    public class StickyApp : ApplicationContext
    {
        public NoteStore Store;
        public AppSettings Settings;
        public BackupService Backups;
        public CloudSync Cloud;

        public bool SuppressClose = false;
        public bool IsShuttingDown = false;
        public bool AllHidden = false;

        private Dictionary<string, NoteForm> forms = new Dictionary<string, NoteForm>();
        private List<AlarmPopup> popups = new List<AlarmPopup>();
        private HashSet<string> firing = new HashSet<string>();
        private Timer saveTimer;
        private Timer tickTimer;
        private DateTime nextBackup;
        private DateTime nextSync;
        private ManageForm manage;
        private SettingsForm settingsForm;
        private RestoreForm restoreForm;
        private BackupSyncForm syncForm;
        private GuideForm guideForm;
        private TrayController tray;
        private HotkeyWindow hotkey;
        private bool restoring = false;
        private bool syncing = false;
        private Control marshal = new Control();
        private readonly object saveGate = new object();
        private int backupRunning = 0;

        public StickyApp()
            : this(false)
        {
        }

        public StickyApp(bool smoke)
        {
            Settings = AppSettings.Load(AppPaths.SettingsFile);
            Store = NoteStore.Load(AppPaths.DataFile);
            ApplyDefaultTopMost();
            Sounds.EnsureInstalled();

            Backups = new BackupService(Settings);
            Backups.EnsureSaved = delegate { SaveOnUiThread(); };

            Cloud = new CloudSync(Settings, Backups);
            Cloud.EnsureSaved = delegate { SaveOnUiThread(); };
            Cloud.AfterLocalChange = OnSyncStoreChanged;
            IntPtr unused = marshal.Handle; // created on the UI thread for marshalling

            saveTimer = new Timer();
            saveTimer.Interval = 800;
            saveTimer.Tick += delegate { saveTimer.Stop(); SaveNow(); };

            tickTimer = new Timer();
            tickTimer.Interval = 10000;
            tickTimer.Tick += delegate { OnTick(); };

            tray = new TrayController(this);
            hotkey = new HotkeyWindow();
            hotkey.HotkeyNew += delegate { NewNote(); };
            hotkey.HotkeyManage += delegate { ShowManage(); };
            hotkey.HotkeyToggle += delegate { ToggleAllNotes(); };
            hotkey.HotkeyBackup += delegate { BackupNow(true, null); };
            hotkey.HotkeySync += delegate { SyncNowAsync(null); };
            hotkey.HotkeyGuide += delegate { ShowGuide(null); };
            hotkey.Register(Settings);
            UpdateTaskbarButton();

            nextBackup = DateTime.Now.AddMinutes(Math.Max(1, Settings.BackupIntervalMinutes));

            if (Settings.FirstRun)
            {
                Settings.FirstRun = false;
                SeedWelcomeNote();
                SaveNow();
                Backups.CreateBackup(true);

                if (!smoke && File.Exists(LegacyImport.DefaultDatabasePath))
                {
                    DialogResult answer = MessageBox.Show(
                        "Notes from Stickies 10.x were found on this PC.\n\n" +
                        "Import them into " + Brand.Name + " now?\n" +
                        "Your current notes are kept, and a backup is taken first.",
                        "Import from Stickies", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                    if (answer == DialogResult.Yes) ImportLegacy(LegacyImport.DefaultDatabasePath);
                }
            }

            if (Settings.StartHidden) { AllHidden = true; HideAllNotes(); }
            else ShowAllNotes();

            tickTimer.Start();

            if (!Settings.TrayTipShown)
            {
                Settings.TrayTipShown = true;
                tray.Balloon(Brand.Name, "Ctrl+Alt+N for a new note. Right-click the tray icon for backup, sync and the guide.");
                SaveNow();
            }

            nextSync = DateTime.Now.AddMinutes(Settings.SyncIntervalMinutes > 0
                ? Settings.SyncIntervalMinutes : 15);

            if (Settings.SyncOnStart && SyncConfigured)
            {
                // Give the notes time to appear before the first network call.
                Timer startSync = new Timer();
                startSync.Interval = 2500;
                startSync.Tick += delegate
                {
                    startSync.Stop();
                    startSync.Dispose();
                    SyncInBackground();
                };
                startSync.Start();
            }

            string openFile = Environment.GetEnvironmentVariable("JIGUDAS_STICKIES_OPEN_FILE");
            if (!string.IsNullOrEmpty(openFile) && File.Exists(openFile))
            {
                Environment.SetEnvironmentVariable("JIGUDAS_STICKIES_OPEN_FILE", null);
                OpenNoteFile(openFile);
            }

            if (smoke)
            {
                Timer t = new Timer();
                t.Interval = 3000;
                t.Tick += delegate
                {
                    t.Stop();
                    t.Dispose();
                    // Use the real exit path so --smoke checks teardown too.
                    Shutdown(true);
                };
                t.Start();
            }
        }

        private void SeedWelcomeNote()
        {
            Note n = new Note();
            int offset = 0;
            n.X = Screen.PrimaryScreen.WorkingArea.Left + 140 + offset;
            n.Y = Screen.PrimaryScreen.WorkingArea.Top + 120 + offset;
            n.Width = 360;
            n.Height = 300;
            n.UnrolledHeight = 300;

            string text =
                "Welcome to " + Brand.Name + "\r\n\r\n" +
                "- Drag the title bar to move a note; drag its edges to resize.\r\n" +
                "- Double-click the title bar to roll the note up or down.\r\n" +
                "- Right-click the title bar (or the text) for the full note menu.\r\n" +
                "- Select text and use B / I / U / S / bullet on the toolbar, or the Format menu.\r\n" +
                "- Paste an image (Ctrl+V), then drag, resize by its corner, rotate or remove it.\r\n" +
                "- Note menu > Sleep: 1, 2, 3 ... 90, then minutes / hours / days /\r\n" +
                "  weeks / months / years, plus Until tomorrow, Recurring and Custom.\r\n" +
                "- Note menu > Alarm: nine built-in sounds, Dong by default.\r\n" +
                "- Ctrl+Alt+N new note, Ctrl+Alt+M manage, Ctrl+Alt+H show/hide, " +
                "Ctrl+Alt+B backup, Ctrl+Alt+S sync, Ctrl+Alt+G guide.\r\n\r\n" +
                "Notes are saved automatically. Tray menu > Backup & sync... has local backups, " +
                "cloud sync and Import from Stickies, plus the Quick guide.\r\n";

            n.PlainText = text;
            n.Rtf = PlainToRtf(text);
            Store.Notes.Add(n);
        }

        public static string PlainToRtf(string text)
        {
            using (RichTextBox rt = new RichTextBox())
            {
                rt.Text = text;
                return rt.Rtf;
            }
        }

        private void OnTick()
        {
            CheckWake();
            CheckAlarms();
            CheckAutoBackup();
            CheckAutoSync();
            if (Settings.ShowOnAllDesktops) KeepNotesOnCurrentDesktop();
        }

        private void KeepNotesOnCurrentDesktop()
        {
            // Hands the visible windows to a helper thread; the shell COM call
            // never runs on the UI thread, so a busy Explorer cannot freeze
            // the notes (or the close button) along with it.
            VirtualDesktops.Request(forms.Values);
        }

        /// <summary>
        /// Wakes notes whose sleep has ended and applies what the user asked for:
        /// alarm, sound and always-on-top, as in Stickies' Sleep dialog.
        /// </summary>
        internal void CheckWake()
        {
            DateTime now = DateTime.Now;
            bool changed = false;
            for (int i = 0; i < Store.Notes.Count; i++)
            {
                Note n = Store.Notes[i];
                if (!n.IsSleepDue(now)) continue;
                WakeNote(n, true);
                changed = true;
            }
            if (changed)
            {
                SaveNow();
                RefreshManage();
            }
        }

        private void PlayWakeSound()
        {
            try
            {
                if (!Sounds.Play(Settings.WakeSound, false))
                    System.Media.SystemSounds.Exclamation.Play();
            }
            catch { }
        }

        /// <summary>
        /// Clears the sleep state and applies the "on wake" options. announce
        /// plays the wake sound / alarm burst; it is off when the user opens a
        /// sleeping note by hand, or when the alarm itself is already sounding.
        /// </summary>
        private void WakeNote(Note n, bool announce)
        {
            if (n == null || !n.SleepUntil.HasValue) return;

            bool sound = announce && !n.Closed && n.SleepSoundOnWake;
            bool trigger = announce && !n.Closed && n.SleepTriggerAlarm;

            n.WakeUp();
            ApplyWakeTopMost(n);

            if (sound) PlayWakeSound();
            if (trigger) PlayAlarmBurst(n);

            if (n.Closed || AllHidden) return;
            NoteForm f = EnsureForm(n);
            f.RefreshFromNote();
            if (!f.Visible) f.Show();
            f.Activate();
        }

        /// <summary>"On Top" from Settings &gt; Alerts: copy, on or off.</summary>
        private void ApplyWakeTopMost(Note n)
        {
            string mode = Settings.OnTopOnWakeMode;
            if (n.SleepTopOnWake || mode == "on") n.TopMost = true;
            else if (mode == "off") n.TopMost = false;
        }

        private void PlayAlarmBurst(Note n)
        {
            if (Settings.SoundingAlarmPlaySound)
            {
                try { Sounds.Play(Settings.SoundingAlarmSound, false); }
                catch { }
            }
            NoteForm f;
            if (forms.TryGetValue(n.Id, out f) && !f.IsDisposed) f.StartAlarmEffects();
        }

        internal void CheckAlarms()
        {
            DateTime now = DateTime.Now;
            bool woke = false;
            for (int i = 0; i < Store.Notes.Count; i++)
            {
                Note n = Store.Notes[i];
                if (n.Closed) continue;
                if (!n.AlarmTime.HasValue) continue;
                if (n.AlarmTime.Value > now) continue;

                // An alarm wakes a sleeping note immediately.
                if (n.IsSleeping) { WakeNote(n, false); woke = true; }

                if (firing.Contains(n.Id)) continue;
                firing.Add(n.Id);
                ShowAlarm(n);
            }
            if (woke)
            {
                SaveNow();
                RefreshManage();
            }
        }

        private void CheckAutoBackup()
        {
            int minutes = Settings.BackupIntervalMinutes;
            if (minutes <= 0) return;
            if (DateTime.Now < nextBackup) return;
            nextBackup = DateTime.Now.AddMinutes(minutes);
            if (System.Threading.Interlocked.CompareExchange(ref backupRunning, 1, 0) != 0) return;

            // Save here, on the UI thread, so the copy has a settled notes.xml.
            // The copy itself may go to a cloud folder that has gone away, so
            // it runs on a worker: the notes never stop responding for it.
            SaveNow();
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                try { Backups.CreateBackup(false, null, false); }
                catch (Exception ex) { Log.Write("Auto backup failed: " + ex.Message); }
                finally { System.Threading.Interlocked.Exchange(ref backupRunning, 0); }
            });
        }

        private void CheckAutoSync()
        {
            if (!SyncConfigured) return;
            int minutes = Settings.SyncIntervalMinutes;
            if (minutes <= 0) return;
            if (DateTime.Now < nextSync) return;
            nextSync = DateTime.Now.AddMinutes(minutes);
            if (!syncing) SyncInBackground();
        }

        // --- cloud sync ----------------------------------------------------

        public bool SyncConfigured
        {
            get { return Cloud != null && Cloud.IsConfigured; }
        }

        /// <summary>Called by CloudSync after a merge changed notes.xml.</summary>
        private void OnSyncStoreChanged()
        {
            if (marshal.InvokeRequired)
            {
                marshal.BeginInvoke((MethodInvoker)OnSyncStoreChanged);
                return;
            }
            ReloadStore();
        }

        /// <summary>Reloads the store from disk and rebuilds every note window.</summary>
        public void ReloadStore()
        {
            ReloadAll();
        }

        public SyncResult SyncNow()
        {
            if (!SyncConfigured) return SyncResult.Fail("Cloud sync is not set up.");
            Cursor.Current = Cursors.WaitCursor;
            try { return Cloud.SyncNow(); }
            finally { Cursor.Current = Cursors.Default; SaveNow(); RefreshManage(); }
        }

        public SyncResult SyncTest()
        {
            if (Cloud == null) return SyncResult.Fail("Cloud sync is not available.");
            return Cloud.Test();
        }

        public SyncResult SyncUpload()
        {
            if (!SyncConfigured) return SyncResult.Fail("Cloud sync is not set up.");
            Cursor.Current = Cursors.WaitCursor;
            try { return Cloud.Push(); }
            finally { Cursor.Current = Cursors.Default; SaveNow(); }
        }

        public SyncResult SyncDownload()
        {
            if (!SyncConfigured) return SyncResult.Fail("Cloud sync is not set up.");
            Cursor.Current = Cursors.WaitCursor;
            try { return Cloud.Pull(); }
            finally { Cursor.Current = Cursors.Default; SaveNow(); }
        }

        /// <summary>
        /// Runs a cloud operation on a worker thread, then reports on the UI
        /// thread. A folder or server that has gone away can no longer freeze
        /// the window for the length of its network timeout.
        /// </summary>
        private void RunCloudAsync(Func<SyncResult> work, Action<SyncResult> done)
        {
            if (syncing)
            {
                Balloon("Cloud sync", "A sync is already running.");
                if (done != null) done(null);
                return;
            }
            syncing = true;
            Cursor.Current = Cursors.WaitCursor;
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                SyncResult r = null;
                try { r = work(); }
                catch (Exception ex) { r = SyncResult.Fail(ex.Message); }
                try
                {
                    marshal.BeginInvoke((MethodInvoker)delegate
                    {
                        syncing = false;
                        Cursor.Current = Cursors.Default;
                        SaveNow();
                        RefreshManage();
                        if (done != null) done(r);
                        else if (r != null) Balloon(r.Ok ? "Notes synced" : "Sync failed", r.Message);
                    });
                }
                catch { syncing = false; }
            });
        }

        public void SyncNowAsync(Action<SyncResult> done)
        {
            if (!SyncConfigured)
            {
                SyncResult fail = SyncResult.Fail("Cloud sync is not set up.");
                if (done != null) done(fail); else Balloon("Sync failed", fail.Message);
                return;
            }
            RunCloudAsync(delegate { return Cloud.SyncNow(); }, done);
        }

        public void SyncUploadAsync(Action<SyncResult> done)
        {
            if (!SyncConfigured)
            {
                SyncResult fail = SyncResult.Fail("Cloud sync is not set up.");
                if (done != null) done(fail); else Balloon("Sync failed", fail.Message);
                return;
            }
            RunCloudAsync(delegate { return Cloud.Push(); }, done);
        }

        public void SyncDownloadAsync(Action<SyncResult> done)
        {
            if (!SyncConfigured)
            {
                SyncResult fail = SyncResult.Fail("Cloud sync is not set up.");
                if (done != null) done(fail); else Balloon("Sync failed", fail.Message);
                return;
            }
            RunCloudAsync(delegate { return Cloud.Pull(); }, done);
        }

        public void SyncTestAsync(Action<SyncResult> done)
        {
            if (Cloud == null)
            {
                SyncResult fail = SyncResult.Fail("Cloud sync is not available.");
                if (done != null) done(fail); else Balloon("Sync failed", fail.Message);
                return;
            }
            RunCloudAsync(delegate { return Cloud.Test(); }, done);
        }

        /// <summary>Runs a sync off the UI thread, then reports through a balloon.</summary>
        private void SyncInBackground()
        {
            SyncNowAsync(null);
        }

        public void ShowBackupSync(IWin32Window owner)
        {
            if (syncForm != null && !syncForm.IsDisposed)
            {
                syncForm.Activate();
                return;
            }
            syncForm = new BackupSyncForm(this);
            LowerNotes();
            try
            {
                syncForm.ShowDialog(RootWindow);
            }
            finally
            {
                syncForm.Dispose();
                syncForm = null;
                RestoreNotes();
            }
            RefreshManage();
        }

        public void ShowGuide(IWin32Window owner)
        {
            if (guideForm != null && !guideForm.IsDisposed)
            {
                guideForm.Activate();
                return;
            }
            guideForm = new GuideForm(this);
            LowerNotes();
            try
            {
                guideForm.ShowDialog(RootWindow);
            }
            finally
            {
                guideForm.Dispose();
                guideForm = null;
                RestoreNotes();
            }
        }

        public void OnSyncSettingsChanged()
        {
            SaveNow();
            nextSync = Settings.SyncIntervalMinutes > 0
                ? DateTime.Now.AddMinutes(Settings.SyncIntervalMinutes)
                : DateTime.Now.AddMinutes(15);
            RefreshManage();
        }

        private void ShowAlarm(Note n)
        {
            // The note itself is the alarm: bring it to the front and play
            // its sound, instead of opening a separate reminder window.
            if (Settings.SoundingAlarmPlaySound) Sounds.Play(Settings.SoundingAlarmSound, Settings.AlarmLoop);
            ShowNote(n);
            NoteForm form;
            if (forms.TryGetValue(n.Id, out form) && !form.IsDisposed) form.StartAlarmEffects();
            Balloon("Alarm - " + n.DisplayTitle, "The note is open. Use its menu to dismiss or snooze.");

            Timer clear = new Timer();
            clear.Interval = 60000;
            clear.Tick += delegate
            {
                clear.Stop();
                clear.Dispose();
                firing.Remove(n.Id);
            };
            clear.Start();
        }

        public void DismissAlarm(Note n)
        {
            if (n == null) return;
            StopAlarmFor(n);
            AlarmDismiss(n);
            firing.Remove(n.Id);
            ShowManageRefresh();
        }

        /// <summary>Stops the sound and jiggle for one note, if it is ringing.</summary>
        private void StopAlarmFor(Note n)
        {
            if (n == null) return;
            NoteForm form;
            if (forms.TryGetValue(n.Id, out form) && !form.IsDisposed) form.StopAlarmEffects();
            if (firing.Remove(n.Id)) Sounds.Stop();
        }

        private void ShowManageRefresh()
        {
            RefreshManage();
        }

        public void AlarmSnooze(Note n, int minutes)
        {
            if (restoring || n == null) return;
            StopAlarmFor(n);
            n.AlarmTime = DateTime.Now.AddMinutes(minutes);
            n.Touch();
            SaveNow();
            RefreshManage();
        }

        /// <summary>True when the note's alarm time has arrived and is waiting to be dealt with.</summary>
        public bool IsAlarmDue(Note n)
        {
            return n != null && !n.Closed && n.AlarmTime.HasValue && n.AlarmTime.Value <= DateTime.Now;
        }

        public void AlarmDismiss(Note n)
        {
            if (restoring) return;
            if (n.AlarmRepeat != null && n.AlarmRepeat != "none")
            {
                DateTime? next = n.NextAlarm(DateTime.Now);
                n.AlarmTime = next;
            }
            else
            {
                n.AlarmTime = null;
            }
            n.Touch();
            SaveNow();
            RefreshManage();
        }

        public NoteForm EnsureForm(Note n)
        {
            NoteForm f;
            if (forms.TryGetValue(n.Id, out f) && !f.IsDisposed) return f;

            f = new NoteForm(this, n);
            NoteForm captured = f;
            f.FormClosed += delegate
            {
                NoteForm current;
                if (forms.TryGetValue(n.Id, out current) && current == captured) forms.Remove(n.Id);
            };
            forms[n.Id] = f;
            return f;
        }

        public void NewNote()
        {
            Note n = new Note();
            n.Colour = Settings.DefaultColour;
            n.Created = DateTime.Now;
            n.Touch();

            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            int step = Store.Notes.Count % 10;
            n.X = wa.Left + 140 + step * 26;
            n.Y = wa.Top + 140 + step * 26;
            if (n.X > wa.Right - 320) n.X = wa.Left + 140;
            if (n.Y > wa.Bottom - 280) n.Y = wa.Top + 140;
            n.Width = Math.Max(180, Settings.DefaultNoteWidth);
            n.Height = Math.Max(120, Settings.DefaultNoteHeight);
            n.UnrolledHeight = n.Height;

            Store.Notes.Add(n);
            SaveNow();

            NoteForm f = EnsureForm(n);
            f.Show();
            f.Activate();
            f.FocusEditor();
            RefreshManage();
        }

        public void DuplicateNote(Note source)
        {
            Note n = Store.Duplicate(source);
            SaveNow();

            NoteForm f = EnsureForm(n);
            f.Show();
            f.Activate();
            RefreshManage();
        }

        /// <summary>Asks before deleting a single note.</summary>
        public void DeleteNote(Note n)
        {
            if (n == null) return;
            if (Ask(null, "Delete this note?\n\nIt is removed for good and is not kept in the Closed list.",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            List<Note> one = new List<Note>();
            one.Add(n);
            RemoveNotes(one);
        }

        /// <summary>
        /// Shows a message box that cannot hide behind an always-on-top note.
        /// While the dialog is open the notes are lowered, then put back.
        /// </summary>
        public DialogResult Ask(IWin32Window owner, string text, MessageBoxButtons buttons, MessageBoxIcon icon)
        {
            Control ownerControl = owner as Control;
            if (ownerControl != null && ownerControl.IsDisposed) owner = null;
            bool lowered = dialogDepth == 0;
            if (lowered) LowerNotes();
            try
            {
                if (owner != null) return MessageBox.Show(owner, text, Brand.Name, buttons, icon);
                return MessageBox.Show(text, Brand.Name, buttons, icon);
            }
            finally
            {
                if (lowered) RestoreNotes();
            }
        }

        /// <summary>Deletes notes without asking (caller confirms).</summary>
        public void RemoveNotes(List<Note> notes)
        {
            for (int i = 0; i < notes.Count; i++)
            {
                Note n = notes[i];
                StopAlarmFor(n);
                Store.RemoveNote(n);
                NoteForm f;
                if (forms.TryGetValue(n.Id, out f))
                {
                    forms.Remove(n.Id);
                    SuppressClose = true;
                    f.CloseForReal();
                    f.Dispose();
                    SuppressClose = false;
                }
            }
            SaveNow();
            RefreshManage();
        }

        /// <summary>Closes a note's window without deleting the note.</summary>
        private void CloseFormFor(Note n)
        {
            NoteForm f;
            if (!forms.TryGetValue(n.Id, out f)) return;
            if (f.IsDisposed) { forms.Remove(n.Id); return; }
            forms.Remove(n.Id);
            SuppressClose = true;
            f.CloseForReal();
            f.Dispose();
            SuppressClose = false;
        }

        /// <summary>
        /// Closes a note from its window (X, Alt+F4): the note is filed under
        /// Closed instead of being deleted, after asking when the setting says so.
        /// </summary>
        public void RequestCloseNote(Note n, IWin32Window owner)
        {
            if (n == null || n.Closed || IsShuttingDown) return;
            if (Settings.ConfirmNoteClosure)
            {
                DialogResult answer = Ask(owner,
                    "Close this note?\n\nIt is kept in Manage notes > Closed and can be restored later.",
                    MessageBoxButtons.OKCancel, MessageBoxIcon.Question);
                if (answer != DialogResult.OK) return;
            }
            CloseNote(n);
        }

        /// <summary>Moves a note to the Closed section (reversible).</summary>
        public void CloseNote(Note n)
        {
            if (n == null || n.Closed) return;
            // Closing a ringing note silences it and moves a repeating alarm on
            // to its next occurrence, so it cannot keep sounding from Closed.
            if (firing.Contains(n.Id))
            {
                StopAlarmFor(n);
                AlarmDismiss(n);
            }
            n.MarkClosed(DateTime.Now);
            CloseFormFor(n);
            PruneClosedNotes();
            SaveNow();
            RefreshManage();
        }

        /// <summary>Keeps the Closed list within the limit from Settings &gt; App.</summary>
        private void PruneClosedNotes()
        {
            int removed = PruneClosed(Store, Settings.ClosedNotesToKeep);
            if (removed > 0) Log.Write("Closed-note limit: pruned " + removed + " old closed note(s)");
        }

        /// <summary>
        /// Drops the oldest closed notes once the list is over the limit.
        /// 0 or less means "keep them all". Exposed for the self-test.
        /// </summary>
        public static int PruneClosed(NoteStore store, int keep)
        {
            if (store == null || keep <= 0) return 0;

            List<Note> closed = new List<Note>();
            for (int i = 0; i < store.Notes.Count; i++)
            {
                Note n = store.Notes[i];
                if (n != null && n.Closed) closed.Add(n);
            }
            if (closed.Count <= keep) return 0;

            closed.Sort(delegate (Note a, Note b) { return b.ClosedAt.CompareTo(a.ClosedAt); });
            int removed = 0;
            for (int i = keep; i < closed.Count; i++)
            {
                store.RemoveNote(closed[i]);
                removed++;
            }
            return removed;
        }

        public void CloseNotes(List<Note> notes)
        {
            for (int i = 0; i < notes.Count; i++) CloseNote(notes[i]);
        }

        /// <summary>Gives every selected note the same alarm/recurrence choices.</summary>
        public void CopyRecurrence(Note from, Note to)
        {
            if (from == null || to == null || from == to) return;
            to.RecurEnabled = from.RecurEnabled;
            to.AlarmRepeat = from.AlarmRepeat;
            to.AlarmTime = from.AlarmTime;
            to.RecurEnd = from.RecurEnd;
            to.RecurDays = from.RecurDays;
            to.RecurMonthDay = from.RecurMonthDay;
            to.RecurNth = from.RecurNth;
            to.RecurWeekday = from.RecurWeekday;
            to.RecurYearMonth = from.RecurYearMonth;
            to.RecurEvery = from.RecurEvery;
            to.RecurEveryUnit = from.RecurEveryUnit;
            to.SleepSoundOnWake = from.SleepSoundOnWake;
            to.SleepTriggerAlarm = from.SleepTriggerAlarm;
            to.SleepTopOnWake = from.SleepTopOnWake;
            to.Touch();
        }

        /// <summary>
        /// Ends the sleep of the chosen notes and puts them back on the desktop
        /// (Manage > Wake). Only those notes appear, even when every note was
        /// hidden or the app started hidden.
        /// </summary>
        public void WakeNotes(List<Note> notes)
        {
            if (notes == null) return;
            bool changed = false;
            for (int i = 0; i < notes.Count; i++)
            {
                Note n = notes[i];
                if (n == null || !n.IsSleeping || n.Closed) continue;
                if (AllHidden) AllHidden = false;
                WakeNote(n, false);
                changed = true;
            }
            if (changed)
            {
                SaveNow();
                RefreshManage();
            }
        }

        /// <summary>Brings a closed note back to the desktop.</summary>
        public void RestoreNote(Note n)
        {
            if (n == null) return;
            n.Closed = false;
            n.ClosedAt = DateTime.MinValue;
            n.Touch();
            SaveNow();
            if (!n.IsSleeping && !AllHidden)
            {
                NoteForm f = EnsureForm(n);
                if (!f.Visible) f.Show();
                f.Activate();
            }
            RefreshManage();
        }

        public void ShowNote(Note n)
        {
            if (n == null) return;
            if (n.Closed) RestoreNote(n);
            WakeNote(n, false);
            if (AllHidden) AllHidden = false;
            NoteForm f = EnsureForm(n);
            if (!f.Visible) f.Show();
            f.Activate();
            f.FocusEditor();
            RefreshManage();
        }

        public void ShowAllNotes()
        {
            AllHidden = false;
            for (int i = 0; i < Store.Notes.Count; i++)
            {
                Note n = Store.Notes[i];
                if (n.IsSleeping || n.Closed) continue;
                NoteForm f = EnsureForm(n);
                if (!f.Visible) f.Show();
                if (dialogDepth > 0) f.TopMost = false;
            }
        }

        /// <summary>True while a modal dialog is open.</summary>
        public bool DialogOpen
        {
            get { return dialogDepth > 0; }
        }

        public void HideAllNotes()
        {
            AllHidden = true;
            foreach (NoteForm f in new List<NoteForm>(forms.Values))
            {
                if (f.Visible) f.Hide();
            }
        }

        /// <summary>Ctrl+Alt+H: notes away, then back.</summary>
        public void ToggleAllNotes()
        {
            if (AllHidden) ShowAllNotes();
            else HideAllNotes();
        }

        /// <summary>
        /// Notes made by older builds have no explicit topmost choice; they
        /// follow the current default (on) until the user toggles it once.
        /// </summary>
        private void ApplyDefaultTopMost()
        {
            for (int i = 0; i < Store.Notes.Count; i++)
            {
                Note n = Store.Notes[i];
                if (n == null || n.TopMostSet) continue;
                n.TopMost = Settings.DefaultTopMost;
            }
        }

        public void ApplySleepState()
        {
            for (int i = 0; i < Store.Notes.Count; i++)
            {
                Note n = Store.Notes[i];
                NoteForm f;
                bool exists = forms.TryGetValue(n.Id, out f);
                if (n.Closed)
                {
                    if (exists) CloseFormFor(n);
                    continue;
                }
                if (n.IsSleeping)
                {
                    if (exists && f.Visible) f.Hide();
                }
                else if (!AllHidden)
                {
                    f = EnsureForm(n);
                    if (!f.Visible) f.Show();
                }
            }
        }

        public void ShowManage()
        {
            if (manage != null && !manage.IsDisposed)
            {
                manage.RefreshList();
                manage.Activate();
                return;
            }
            manage = new ManageForm(this);
            manage.Show();
            manage.Activate();
        }

        public void ManageClosed(ManageForm form)
        {
            if (manage == form) manage = null;
        }

        public void RefreshManage()
        {
            if (manage != null && !manage.IsDisposed && manage.Visible) manage.RefreshList();
        }

        // --- dialog plumbing -----------------------------------------------

        private Form rootWindow;
        private int dialogDepth;

        /// <summary>
        /// An invisible, never-disposed window that owns every dialog. Notes come
        /// and go (import, restore, deleting one from Manage), and a modal dialog
        /// owned by a note would be torn down together with it.
        /// </summary>
        /// <summary>Shows a single taskbar button for the app when requested.</summary>
        private void UpdateTaskbarButton()
        {
            try
            {
                if (!Settings.ShowTaskbarButton)
                {
                    if (rootWindow != null && !rootWindow.IsDisposed) rootWindow.ShowInTaskbar = false;
                    return;
                }
                IWin32Window owner = RootWindow;
                Form f = (Form)owner;
                f.Text = Brand.Name;
                f.ShowInTaskbar = true;
            }
            catch (Exception ex) { Log.Write("Taskbar button: " + ex.Message); }
        }

        private IWin32Window RootWindow
        {
            get
            {
                if (rootWindow == null || rootWindow.IsDisposed)
                {
                    rootWindow = new Form();
                    rootWindow.FormBorderStyle = FormBorderStyle.None;
                    rootWindow.ShowInTaskbar = false;
                    rootWindow.StartPosition = FormStartPosition.Manual;
                    rootWindow.Bounds = new Rectangle(-32000, -32000, 1, 1);
                    rootWindow.Opacity = 0;
                    rootWindow.Show();
                }
                return rootWindow;
            }
        }

        /// <summary>Drops notes out of "always on top" so dialogs are not hidden.</summary>
        private void LowerNotes()
        {
            dialogDepth++;
            if (dialogDepth > 1) return;
            ApplyTopMost(false);
        }

        private void RestoreNotes()
        {
            if (dialogDepth > 0) dialogDepth--;
            if (dialogDepth > 0) return;
            ApplyTopMost(true);
        }

        /// <summary>
        /// Notes come and go while a dialog is open (import, restore), so this is
        /// applied to whichever note windows exist right now, not a saved list.
        /// </summary>
        private void ApplyTopMost(bool useNoteSetting)
        {
            foreach (NoteForm f in new List<NoteForm>(forms.Values))
            {
                try
                {
                    if (f.IsDisposed) continue;
                    f.TopMost = useNoteSetting && f.Note.TopMost;
                }
                catch { }
            }
        }

        public void ShowSettings(IWin32Window owner)
        {
            if (settingsForm != null && !settingsForm.IsDisposed)
            {
                settingsForm.Activate();
                return;
            }
            settingsForm = new SettingsForm(this);
            LowerNotes();
            try
            {
                settingsForm.ShowDialog(RootWindow);
            }
            finally
            {
                settingsForm.Dispose();
                settingsForm = null;
                RestoreNotes();
            }
            RefreshManage();
        }

        public void OnSettingsChanged()
        {
            hotkey.Register(Settings);
            UpdateTaskbarButton();
            SaveNow();
            nextBackup = DateTime.Now.AddMinutes(Math.Max(1, Settings.BackupIntervalMinutes));
            RefreshManage();
        }

        public void ShowRestore()
        {
            if (restoreForm != null && !restoreForm.IsDisposed)
            {
                restoreForm.Activate();
                return;
            }
            restoreForm = new RestoreForm(this);
            LowerNotes();
            try
            {
                restoreForm.ShowDialog(RootWindow);
            }
            finally
            {
                restoreForm.Dispose();
                restoreForm = null;
                RestoreNotes();
            }
        }

        public void BackupNow(bool manual, Action<string> done)
        {
            // The copy can be aimed at a cloud folder that has gone away, so it
            // runs on a worker. Save here first, on the UI thread, so the copy
            // has a settled notes.xml; the window keeps responding while a
            // disconnected drive is waited for.
            if (System.Threading.Interlocked.CompareExchange(ref backupRunning, 1, 0) != 0)
            {
                Balloon("Backup", "A backup is already running.");
                if (done != null) done(null);
                return;
            }
            SaveNow();
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                string path = null;
                string error = null;
                try { path = Backups.CreateBackup(manual, null, false); }
                catch (Exception ex) { error = ex.Message; }
                finally { System.Threading.Interlocked.Exchange(ref backupRunning, 0); }

                try
                {
                    marshal.BeginInvoke((MethodInvoker)delegate
                    {
                        if (path == null)
                        {
                            Ask(null, "The backup could not be created. See the log at:\n" +
                                AppPaths.LogFile + (string.IsNullOrEmpty(error) ? "" : "\n\n" + error),
                                MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        }
                        else
                        {
                            Balloon("Backup created", Path.GetFileName(path));
                        }
                        if (done != null) done(path);
                    });
                }
                catch { }
            });
        }

        /// <summary>
        /// Reads notes from the original Stickies database. A safety copy is
        /// taken first, and the old database is only read.
        /// </summary>
        /// <summary>Opens a .stt / .ssk notes file from Windows Explorer.</summary>
        public void OpenNoteFile(string path)
        {
            try
            {
                NoteStore other = NoteStore.Load(path);
                if (other == null || other.Notes.Count == 0)
                {
                    MessageBox.Show("That file contains no notes.", Brand.Name,
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                MergeStats stats = Store.Merge(other);
                SaveNow();
                ReloadAll();
                Balloon("Notes opened", stats.Summary);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not open that notes file:\n" + ex.Message, Brand.Name,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        public ImportResult ImportLegacy(string databasePath)
        {
            ImportResult result;
            try
            {
                Backups.CreateBackup(true, "preimport");
                result = LegacyImport.Import(databasePath, Store);
                if (result.Ok && result.Added > 0)
                {
                    SaveNow();
                    ReloadAll();
                }
            }
            catch (Exception ex)
            {
                Log.Write("Import failed: " + ex);
                result = new ImportResult();
                result.Error = "The import failed: " + ex.Message;
            }
            RefreshManage();
            return result;
        }

        public void Balloon(string title, string text)
        {
            if (tray != null) tray.Balloon(title, text);
        }

        public void RestoreBackup(string path)
        {
            if (restoring) return;
            if (!File.Exists(path)) throw new FileNotFoundException("Backup file not found.", path);

            restoring = true;
            try
            {
                string safety = Backups.CreateBackup(true, "prerestore");
                Log.Write("Restoring from " + path + " (safety copy: " + safety + ")");
                File.Copy(path, AppPaths.DataFile, true);
                ReloadAll();
            }
            finally
            {
                restoring = false;
            }
        }

        private void ReloadAll()
        {
            SuppressClose = true;
            List<NoteForm> oldForms = new List<NoteForm>(forms.Values);
            forms.Clear();
            for (int i = 0; i < oldForms.Count; i++)
            {
                try
                {
                    oldForms[i].CloseForReal();
                    oldForms[i].Dispose();
                }
                catch { }
            }

            for (int i = 0; i < popups.Count; i++)
            {
                try { popups[i].Close(); } catch { }
            }
            popups.Clear();
            firing.Clear();

            Store = NoteStore.Load(AppPaths.DataFile);
            ApplyDefaultTopMost();
            SuppressClose = false;

            AllHidden = false;
            ShowAllNotes();
            RefreshManage();
        }

        public void SaveNow()
        {
            try
            {
                lock (saveGate)
                {
                    Store.Save(AppPaths.DataFile);
                    Settings.Save(AppPaths.SettingsFile);
                }
            }
            catch (Exception ex)
            {
                Log.Write("Save failed: " + ex.Message);
            }
        }

        /// <summary>
        /// Saves from a worker thread by hopping to the UI thread, so a backup
        /// or sync can never walk the live note list while the user edits it.
        /// </summary>
        private void SaveOnUiThread()
        {
            if (!IsShuttingDown && marshal.InvokeRequired)
            {
                try
                {
                    marshal.Invoke((MethodInvoker)SaveNow);
                    return;
                }
                catch (InvalidOperationException) { }
            }
            SaveNow();
        }

        /// <summary>
        /// Guarantees a recent restore point even for short sessions. Skips work
        /// when backups are disabled or a copy was taken in the last five minutes.
        /// </summary>
        private void MaybeBackupOnExit()
        {
            try
            {
                if (Settings.BackupIntervalMinutes <= 0) return;
                if (Store.Notes.Count == 0) return;

                List<BackupInfo> list = Backups.List();
                if (list.Count > 0 && (DateTime.Now - list[0].When).TotalMinutes < 5) return;
                Backups.CreateBackup(false, null, false);
            }
            catch (Exception ex)
            {
                Log.Write("Exit backup failed: " + ex.Message);
            }
        }

        /// <summary>
        /// Sync-on-exit and the exit backup talk to the same folder as the
        /// notes, and a cloud folder that is offline can block for minutes.
        /// They run on a worker and Exit waits only a moment for them, so the
        /// window always closes and Windows never reports a hang.
        /// </summary>
        private void RunExitTasks()
        {
            bool sync = SyncConfigured && Settings.SyncOnExit && !syncing;
            bool backup = Settings.BackupIntervalMinutes > 0 && Store.Notes.Count > 0;
            if (!sync && !backup) return;

            System.Threading.Thread thread = new System.Threading.Thread(
                (System.Threading.ThreadStart)delegate
            {
                try
                {
                    if (sync)
                    {
                        SyncResult result = Cloud.SyncNow();
                        if (result != null && !result.Ok) Log.Write("Exit sync failed: " + result.Message);
                    }
                    if (backup) MaybeBackupOnExit();
                }
                catch (Exception ex)
                {
                    Log.Write("Exit task failed: " + ex.Message);
                }
            });
            thread.IsBackground = true;
            thread.Name = "Stickies exit tasks";
            thread.Start();
            if (!thread.Join(2500)) Log.Write("Exit tasks still running; closing anyway.");
        }

        public void ScheduleSave()
        {
            if (saveTimer == null) return;
            saveTimer.Stop();
            saveTimer.Start();
        }

        public void ExitApp()
        {
            if (Ask(null, "Exit " + Brand.Name + "?\n\nYour notes are saved automatically.",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            Shutdown(true);
        }

        /// <summary>Tears everything down without ending the message loop (used by the UI smoke test).</summary>
        public void ShutdownQuietly()
        {
            Shutdown(false);
        }

        private void Shutdown(bool exitThread)
        {
            IsShuttingDown = true;
            SuppressClose = true;

            if (tickTimer != null) tickTimer.Stop();
            if (saveTimer != null) saveTimer.Stop();
            SaveNow();

            RunExitTasks();

            List<NoteForm> oldForms = new List<NoteForm>(forms.Values);
            forms.Clear();
            for (int i = 0; i < oldForms.Count; i++)
            {
                try { oldForms[i].CloseForReal(); oldForms[i].Dispose(); } catch { }
            }

            for (int i = 0; i < popups.Count; i++)
            {
                try { popups[i].Close(); } catch { }
            }
            popups.Clear();

            if (manage != null && !manage.IsDisposed) { try { manage.Close(); } catch { } }
            if (restoreForm != null && !restoreForm.IsDisposed) { try { restoreForm.Close(); } catch { } }

            if (hotkey != null) hotkey.Dispose();
            if (tray != null) tray.Dispose();
            if (tickTimer != null) tickTimer.Dispose();
            if (saveTimer != null) saveTimer.Dispose();

            if (exitThread) ExitThread();
        }
    }
}
