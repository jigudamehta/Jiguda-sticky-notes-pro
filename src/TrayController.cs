using System;
using System.Drawing;
using System.Windows.Forms;

namespace StickiesClone
{
    public class TrayController : IDisposable
    {
        private StickyApp app;
        private NotifyIcon icon;
        private Icon drawnIcon;
        private Timer clickTimer;
        private ContextMenuStrip trayMenu;

        public TrayController(StickyApp app)
        {
            this.app = app;

            drawnIcon = Theme.CreateIcon(Theme.Palette[0]);
            icon = new NotifyIcon();
            icon.Icon = drawnIcon;
            icon.Text = Brand.Name;
            icon.Visible = true;

            ContextMenuStrip m = new ContextMenuStrip();
            m.Font = new Font("Segoe UI", 9F);

            ToolStripMenuItem newNote = new ToolStripMenuItem("New note");
            newNote.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            newNote.ShortcutKeyDisplayString = "Ctrl+Alt+N";
            newNote.Click += delegate { app.NewNote(); };
            m.Items.Add(newNote);

            ToolStripMenuItem manage = new ToolStripMenuItem("Manage notes...");
            manage.ShortcutKeyDisplayString = "Ctrl+Alt+M";
            manage.Click += delegate { app.ShowManage(); };
            m.Items.Add(manage);

            m.Items.Add(new ToolStripSeparator());
            m.Items.Add("Show all notes", null, delegate { app.ShowAllNotes(); });
            m.Items.Add("Hide all notes", null, delegate { app.HideAllNotes(); });
            m.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem backupSync = new ToolStripMenuItem("Backup && sync...");
            backupSync.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            backupSync.Click += delegate { app.ShowBackupSync(null); };
            m.Items.Add(backupSync);

            ToolStripMenuItem sync = new ToolStripMenuItem("Sync now");
            sync.ShortcutKeyDisplayString = "Ctrl+Alt+S";
            sync.Click += delegate { app.SyncNowAsync(null); };
            m.Items.Add(sync);

            ToolStripMenuItem guide = new ToolStripMenuItem("Quick guide");
            guide.ShortcutKeyDisplayString = "Ctrl+Alt+G";
            guide.Click += delegate { app.ShowGuide(null); };
            m.Items.Add(guide);

            m.Items.Add(new ToolStripSeparator());
            m.Items.Add("Settings...", null, delegate { app.ShowSettings(null); });
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add("Exit", null, delegate { app.ExitApp(); });

            // Keep the menu ourselves: letting NotifyIcon show it on right
            // click conflicts with our left/double-click handling.
            trayMenu = m;

            // A NotifyIcon raises MouseClick for both buttons and a double
            // click also fires two single-click events. Right-click shows the
            // menu immediately; left-click is delayed so a double click can
            // be recognised as "new note".
            clickTimer = new Timer();
            clickTimer.Interval = Math.Max(200, SystemInformation.DoubleClickTime / 2);
            clickTimer.Tick += delegate
            {
                clickTimer.Stop();
                string action = app.Settings.TrayClickAction ?? "menu";
                if (action == "toggle") app.ToggleAllNotes();
                else if (action == "new") app.NewNote();
                else ShowMenu();
            };

            icon.MouseClick += delegate (object sender, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Right)
                {
                    clickTimer.Stop();
                    ShowMenu();
                    return;
                }
                if (e.Button != MouseButtons.Left) return;
                clickTimer.Stop();
                clickTimer.Start();
            };
            icon.MouseDoubleClick += delegate (object sender, MouseEventArgs e)
            {
                if (e.Button != MouseButtons.Left) return;
                clickTimer.Stop();
                app.NewNote();
            };
        }

        /// <summary>Opens the tray context menu at the cursor.</summary>
        private void ShowMenu()
        {
            try
            {
                if (trayMenu != null) trayMenu.Show(Cursor.Position);
            }
            catch (Exception ex)
            {
                Log.Write("Could not open the tray menu: " + ex.Message);
            }
        }

        public void Balloon(string title, string text)
        {
            try
            {
                icon.BalloonTipTitle = title;
                icon.BalloonTipText = text;
                icon.BalloonTipIcon = ToolTipIcon.Info;
                icon.ShowBalloonTip(3000);
            }
            catch { }
        }

        public void Dispose()
        {
            if (clickTimer != null)
            {
                clickTimer.Stop();
                clickTimer.Dispose();
                clickTimer = null;
            }
            if (icon != null)
            {
                icon.Visible = false;
                icon.Dispose();
                icon = null;
            }
            if (drawnIcon != null)
            {
                drawnIcon.Dispose();
                drawnIcon = null;
            }
        }
    }
}
