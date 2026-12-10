using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace StickiesClone
{
    /// <summary>
    /// One window for local backups and cloud sync, plus a short guide. Keeping
    /// both together makes "how do I move my notes?" a single menu choice.
    /// </summary>
    public class BackupSyncForm : Form
    {
        private StickyApp app;

        private Label backupInfo;
        private Label importInfo;

        private RadioButton rOff;
        private RadioButton rFolder;
        private RadioButton rWebDav;
        private TextBox folder;
        private Button browse;
        private TextBox url;
        private TextBox user;
        private TextBox password;
        private NumericUpDown interval;
        private CheckBox onStart;
        private CheckBox onExit;
        private Label syncStatus;

        public BackupSyncForm(StickyApp app)
        {
            this.app = app;
            AppSettings s = app.Settings;

            Text = "Backup & sync — " + Brand.Name;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(620, 596);
            Font = new Font("Segoe UI", 9F);

            TabControl tabs = new TabControl();
            tabs.SetBounds(12, 10, 596, 522);
            tabs.Font = new Font("Segoe UI", 9F);
            Controls.Add(tabs);

            TabPage backupPage = new TabPage("Backup");
            backupPage.BackColor = SystemColors.Control;
            tabs.TabPages.Add(backupPage);

            TabPage syncPage = new TabPage("Cloud sync");
            syncPage.BackColor = SystemColors.Control;
            tabs.TabPages.Add(syncPage);

            TabPage guidePage = new TabPage("Quick guide");
            guidePage.BackColor = SystemColors.Control;
            tabs.TabPages.Add(guidePage);

            BuildBackupPage(backupPage);
            BuildSyncPage(syncPage, s);
            BuildGuidePage(guidePage);

            Button save = new Button();
            save.Text = "Save";
            save.SetBounds(432, 548, 80, 28);
            save.Click += delegate { Apply(); app.OnSyncSettingsChanged(); Close(); };
            Controls.Add(save);

            Button close = new Button();
            close.Text = "Close";
            close.SetBounds(520, 548, 80, 28);
            close.DialogResult = DialogResult.Cancel;
            Controls.Add(close);

            AcceptButton = save;
            CancelButton = close;

            if (s.SyncMode == "folder") rFolder.Checked = true;
            else if (s.SyncMode == "webdav") rWebDav.Checked = true;
            else rOff.Checked = true;

            UpdateEnabled();
            UpdateBackupInfo();
        }

        // --- backup -------------------------------------------------------

        private void BuildBackupPage(TabPage page)
        {
            Label h1 = new Label();
            h1.Text = "Local backups";
            h1.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            h1.SetBounds(14, 12, 300, 22);
            page.Controls.Add(h1);

            Label d1 = new Label();
            d1.Text = "A backup is a complete copy of every note. Restoring always takes a\n" +
                      "safety copy first, so an accidental restore can be undone.";
            d1.SetBounds(14, 38, 550, 36);
            page.Controls.Add(d1);

            Button backUp = new Button();
            backUp.Text = "Back up now";
            backUp.SetBounds(14, 80, 110, 28);
            backUp.Click += delegate
            {
                app.BackupNow(true, delegate(string p)
                {
                    UpdateBackupInfo();
                    if (p != null) importInfo.Text = "Backup created: " + Path.GetFileName(p);
                });
            };
            page.Controls.Add(backUp);

            Button restore = new Button();
            restore.Text = "Restore...";
            restore.SetBounds(132, 80, 100, 28);
            restore.Click += delegate
            {
                using (RestoreForm f = new RestoreForm(app)) f.ShowDialog(this);
                UpdateBackupInfo();
            };
            page.Controls.Add(restore);

            Button open = new Button();
            open.Text = "Open folder";
            open.SetBounds(240, 80, 100, 28);
            open.Click += delegate
            {
                try
                {
                    Directory.CreateDirectory(app.Backups.Dir);
                    Process.Start("explorer.exe", "\"" + app.Backups.Dir + "\"");
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, ex.Message, "Backup folder", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            };
            page.Controls.Add(open);

            backupInfo = new Label();
            backupInfo.SetBounds(14, 120, 556, 66);
            backupInfo.ForeColor = Color.DimGray;
            page.Controls.Add(backupInfo);

            Label h2 = new Label();
            h2.Text = "Import from Stickies 10.x";
            h2.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            h2.SetBounds(14, 196, 320, 22);
            page.Controls.Add(h2);

            Label d2 = new Label();
            d2.Text = "Bring your old Stickies across with their text, formatting, colours and\n" +
                      "positions. The old database is only read, never changed. Running the\n" +
                      "import again skips notes that are already here.";
            d2.SetBounds(14, 222, 556, 52);
            page.Controls.Add(d2);

            Button import = new Button();
            import.Text = "Import from Stickies...";
            import.SetBounds(14, 284, 160, 30);
            import.Click += delegate { ImportLegacy(); };
            page.Controls.Add(import);

            importInfo = new Label();
            importInfo.SetBounds(14, 322, 556, 90);
            importInfo.ForeColor = Color.DimGray;
            page.Controls.Add(importInfo);

            Label hint = new Label();
            hint.Text = "Automatic backups and the backup folder are set in Settings.";
            hint.ForeColor = Color.DimGray;
            hint.SetBounds(14, 420, 540, 20);
            page.Controls.Add(hint);
        }

        private void UpdateBackupInfo()
        {
            if (backupInfo == null) return;
            string text = "Backup folder:\n" + app.Backups.Dir + "\n";
            try
            {
                List<BackupInfo> list = app.Backups.ListWithTimeout(3000);
                if (list == null)
                    text += "The backup folder did not answer in time. Is it online?";
                else if (list.Count == 0)
                    text += "No backups yet.";
                else
                    text += list.Count + " backup" + (list.Count == 1 ? "" : "s") +
                        "; newest " + list[0].When.ToString("dd MMM yyyy HH:mm") +
                        " (" + list[0].KindLabel + ").";
            }
            catch (Exception ex)
            {
                text += "Could not list backups: " + ex.Message;
            }
            backupInfo.Text = text;
        }

        private void ImportLegacy()
        {
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Title = "Choose the Stickies database";
                d.Filter = "Stickies database (stickies.db)|stickies.db|SQLite database (*.db)|*.db|All files (*.*)|*.*";
                string def = LegacyImport.DefaultDatabasePath;
                if (File.Exists(def))
                {
                    d.InitialDirectory = Path.GetDirectoryName(def);
                    d.FileName = Path.GetFileName(def);
                }

                if (d.ShowDialog(this) != DialogResult.OK) return;

                if (MessageBox.Show(this,
                        "Import notes from:\n" + d.FileName + "\n\n" +
                        "Your current notes are kept, and a backup is taken first.\n" +
                        "Notes already imported are skipped.",
                        "Import from Stickies", MessageBoxButtons.YesNo,
                        MessageBoxIcon.Question) != DialogResult.Yes) return;

                Cursor.Current = Cursors.WaitCursor;
                ImportResult r;
                try { r = app.ImportLegacy(d.FileName); }
                finally { Cursor.Current = Cursors.Default; }

                // Importing reloads every note; this window stays open.
                if (IsDisposed || Disposing) return;

                importInfo.Text = r.Summary;
                importInfo.ForeColor = r.Ok ? Color.DarkGreen : Color.Firebrick;
                UpdateBackupInfo();
                if (!r.Ok)
                    MessageBox.Show(this, r.Summary, "Import from Stickies",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                else if (r.Added > 0)
                    MessageBox.Show(this, r.Summary, "Import from Stickies",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        // --- sync ---------------------------------------------------------

        private void BuildSyncPage(TabPage page, AppSettings s)
        {
            GroupBox where = new GroupBox();
            where.Text = "Keep a copy of your notes";
            where.SetBounds(10, 8, 566, 210);
            page.Controls.Add(where);

            rOff = new RadioButton();
            rOff.Text = "Off — only this PC";
            rOff.SetBounds(14, 22, 340, 22);
            rOff.CheckedChanged += delegate { UpdateEnabled(); };
            where.Controls.Add(rOff);

            rFolder = new RadioButton();
            rFolder.Text = "A folder that is already synced (OneDrive, Dropbox, Drive, network share)";
            rFolder.SetBounds(14, 46, 520, 22);
            rFolder.CheckedChanged += delegate { UpdateEnabled(); };
            where.Controls.Add(rFolder);

            folder = new TextBox();
            folder.SetBounds(30, 70, 470, 24);
            folder.Text = s.SyncFolder;
            where.Controls.Add(folder);

            browse = new Button();
            browse.Text = "...";
            browse.SetBounds(506, 69, 32, 25);
            browse.Click += delegate
            {
                using (FolderBrowserDialog d = new FolderBrowserDialog())
                {
                    d.Description = "Choose the synced folder to keep your notes in";
                    if (Directory.Exists(folder.Text)) d.SelectedPath = folder.Text;
                    if (d.ShowDialog(this) == DialogResult.OK) folder.Text = d.SelectedPath;
                }
            };
            where.Controls.Add(browse);

            rWebDav = new RadioButton();
            rWebDav.Text = "A WebDAV server (Nextcloud, ownCloud, Synology, Box...)";
            rWebDav.SetBounds(14, 102, 520, 22);
            rWebDav.CheckedChanged += delegate { UpdateEnabled(); };
            where.Controls.Add(rWebDav);

            Label lu = new Label();
            lu.Text = "Address";
            lu.SetBounds(30, 130, 60, 18);
            where.Controls.Add(lu);

            url = new TextBox();
            url.SetBounds(92, 128, 446, 24);
            url.Text = s.SyncUrl;
            where.Controls.Add(url);

            Label ln = new Label();
            ln.Text = "User";
            ln.SetBounds(30, 160, 60, 18);
            where.Controls.Add(ln);

            user = new TextBox();
            user.SetBounds(92, 158, 190, 24);
            user.Text = s.SyncUser;
            where.Controls.Add(user);

            Label lp = new Label();
            lp.Text = "Password";
            lp.SetBounds(292, 160, 64, 18);
            where.Controls.Add(lp);

            password = new TextBox();
            password.SetBounds(360, 158, 178, 24);
            password.UseSystemPasswordChar = true;
            password.Text = s.SyncPassword;
            where.Controls.Add(password);

            GroupBox when = new GroupBox();
            when.Text = "When";
            when.SetBounds(10, 226, 566, 90);
            page.Controls.Add(when);

            Label li = new Label();
            li.Text = "Sync automatically every";
            li.SetBounds(14, 24, 150, 18);
            when.Controls.Add(li);

            interval = new NumericUpDown();
            interval.Minimum = 0;
            interval.Maximum = 1440;
            interval.Value = Math.Max(0, Math.Min(1440, s.SyncIntervalMinutes));
            interval.SetBounds(168, 22, 60, 24);
            when.Controls.Add(interval);

            Label li2 = new Label();
            li2.Text = "minutes (0 = only when I ask)";
            li2.SetBounds(234, 24, 240, 18);
            when.Controls.Add(li2);

            onStart = new CheckBox();
            onStart.Text = "Sync when " + Brand.Name + " starts";
            onStart.SetBounds(14, 52, 280, 22);
            onStart.Checked = s.SyncOnStart;
            when.Controls.Add(onStart);

            onExit = new CheckBox();
            onExit.Text = "Sync when " + Brand.Name + " exits";
            onExit.SetBounds(296, 52, 260, 22);
            onExit.Checked = s.SyncOnExit;
            when.Controls.Add(onExit);

            syncStatus = new Label();
            syncStatus.SetBounds(12, 326, 566, 56);
            syncStatus.ForeColor = Color.DimGray;
            syncStatus.Text = DescribeStatus(s);
            page.Controls.Add(syncStatus);

            Button syncNow = new Button();
            syncNow.Text = "Sync now";
            syncNow.SetBounds(12, 392, 100, 28);
            syncNow.Click += delegate
            {
                Apply();
                if (!app.SyncConfigured)
                {
                    MessageBox.Show(this, "Choose a folder or a WebDAV server first.", "Cloud sync");
                    return;
                }
                app.SyncNowAsync(ShowAsync);
            };
            page.Controls.Add(syncNow);

            Button test = new Button();
            test.Text = "Test";
            test.SetBounds(120, 392, 80, 28);
            test.Click += delegate
            {
                Apply();
                app.SyncTestAsync(ShowAsync);
            };
            page.Controls.Add(test);

            Button upload = new Button();
            upload.Text = "Upload...";
            upload.SetBounds(208, 392, 100, 28);
            upload.Click += delegate
            {
                Apply();
                if (MessageBox.Show(this,
                        "Send this PC's notes to the cloud, replacing the copy there?\n\n" +
                        "The current cloud copy is kept as " + CloudSync.RemoteBackupName + ".",
                        "Upload to cloud", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
                app.SyncUploadAsync(ShowAsync);
            };
            page.Controls.Add(upload);

            Button download = new Button();
            download.Text = "Download...";
            download.SetBounds(316, 392, 110, 28);
            download.Click += delegate
            {
                Apply();
                if (MessageBox.Show(this,
                        "Replace the notes on this PC with the cloud copy?\n\n" +
                        "A backup of the current notes is taken first.",
                        "Download from cloud", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
                app.SyncDownloadAsync(ShowAsync);
            };
            page.Controls.Add(download);

            Label hint = new Label();
            hint.Text = "Sync merges both sides per note; the newest edit wins and deletions stay deleted.";
            hint.ForeColor = Color.DimGray;
            hint.SetBounds(12, 430, 560, 18);
            page.Controls.Add(hint);
        }

        private static string DescribeStatus(AppSettings s)
        {
            if (s.SyncMode == "off" || string.IsNullOrEmpty(s.SyncMode))
                return "Cloud sync is off. Your notes stay in " + AppPaths.Root + ".";
            string text = "Cloud sync is on.";
            if (!string.IsNullOrEmpty(s.SyncLastRun))
                text += "  Last sync " + s.SyncLastRun + " — " + s.SyncLastResult;
            return text;
        }

        private void UpdateEnabled()
        {
            bool folderMode = rFolder.Checked;
            folder.Enabled = folderMode;
            browse.Enabled = folderMode;

            bool dav = rWebDav.Checked;
            url.Enabled = dav;
            user.Enabled = dav;
            password.Enabled = dav;
        }

        private void Apply()
        {
            AppSettings s = app.Settings;
            if (rFolder.Checked) s.SyncMode = "folder";
            else if (rWebDav.Checked) s.SyncMode = "webdav";
            else s.SyncMode = "off";

            s.SyncFolder = folder.Text.Trim();
            s.SyncUrl = url.Text.Trim();
            s.SyncUser = user.Text.Trim();
            s.SyncPassword = password.Text;
            s.SyncIntervalMinutes = (int)interval.Value;
            s.SyncOnStart = onStart.Checked;
            s.SyncOnExit = onExit.Checked;
            app.SaveNow();
            syncStatus.Text = DescribeStatus(s);
        }

        private void Show(SyncResult r)
        {
            syncStatus.Text = (r.Ok ? "OK — " : "Failed — ") + r.Message +
                (string.IsNullOrEmpty(r.Detail) ? "" : "\r\n" + r.Detail) +
                "\r\nLast run " + DateTime.Now.ToString("HH:mm:ss");
            syncStatus.ForeColor = r.Ok ? Color.DarkGreen : Color.Firebrick;
            if (!r.Ok)
                MessageBox.Show(this, r.Message, "Cloud sync", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        /// <summary>Reports a finished background cloud operation on the UI thread.</summary>
        private void ShowAsync(SyncResult r)
        {
            if (r == null) return;
            if (IsDisposed || !Visible)
            {
                app.Balloon(r.Ok ? "Notes synced" : "Sync failed", r.Message);
                return;
            }
            Show(r);
        }

        // --- guide --------------------------------------------------------

        private void BuildGuidePage(TabPage page)
        {
            RichTextBox text = new RichTextBox();
            text.SetBounds(8, 8, 572, 470);
            text.ReadOnly = true;
            text.BorderStyle = BorderStyle.None;
            text.BackColor = SystemColors.Control;
            text.DetectUrls = false;
            text.WordWrap = true;
            text.ScrollBars = RichTextBoxScrollBars.Vertical;
            text.Font = new Font("Segoe UI", 9F);
            text.Text = GuideForm.GuideBrief();
            text.Select(0, 0);
            page.Controls.Add(text);
        }
    }
}
