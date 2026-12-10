using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Microsoft.Win32;

namespace StickiesClone
{
    /// <summary>
    /// Settings window with a category rail, modelled on Stickies: Desktop,
    /// New notes, Appearance, Alerts, App, Hotkeys, Backup &amp; sync, Sounds.
    /// </summary>
    public class SettingsForm : Form
    {
        private StickyApp app;
        private Panel[] pages;
        private Label[] railLabels;
        private string[] categoryNames =
        {
            "Desktop", "New notes", "Alerts", "App", "Hotkeys", "Backup & sync", "Sounds"
        };

        // Desktop
        private CheckBox cStartHidden, cConfirmClose, cClickShowsAll, cSnap, cRolledOffset,
            cLockMove, cOpaqueEdit, cSnapBack, cPreventOffscreen, cTopMost, cAllDesktops;
        private NumericUpDown nSnapDistance, nSnapGap;
        private ComboBox cboDoubleClick, cboTrayClick;

        // New notes
        private NumericUpDown nWidth, nHeight, nTitleHeight;
        private ComboBox cboOpacity, cboColour;
        private CheckBox cStartWindows;

        // Alerts
        private NumericUpDown nWakeH, nWakeM;
        private CheckBox cWakeSoundOn, cWakeTrigger, cAlarmSoundOn, cAlarmLoop, cAlarmJiggle, cAlarmFlash;
        private ComboBox cboWakeSound, cboOnTop, cboAlarmSound;

        // App
        private CheckBox cTaskbar;
        private NumericUpDown nClosedKeep;

        // Backup
        private NumericUpDown nBackupInterval, nBackupKeep;
        private TextBox backupFolder;

        // Hotkeys
        private CheckBox cHotkeys;
        private CheckBox[][] hkMods;
        private TextBox[] hkKeys;
        private string[] hkDefaults = { "CA:N", "CA:M", "CA:H", "CA:B", "CA:S", "CA:G" };
        private string[] hkNames = { "New note", "Manage notes", "Show / hide all", "Back up now", "Sync now", "Quick guide" };
        private string[] hkProps = { "HotkeyNew", "HotkeyManage", "HotkeyToggle", "HotkeyBackup", "HotkeySync", "HotkeyGuide" };

        // Sounds
        private ListBox soundList;
        private Label wakeSoundLabel, alarmSoundLabel;
        private CheckBox cAutoPlay;

