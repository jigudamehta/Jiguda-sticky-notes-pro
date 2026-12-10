using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace StickiesClone
{
    public class RestoreForm : Form
    {
        private StickyApp app;
        private ListView list;
        private Label info;
        private List<BackupInfo> items = new List<BackupInfo>();

        public RestoreForm(StickyApp app)
        {
            this.app = app;

            Text = "Backup and restore — " + Brand.Name;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(800, 470);
            MinimumSize = new Size(620, 340);
            Font = new Font("Segoe UI", 9F);
            ShowInTaskbar = false;

            info = new Label();
            info.Dock = DockStyle.Top;
            info.Height = 44;
            info.Padding = new Padding(10, 8, 10, 4);
            info.Text = "Backups are stored in: " + app.Backups.Dir;

            list = new ListView();
            list.Dock = DockStyle.Fill;
            list.View = View.Details;
            list.FullRowSelect = true;
            list.MultiSelect = false;
            list.HideSelection = false;
            list.Columns.Add("Date", 150);
            list.Columns.Add("Type", 120);
            list.Columns.Add("Size", 90);
            list.Columns.Add("File", 400);
            list.DoubleClick += delegate { RestoreSelected(); };

            // Selecting the newest backup up front means Restore is usable
            // straight away; the handle only exists once the form is shown.
            Shown += delegate { SelectFirst(); };

            Panel bottom = new Panel();
            bottom.Dock = DockStyle.Bottom;
            bottom.Height = 48;
            bottom.Padding = new Padding(10, 9, 10, 9);

            FlowLayoutPanel buttons = new FlowLayoutPanel();
            buttons.Dock = DockStyle.Right;
            buttons.Width = 610;
            buttons.FlowDirection = FlowDirection.RightToLeft;
            buttons.WrapContents = false;

            buttons.Controls.Add(MakeButton("Close", delegate { Close(); }));
            buttons.Controls.Add(MakeButton("Open folder", delegate { OpenFolder(); }));
            buttons.Controls.Add(MakeButton("Refresh", delegate { Reload(); }));
            buttons.Controls.Add(MakeButton("Delete", delegate { DeleteSelected(); }));
            buttons.Controls.Add(MakeButton("From file...", delegate { RestoreFromFile(); }));
            buttons.Controls.Add(MakeButton("Restore", delegate { RestoreSelected(); }));

            bottom.Controls.Add(buttons);

            Controls.Add(list);
            Controls.Add(bottom);
            Controls.Add(info);

            Reload();
        }

        private Button MakeButton(string text, EventHandler onClick)
        {
            Button b = new Button();
            b.Text = text;
            b.Width = 92;
            b.Height = 28;
            b.Margin = new Padding(4, 0, 0, 0);
            if (text == "Restore") b.Width = 82;
            if (text == "From file...") b.Width = 96;
            b.Click += onClick;
            return b;
        }

        private void Reload()
        {
            info.Text = "Backups are stored in: " + app.Backups.Dir;
            items = app.Backups.ListWithTimeout(3000);
            string note = null;
            if (items == null)
            {
                items = new List<BackupInfo>();
                note = "The backup folder did not answer in time. Is it online?";
            }
            else if (items.Count == 0)
            {
                note = "No backups yet.";
            }
            if (note != null) info.Text = info.Text + Environment.NewLine + note;
            list.BeginUpdate();
            list.Items.Clear();
            for (int i = 0; i < items.Count; i++)
            {
                BackupInfo b = items[i];
                ListViewItem it = new ListViewItem(b.When.ToString("dd MMM yyyy  HH:mm:ss"));
                it.SubItems.Add(b.KindLabel);
                it.SubItems.Add(FormatSize(b.Size));
                it.SubItems.Add(b.FileName);
                it.Tag = b;
                list.Items.Add(it);
            }
            list.EndUpdate();
            SelectFirst();
        }

        private void SelectFirst()
        {
            if (list == null || !list.IsHandleCreated) return;
            if (list.Items.Count == 0) return;
            if (list.SelectedItems.Count > 0) return;
            list.Items[0].Selected = true;
            list.Items[0].Focused = true;
            list.Select();
        }

        private string FormatSize(long bytes)
        {
            if (bytes < 1024) return bytes + " B";
            if (bytes < 1024 * 1024) return (bytes / 1024) + " KB";
            return (bytes / (1024.0 * 1024.0)).ToString("0.0") + " MB";
        }

        private BackupInfo Selected()
        {
            if (list.SelectedItems.Count == 0) return null;
            return list.SelectedItems[0].Tag as BackupInfo;
        }

        private void RestoreSelected()
        {
            if (list.SelectedItems.Count == 0) SelectFirst();
            BackupInfo b = Selected();
            if (b == null)
            {
                MessageBox.Show(this, "There are no backups to restore yet. Use \"Back up now\" first.",
                    "Restore");
                return;
            }
            RestorePath(b.FilePath);
        }

        private void RestoreFromFile()
        {
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Title = "Choose a " + Brand.Name + " backup";
                d.Filter = Brand.Name + " backup (*.xml)|*.xml|All files (*.*)|*.*";
                d.InitialDirectory = app.Backups.Dir;
                if (d.ShowDialog(this) == DialogResult.OK) RestorePath(d.FileName);
            }
        }

        private void RestorePath(string path)
        {
            if (!File.Exists(path))
            {
                MessageBox.Show(this, "That backup file no longer exists.", "Restore");
                Reload();
                return;
            }
            string msg = "Replace all current notes with this backup?\n\n" + Path.GetFileName(path) +
                         "\n\nA safety backup of the current notes is made first.";
            if (MessageBox.Show(this, msg, "Restore backup",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;

            try
            {
                app.RestoreBackup(path);
                MessageBox.Show(this, "Backup restored.", "Restore backup",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Restore failed: " + ex.Message, "Restore backup",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DeleteSelected()
        {
            BackupInfo b = Selected();
            if (b == null) return;
            if (MessageBox.Show(this, "Delete backup " + b.FileName + "?", "Backup",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            try
            {
                File.Delete(b.FilePath);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Could not delete: " + ex.Message, "Backup");
            }
            Reload();
        }

        private void OpenFolder()
        {
            try
            {
                Directory.CreateDirectory(app.Backups.Dir);
                Process.Start(new ProcessStartInfo("explorer.exe", "\"" + app.Backups.Dir + "\"")
                {
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Backup folder");
            }
        }
    }
}