        public SettingsForm(StickyApp app)
        {
            this.app = app;
            AppSettings s = app.Settings;

            Text = "Settings — " + Brand.Name;
            FormBorderStyle = FormBorderStyle.Sizable;
            StartPosition = FormStartPosition.CenterScreen;
            MinimizeBox = false;
            MaximizeBox = true;
            ShowInTaskbar = false;
            MinimumSize = new Size(920, 680);
            ClientSize = new Size(980, 720);
            Font = new Font("Segoe UI", 9F);

            Panel rail = new Panel();
            rail.Dock = DockStyle.Left;
            rail.Width = 160;
            rail.BackColor = Color.FromArgb(238, 240, 244);
            railLabels = new Label[categoryNames.Length];
            for (int i = 0; i < categoryNames.Length; i++)
            {
                Label l = new Label();
                l.Text = categoryNames[i];
                // Without this the "&" in "Backup & sync" is treated as an
                // accelerator marker and the caption reads "Backup sync".
                l.UseMnemonic = false;
                l.Dock = DockStyle.Top;
                l.Height = 40;
                l.TextAlign = ContentAlignment.MiddleLeft;
                l.Padding = new Padding(18, 0, 0, 0);
                l.Font = new Font("Segoe UI", 10F);
                l.Cursor = Cursors.Hand;
                string captured = categoryNames[i];
                l.Click += delegate { ShowPage(captured); };
                rail.Controls.Add(l);
                railLabels[i] = l;
            }
            railLabels[0].BackColor = Color.FromArgb(215, 228, 245);

            // Dock=Top stacks in reverse add order; put Desktop back on top.
            for (int i = 0; i < railLabels.Length; i++)
                rail.Controls.SetChildIndex(railLabels[i], railLabels.Length - 1 - i);

            Panel host = new Panel();
            host.Dock = DockStyle.Fill;
            pages = new Panel[categoryNames.Length];
            for (int i = 0; i < pages.Length; i++)
            {
                Panel p = new Panel();
                p.Dock = DockStyle.Fill;
                p.AutoScroll = true;
                p.Padding = new Padding(24, 20, 24, 20);
                p.BackColor = Color.White;
                p.Visible = i == 0;
                pages[i] = p;
                host.Controls.Add(p);
            }

            BuildDesktop(s);
            BuildNewNotes(s);
            BuildAlerts(s);
            BuildApp(s);
            BuildHotkeys(s);
            BuildBackup(s);
            BuildSounds(s);

            Panel bottom = new Panel();
            bottom.Dock = DockStyle.Bottom;
            bottom.Height = 56;
            bottom.BackColor = Color.White;

            FlowLayoutPanel bar = new FlowLayoutPanel();
            bar.Dock = DockStyle.Fill;
            bar.FlowDirection = FlowDirection.RightToLeft;
            bar.WrapContents = false;
            bar.Padding = new Padding(0, 12, 12, 0);

            Button cancel = new Button();
            cancel.Text = "Cancel";
            cancel.DialogResult = DialogResult.Cancel;
            cancel.Width = 90;
            cancel.Height = 30;
            cancel.Margin = new Padding(8, 0, 0, 0);
            bar.Controls.Add(cancel);

            Button ok = new Button();
            ok.Text = "OK";
            ok.DialogResult = DialogResult.OK;
            ok.Width = 90;
            ok.Height = 30;
            ok.Margin = new Padding(8, 0, 0, 0);
            ok.Click += delegate { Apply(); };
            bar.Controls.Add(ok);

            bottom.Controls.Add(bar);
            AcceptButton = ok;
            CancelButton = cancel;

            Controls.Add(host);
            Controls.Add(bottom);
            Controls.Add(rail);
        }

        internal void ShowPage(string name)
        {
            for (int i = 0; i < categoryNames.Length; i++)
            {
                bool active = categoryNames[i] == name;
                pages[i].Visible = active;
                if (!active) continue;
                pages[i].BringToFront();
            }
            for (int i = 0; i < railLabels.Length; i++)
            {
                railLabels[i].BackColor = categoryNames[i] == name
                    ? Color.FromArgb(215, 228, 245) : Color.FromArgb(238, 240, 244);
            }
        }

        // --- control helpers -------------------------------------------------

        private static Label Label(Panel p, string text, int x, int y, int width)
        {
            Label l = new Label();
            l.Text = text;
            l.SetBounds(x, y, width, 22);
            p.Controls.Add(l);
            return l;
        }

        private static CheckBox Check(Panel p, string text, int x, int y, bool value)
        {
            CheckBox c = new CheckBox();
            c.Text = text;
            c.SetBounds(x, y, 640, 22);
            c.Checked = value;
            p.Controls.Add(c);
            return c;
        }

        private static NumericUpDown Number(Panel p, int x, int y, int value, int max)
        {
            NumericUpDown n = new NumericUpDown();
            n.Minimum = 0;
            n.Maximum = max;
            n.Value = Math.Max(0, Math.Min(max, value));
            n.SetBounds(x, y, 80, 24);
            p.Controls.Add(n);
            return n;
        }

        private static ComboBox Combo(Panel p, int x, int y, int width, string[] values, string selected)
        {
            ComboBox c = new ComboBox();
            c.DropDownStyle = ComboBoxStyle.DropDownList;
            c.SetBounds(x, y, width, 24);
            for (int i = 0; i < values.Length; i++) c.Items.Add(values[i]);
            int index = Array.IndexOf(values, selected);
            c.SelectedIndex = index >= 0 ? index : 0;
            p.Controls.Add(c);
            return c;
        }

        private static Button MakeButton(Panel p, string text, int x, int y, int width, EventHandler click)
        {
            Button b = new Button();
            b.Text = text;
            b.SetBounds(x, y, width, 27);
            b.Click += click;
            p.Controls.Add(b);
            return b;
        }

        private static void Heading(Panel p, string text, int y)
        {
            Label l = Label(p, text, 4, y, 600);
            l.UseMnemonic = false;
            l.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
        }

        // --- pages -----------------------------------------------------------

        private void BuildDesktop(AppSettings s)
        {
            Panel p = pages[0];
            Heading(p, "Desktop", 0);
            cStartHidden = Check(p, "Start " + Brand.Name + " with all notes hidden", 4, 48, s.StartHidden);
            cConfirmClose = Check(p, "Ask before closing a note", 4, 76, s.ConfirmNoteClosure);
            cClickShowsAll = Check(p, "Clicking on one note makes all notes visible", 4, 100, s.ClickOneNoteShowsAll);

            Heading(p, "Snapping", 140);
            cSnap = Check(p, "Snap notes together when moving and sizing", 4, 184, s.SnapNotes);
            Label(p, "Snap distance", 4, 214, 200);
            nSnapDistance = Number(p, 220, 212, s.SnapDistance, 200);
            Label(p, "Snap gap", 4, 244, 200);
            nSnapGap = Number(p, 220, 242, s.SnapGap, 100);

            Label(p, "Double-clicking a note title bar", 4, 292, 260);
            cboDoubleClick = Combo(p, 280, 290, 230, new string[] { "rollup", "maximize", "none" }, s.DoubleClickTitle);
            cRolledOffset = Check(p, "Rolled up notes have different positions on screen", 4, 334, s.RolledDifferentPositions);
            cLockMove = Check(p, "Locking content also prevents moving and sizing", 4, 360, s.LockPreventsMove);
            cOpaqueEdit = Check(p, "Make transparent notes opaque when editing them", 4, 386, s.OpaqueWhenEditing);
            cSnapBack = Check(p, "Snap back to transparent when done editing", 4, 412, s.SnapBackTransparent);
            cPreventOffscreen = Check(p, "Prevent all notes from appearing off screen", 4, 438, s.PreventOffscreen);
            cAllDesktops = Check(p, "Show notes on all virtual desktops", 4, 464, s.ShowOnAllDesktops);
        }

        private void BuildNewNotes(AppSettings s)
        {
            Panel p = pages[1];
            Heading(p, "New notes", 0);
            Label(p, "Default note width", 4, 52, 240);
            nWidth = Number(p, 260, 50, s.DefaultNoteWidth, 3000);
            Label(p, "Default note height", 4, 84, 240);
            nHeight = Number(p, 260, 82, s.DefaultNoteHeight, 3000);
            Label(p, "Title bar height", 4, 116, 240);
            nTitleHeight = Number(p, 260, 114, s.TitleHeight, 80);
            Label(p, "Default opacity", 4, 150, 240);
            cboOpacity = Combo(p, 260, 148, 140, new string[] { "100%", "90%", "80%", "70%", "60%", "50%" },
                Math.Round(s.DefaultOpacity * 100) + "%");
            Label(p, "Default colour", 4, 186, 240);
            cboColour = Combo(p, 260, 184, 200, Theme.PaletteNames, Theme.PaletteNames[Theme.IndexOfColour(s.DefaultColour)]);
            cTopMost = Check(p, "Keep notes always on top by default", 4, 226, s.DefaultTopMost);
            Label(p, "Single-clicking the tray icon", 4, 268, 260);
            cboTrayClick = Combo(p, 280, 266, 220, new string[] { "new", "toggle", "menu" }, s.TrayClickAction);
            cStartWindows = Check(p, "Start with Windows", 4, 308, StartsWithWindows());
        }

        private void BuildAlerts(AppSettings s)
        {
            Panel p = pages[2];
            Heading(p, "Alerts", 0);
            Label(p, "Wake time for 'Until tomorrow' (hour / minute)", 4, 48, 380);
            nWakeH = Number(p, 390, 46, s.WakeTomorrowHour, 23);
            nWakeM = Number(p, 480, 46, s.WakeTomorrowMinute, 59);

            Heading(p, "Defaults for a note that has just been slept", 96);
            cWakeSoundOn = Check(p, "Play a sound when it wakes", 4, 140, s.DefaultPlaySoundOnWake);
            string[] sounds = Sounds.All().ToArray();
            cboWakeSound = Combo(p, 4, 168, 240, sounds, s.WakeSound);
            MakeButton(p, "Browse...", 254, 168, 90, delegate { BrowseSound(cboWakeSound, "Choose a wake sound"); });
            MakeButton(p, "Play", 354, 168, 60, delegate { PlayChosen(cboWakeSound); });
            MakeButton(p, "Stop", 422, 168, 60, delegate { Sounds.Stop(); });
            cWakeTrigger = Check(p, "Trigger the alarm when it wakes (jiggle and flash)", 4, 204, s.DefaultTriggerAlarmOnWake);
            Label(p, "On Top when it wakes", 4, 236, 160);
            cboOnTop = Combo(p, 180, 234, 220, new string[] { "copy", "on", "off" }, s.OnTopOnWakeMode);
            Label onTopHelp = Label(p, "copy keeps the note's own setting", 410, 238, 300);
            onTopHelp.ForeColor = Color.Gray;

            Heading(p, "Sounding alarms", 276);
            cAlarmSoundOn = Check(p, "Play a sound", 4, 320, s.SoundingAlarmPlaySound);
            cboAlarmSound = Combo(p, 4, 348, 240, sounds, s.SoundingAlarmSound);
            MakeButton(p, "Browse...", 254, 348, 90, delegate { BrowseSound(cboAlarmSound, "Choose an alarm sound"); });
            MakeButton(p, "Play", 354, 348, 60, delegate { PlayChosen(cboAlarmSound); });
            MakeButton(p, "Stop", 422, 348, 60, delegate { Sounds.Stop(); });
            cAlarmLoop = Check(p, "Loop the sound until the alarm is dismissed", 4, 384, s.AlarmLoop);
            cAlarmJiggle = Check(p, "Jiggle the note", 4, 410, s.AlarmJiggle);
            cAlarmFlash = Check(p, "Flash the title bar", 4, 436, s.AlarmFlash);
        }

        private static void PlayChosen(ComboBox combo)
        {
            string name = combo == null ? null : combo.SelectedItem as string;
            if (!string.IsNullOrEmpty(name)) Sounds.Play(name, false);
        }

        private void BuildApp(AppSettings s)
        {
            Panel p = pages[3];
            Heading(p, "App", 0);
            cTaskbar = Check(p, "Show task bar button", 4, 48, s.ShowTaskbarButton);
            Label(p, "Closed notes to keep", 4, 90, 260);
            nClosedKeep = Number(p, 280, 88, s.ClosedNotesToKeep, 100000);
            Label h = Label(p, "Closed notes are kept in Manage notes and can be restored.", 4, 124, 600);
            h.ForeColor = Color.Gray;
            Label(p, "Single-clicking the tray icon", 4, 170, 260);
            Label(p, "Configured on the New notes page.", 280, 170, 300);
            Label h2 = Label(p, "File associations and 'Start with Windows' are set by the installer.", 4, 210, 600);
            h2.ForeColor = Color.Gray;
        }

        private void BuildHotkeys(AppSettings s)
        {
            Panel p = pages[4];
            Heading(p, "Hotkeys", 0);
            cHotkeys = Check(p, "Enable global hotkeys", 4, 46, s.HotkeysEnabled);
            Label h = Label(p, "Shift / Win / Ctrl / Alt modifiers and the final key.", 4, 74, 600);
            h.ForeColor = Color.Gray;
            hkMods = new CheckBox[6][];
            hkKeys = new TextBox[6];
            for (int i = 0; i < 6; i++)
            {
                int y = 110 + i * 54;
                Label(p, hkNames[i], 4, y + 4, 170);
                string combo = "";
                switch (i)
                {
                    case 0: combo = s.HotkeyNew; break;
                    case 1: combo = s.HotkeyManage; break;
                    case 2: combo = s.HotkeyToggle; break;
                    case 3: combo = s.HotkeyBackup; break;
                    case 4: combo = s.HotkeySync; break;
                    case 5: combo = s.HotkeyGuide; break;
                }
                string mods = combo.IndexOf(':') >= 0 ? combo.Substring(0, combo.IndexOf(':')) : "";
                string key = combo.IndexOf(':') >= 0 ? combo.Substring(combo.IndexOf(':') + 1) : combo;
                hkMods[i] = new CheckBox[4];
                string[] names = { "Shift", "Win", "Ctrl", "Alt" };
                string[] letters = { "S", "W", "C", "A" };
                for (int j = 0; j < 4; j++)
                {
                    CheckBox m = new CheckBox();
                    m.Text = names[j];
                    m.SetBounds(190 + j * 78, y, 70, 22);
                    m.Checked = mods.IndexOf(letters[j]) >= 0;
                    p.Controls.Add(m);
                    hkMods[i][j] = m;
                }
                hkKeys[i] = new TextBox();
                hkKeys[i].Text = key;
                hkKeys[i].SetBounds(520, y - 2, 50, 24);
                p.Controls.Add(hkKeys[i]);
            }
            MakeButton(p, "Reset defaults", 4, 450, 120, delegate
            {
                for (int i = 0; i < 6; i++)
                {
                    string mods = hkDefaults[i].Substring(0, 2);
                    string key = hkDefaults[i].Substring(3);
                    for (int j = 0; j < 4; j++)
                        hkMods[i][j].Checked = mods.IndexOf("SWCA"[j]) >= 0;
                    hkKeys[i].Text = key;
                }
            });
        }

        private void BuildBackup(AppSettings s)
        {
            Panel p = pages[5];
            Heading(p, "Backup & sync", 0);
            Label(p, "Automatic backup every (minutes, 0 = off)", 4, 52, 340);
            nBackupInterval = Number(p, 360, 50, s.BackupIntervalMinutes, 1440);
            Label(p, "Automatic backups to keep", 4, 86, 340);
            nBackupKeep = Number(p, 360, 84, s.BackupRetention, 365);
            Label(p, "Backup folder", 4, 130, 120);
            backupFolder = new TextBox();
            backupFolder.SetBounds(4, 156, 480, 24);
            backupFolder.Text = string.IsNullOrEmpty(s.BackupFolder) ? AppPaths.DefaultBackupDir : s.BackupFolder;
            p.Controls.Add(backupFolder);
            MakeButton(p, "...", 494, 154, 34, delegate
            {
                using (FolderBrowserDialog d = new FolderBrowserDialog())
                {
                    d.SelectedPath = backupFolder.Text;
                    if (d.ShowDialog(this) == DialogResult.OK) backupFolder.Text = d.SelectedPath;
                }
            });
            MakeButton(p, "Back up now", 4, 200, 110, delegate { app.BackupNow(true, null); });
            MakeButton(p, "Cloud sync...", 124, 200, 130, delegate { app.ShowBackupSync(this); });
            MakeButton(p, "Sounds...", 264, 200, 130, delegate { ShowPage("Sounds"); });
        }

        private void BuildSounds(AppSettings s)
        {
            Panel p = pages[6];
            Heading(p, "Sounds", 0);
            Label h = Label(p, "Built-in sounds are created automatically. Import adds your own WAV files.", 4, 42, 700);
            h.ForeColor = Color.Gray;
            soundList = new ListBox();
            soundList.SetBounds(4, 76, 300, 320);
            string[] all = Sounds.All().ToArray();
            for (int i = 0; i < all.Length; i++) soundList.Items.Add(all[i]);
            p.Controls.Add(soundList);
            cAutoPlay = Check(p, "Auto-play a sound when it is selected", 4, 404, false);
            soundList.SelectedIndexChanged += delegate
            {
                if (cAutoPlay.Checked && soundList.SelectedIndex >= 0)
                    Sounds.Play((string)soundList.SelectedItem, false);
            };
            MakeButton(p, "Play", 318, 76, 90, delegate
            {
                if (soundList.SelectedIndex >= 0) Sounds.Play((string)soundList.SelectedItem, false);
            });
            MakeButton(p, "Stop", 318, 112, 90, delegate { Sounds.Stop(); });
            MakeButton(p, "Import WAV...", 318, 150, 120, delegate
            {
                using (OpenFileDialog d = new OpenFileDialog())
                {
                    d.Filter = "Wave files (*.wav)|*.wav";
                    if (d.ShowDialog(this) != DialogResult.OK) return;
                    string name = Sounds.Import(d.FileName);
                    if (!soundList.Items.Contains(name)) soundList.Items.Add(name);
                    soundList.SelectedItem = name;
                    MessageBox.Show(this, "Imported as " + name, "Sounds", MessageBoxButtons.OK);
                }
            });
            MakeButton(p, "Wake sound", 318, 196, 120, delegate
            {
                if (soundList.SelectedIndex >= 0)
                {
                    cboWakeSound.SelectedItem = soundList.SelectedItem;
                    wakeSoundLabel.Text = "Wake sound: " + (string)soundList.SelectedItem;
                }
            });
            MakeButton(p, "Alarm sound", 318, 232, 120, delegate
            {
                if (soundList.SelectedIndex >= 0)
                {
                    cboAlarmSound.SelectedItem = soundList.SelectedItem;
                    alarmSoundLabel.Text = "Alarm sound: " + (string)soundList.SelectedItem;
                }
            });
            wakeSoundLabel = Label(p, "Wake sound: " + s.WakeSound, 318, 280, 300);
            alarmSoundLabel = Label(p, "Alarm sound: " + s.SoundingAlarmSound, 318, 306, 300);
        }

        private void BrowseSound(ComboBox combo, string title)
        {
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Title = title;
                d.Filter = "Wave files (*.wav)|*.wav";
                if (d.ShowDialog(this) != DialogResult.OK) return;
                string name = Sounds.Import(d.FileName);
                string current = (string)combo.SelectedItem;
                if (!combo.Items.Contains(name)) combo.Items.Insert(0, name);
                // Keep the chosen file as a full path so it stays unambiguous.
                combo.Items[combo.Items.IndexOf(name)] = d.FileName;
                combo.SelectedItem = d.FileName;
            }
        }

        private static bool StartsWithWindows()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Run"))
                {
                    return k != null && k.GetValue("JigudasStickies") != null;
                }
            }
            catch { return false; }
        }

        private void ApplyStartWithWindows()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Run"))
                {
                    if (cStartWindows.Checked)
                        k.SetValue("JigudasStickies", "\"" + Application.ExecutablePath + "\"");
                    else
                        k.DeleteValue("JigudasStickies", false);
                }
            }
            catch (Exception ex) { Log.Write("Start with Windows: " + ex.Message); }
        }

        private static string HotkeyValue(CheckBox[] mods, TextBox key)
        {
            string m = "";
            if (mods[0].Checked) m += "S";
            if (mods[1].Checked) m += "W";
            if (mods[2].Checked) m += "C";
            if (mods[3].Checked) m += "A";
            string k = (key.Text ?? "").Trim().ToUpperInvariant();
            if (k.Length == 0) k = "N";
            return m.Length == 0 ? "C:" + k : m + ":" + k;
        }

        private void Apply()
        {
            Sounds.Stop();
            AppSettings s = app.Settings;
            s.StartHidden = cStartHidden.Checked;
            s.ConfirmNoteClosure = cConfirmClose.Checked;
            s.ClickOneNoteShowsAll = cClickShowsAll.Checked;
            s.SnapNotes = cSnap.Checked;
            s.SnapDistance = (int)nSnapDistance.Value;
            s.SnapGap = (int)nSnapGap.Value;
            s.DoubleClickTitle = (string)cboDoubleClick.SelectedItem ?? s.DoubleClickTitle;
            s.RolledDifferentPositions = cRolledOffset.Checked;
            s.LockPreventsMove = cLockMove.Checked;
            s.OpaqueWhenEditing = cOpaqueEdit.Checked;
            s.SnapBackTransparent = cSnapBack.Checked;
            s.PreventOffscreen = cPreventOffscreen.Checked;
            s.ShowOnAllDesktops = cAllDesktops.Checked;

            s.DefaultNoteWidth = (int)nWidth.Value;
            s.DefaultNoteHeight = (int)nHeight.Value;
            s.TitleHeight = (int)nTitleHeight.Value;
            int percent;
            if (!int.TryParse(((string)cboOpacity.SelectedItem ?? "100%").TrimEnd('%'), out percent))
                percent = 100;
            s.DefaultOpacity = percent / 100.0;
            if (cboColour.SelectedIndex >= 0) s.DefaultColour = Theme.Palette[cboColour.SelectedIndex].ToArgb();
            s.DefaultTopMost = cTopMost.Checked;
            s.TrayClickAction = (string)cboTrayClick.SelectedItem ?? s.TrayClickAction;

            s.WakeTomorrowHour = (int)nWakeH.Value;
            s.WakeTomorrowMinute = (int)nWakeM.Value;
            s.DefaultPlaySoundOnWake = cWakeSoundOn.Checked;
            s.WakeSound = (string)cboWakeSound.SelectedItem ?? s.WakeSound;
            s.DefaultTriggerAlarmOnWake = cWakeTrigger.Checked;
            s.OnTopOnWakeMode = (string)cboOnTop.SelectedItem ?? s.OnTopOnWakeMode;
            s.SoundingAlarmPlaySound = cAlarmSoundOn.Checked;
            s.SoundingAlarmSound = (string)cboAlarmSound.SelectedItem ?? s.SoundingAlarmSound;
            s.AlarmLoop = cAlarmLoop.Checked;
            s.AlarmJiggle = cAlarmJiggle.Checked;
            s.AlarmFlash = cAlarmFlash.Checked;

            s.ShowTaskbarButton = cTaskbar.Checked;
            s.ClosedNotesToKeep = (int)nClosedKeep.Value;

            s.BackupIntervalMinutes = (int)nBackupInterval.Value;
            s.BackupRetention = (int)nBackupKeep.Value;
            string f = backupFolder.Text.Trim();
            if (string.Equals(f, AppPaths.DefaultBackupDir, StringComparison.OrdinalIgnoreCase)) f = "";
            s.BackupFolder = f;

            s.HotkeysEnabled = cHotkeys.Checked;
            for (int i = 0; i < 6; i++)
            {
                string value = HotkeyValue(hkMods[i], hkKeys[i]);
                switch (i)
                {
                    case 0: s.HotkeyNew = value; break;
                    case 1: s.HotkeyManage = value; break;
                    case 2: s.HotkeyToggle = value; break;
                    case 3: s.HotkeyBackup = value; break;
                    case 4: s.HotkeySync = value; break;
                    case 5: s.HotkeyGuide = value; break;
                }
            }

            ApplyStartWithWindows();
            try { Directory.CreateDirectory(app.Backups.Dir); }
            catch (Exception ex)
            {
                MessageBox.Show(this, "The backup folder could not be used: " + ex.Message,
                    "Settings", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            app.OnSettingsChanged();
        }
    }
}
