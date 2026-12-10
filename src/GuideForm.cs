using System;
using System.Drawing;
using System.Windows.Forms;

namespace StickiesClone
{
    /// <summary>A short built-in guide: the everyday actions, hotkeys and how
    /// backup and sync fit together.</summary>
    public class GuideForm : Form
    {
        private StickyApp app;

        public GuideForm(StickyApp app)
        {
            this.app = app;

            Text = "Quick guide — " + Brand.Name;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(620, 640);
            MinimumSize = new Size(480, 400);
            Font = new Font("Segoe UI", 9F);
            ShowInTaskbar = false;
            MinimizeBox = false;
            MaximizeBox = false;

            RichTextBox text = new RichTextBox();
            text.Dock = DockStyle.Fill;
            text.ReadOnly = true;
            text.BorderStyle = BorderStyle.None;
            text.BackColor = SystemColors.Window;
            text.DetectUrls = false;
            text.WordWrap = true;
            text.ScrollBars = RichTextBoxScrollBars.Vertical;
            text.Font = new Font("Segoe UI", 9F);
            text.Text = GuideText();
            text.Select(0, 0);
            Controls.Add(text);

            Panel bottom = new Panel();
            bottom.Dock = DockStyle.Bottom;
            bottom.Height = 46;
            bottom.Padding = new Padding(12, 9, 12, 9);

            // Buttons live in a right-aligned flow, so they stay inside the
            // panel at every window width (anchoring them before they had a
            // parent pushed them off the edge when the form was resized).
            FlowLayoutPanel actions = new FlowLayoutPanel();
            actions.Dock = DockStyle.Right;
            actions.AutoSize = true;
            actions.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            actions.FlowDirection = FlowDirection.LeftToRight;
            actions.WrapContents = false;
            actions.Padding = Padding.Empty;

            Button backup = new Button();
            backup.Text = "Backup && sync...";
            backup.Width = 118;
            backup.Height = 28;
            backup.Margin = new Padding(0, 0, 8, 0);
            backup.Click += delegate
            {
                Close();
                app.ShowBackupSync(null);
            };
            actions.Controls.Add(backup);

            Button close = new Button();
            close.Text = "Close";
            close.DialogResult = DialogResult.OK;
            close.Width = 90;
            close.Height = 28;
            close.Margin = Padding.Empty;
            close.Click += delegate { Close(); };
            actions.Controls.Add(close);

            bottom.Controls.Add(actions);

            Label hint = new Label();
            hint.Text = "Everything is saved automatically.";
            hint.ForeColor = Color.DimGray;
            hint.SetBounds(12, 15, 260, 20);
            bottom.Controls.Add(hint);

            Controls.Add(bottom);
            AcceptButton = close;
            CancelButton = close;
        }

        /// <summary>The short version shown inside the Backup &amp; sync window.</summary>
        internal static string GuideBrief()
        {
            return
                "THE SHORT VERSION\r\n" +
                "\r\n" +
                "Backups\r\n" +
                "  Back up now makes a complete copy of every note in one file.\r\n" +
                "  Restore... puts a copy back and takes a safety copy first.\r\n" +
                "  Automatic backups run on a timer (Settings > Automatic backups).\r\n" +
                "  Backups live in " + AppPaths.DefaultBackupDir + "\r\n" +
                "\r\n" +
                "Sync between PCs\r\n" +
                "  1. Put your notes in a folder that already syncs itself (OneDrive,\r\n" +
                "     Dropbox, Google Drive, a network share), or use a WebDAV server.\r\n" +
                "  2. Do the same on the second PC, then press Sync now on both.\r\n" +
                "  3. From then on, notes merge per note: new notes from either PC are\r\n" +
                "     kept, the newest edit wins, and a deleted note stays deleted.\r\n" +
                "  Upload / Download are one-way and ask first. Upload keeps the\r\n" +
                "  previous cloud copy as a .previous.xml file.\r\n" +
                "  The WebDAV password is encrypted for your Windows account only.\r\n" +
                "\r\n" +
                "Coming from Stickies 10.x\r\n" +
                "  Import from Stickies... reads the old database and copies every\r\n" +
                "  note with its text, formatting, colour and position. The old\r\n" +
                "  database is only read. Importing again skips notes already here,\r\n" +
                "  so it is safe to repeat.\r\n" +
                "\r\n" +
                "Everyday things\r\n" +
                "  New note Ctrl+Alt+N      Manage notes Ctrl+Alt+M\r\n" +
                "  Show/hide all Ctrl+Alt+H Back up now Ctrl+Alt+B\r\n" +
                "  Sync now Ctrl+Alt+S      This guide Ctrl+Alt+G\r\n" +
                "  Double-click a title bar to roll the note up or down.\r\n" +
                "  Select text and use B / I / U / S / bullet on the note toolbar.\r\n" +
                "  Paste an image (Ctrl+V) or click Image, then drag / resize / rotate.\r\n" +
                "  Notes start always on top; change it in Settings.\r\n" +
                "  Right-click a title bar for the full note menu, including Sleep.\r\n" +
                "  Sleep picks an amount (1, 2, 3, 4, 5, 6, 10, 12, 15, 20, 30, 45, 90),\r\n" +
                "  then minutes / hours / days / weeks / months / years.\r\n" +
                "  Manage notes has sections (Sleeping, Recurring, Closed, Calendar)\r\n" +
                "  and Section limits... controls how many each one lists.\r\n" +
                "  Install-JigudasStickies.exe installs on any PC; the Portable folder\r\n" +
                "  keeps all its data in one Data folder for a drive or cloud storage.\r\n" +
                "\r\n" +
                "Full details: tray menu > Quick guide.\r\n";
        }

        internal static string GuideText()
        {
            return
                "JIGUDA'S STICKIES — QUICK GUIDE\r\n" +
                "\r\n" +
                "EVERYDAY NOTES\r\n" +
                "  New note            Ctrl+Alt+N, tray double-click, or note menu > New note\r\n" +
                "  Manage notes        Ctrl+Alt+M, or the tray icon\r\n" +
                "  Move / resize       drag the title bar / drag any edge or corner\r\n" +
                "  Roll up or down     double-click the title bar (the note shrinks to its title)\r\n" +
                "  Full note menu      the ... button, right-click the title bar, or right-click in the text\r\n" +
                "  Always on top       note menu > Always on top (also right-click > Always on top)\r\n" +
                "  Colour, opacity     note menu > Colour / Transparency\r\n" +
                "  Lock contents       note menu > Lock contents\r\n" +
                "  Close note          note menu > Close note, or the X (files it under Closed)\r\n" +
                "  Formatting          select text, then B / I / U / S / bullet on the\r\n" +
                "                      toolbar under the title bar (Ctrl+Shift+S strike,\r\n" +
                "                      Ctrl+Shift+L bullet). Formatting stays in the RTF.\r\n" +
                "  Pictures            Ctrl+V an image into a note, or press Image on the\r\n" +
                "                      toolbar. Drag it to move, drag its bottom-right\r\n" +
                "                      corner to resize, and use Rotate / Remove.\r\n" +
                "  Always on top       notes start on top by default; Settings has a\r\n" +
                "                      'Keep notes always on top by default' checkbox.\r\n" +
                "\r\n" +
                "SLEEP AND ALARMS\r\n" +
                "  Sleep submenu       note menu > Sleep. Pick 1, 2, 3, 4, 5, 6, 10, 12,\r\n" +
                "                      15, 20, 30, 45 or 90, then minutes / hours / days /\r\n" +
                "                      weeks / months / years. Also Until tomorrow,\r\n" +
                "                      Recurring..., Custom..., Until alarm sounds, Wake now.\r\n" +
                "  A sleeping note disappears and comes back by itself. Its title shows the wake time.\r\n" +
                "  On wake you can trigger the alarm, play a sound and put the note on top.\r\n" +
                "  Alarm               note menu > Alarm... Choose a built-in sound (Dong is the default)\r\n" +
                "                      or Browse to any .wav file. Test plays it.\r\n" +
                "\r\n" +
                "HOTKEYS (global — they work from any program)\r\n" +
                "  Ctrl+Alt+N          new note\r\n" +
                "  Ctrl+Alt+M          manage notes\r\n" +
                "  Ctrl+Alt+H          show / hide all notes\r\n" +
                "  Ctrl+Alt+B          back up now\r\n" +
                "  Ctrl+Alt+S          sync now\r\n" +
                "  Ctrl+Alt+G          this guide\r\n" +
                "  If another program owns a Ctrl+Alt combination, the app quietly uses\r\n" +
                "  Ctrl+Shift+... and then Ctrl+Alt+Shift+... instead (see the log).\r\n" +
                "\r\n" +
                "BACKUP AND RESTORE\r\n" +
                "  Backup & sync > Backup tab. Back up now writes a complete copy of your notes;\r\n" +
                "  Restore... lists every copy, newest first. A safety copy is always taken\r\n" +
                "  before a restore, so a mistake can be undone.\r\n" +
                "  Automatic backups (every N minutes) are set in Settings.\r\n" +
                "\r\n" +
                "SYNC BETWEEN PCS\r\n" +
                "  Backup & sync > Cloud sync tab. Choose a folder that is already synced\r\n" +
                "  (OneDrive, Dropbox, Google Drive, a network share) or a WebDAV server\r\n" +
                "  (Nextcloud, ownCloud, Synology...). Then press Sync now.\r\n" +
                "  Sync is a real two-way merge per note: new notes from either PC are kept,\r\n" +
                "  the newest edit wins, and deletions stay deleted. Upload / Download are\r\n" +
                "  one-way escape hatches. It can also sync on a timer, at start and at exit.\r\n" +
                "  The WebDAV password is encrypted for your Windows account.\r\n" +
                "\r\n" +
                "MOVING FROM STICKIES\r\n" +
                "  Backup & sync > Import from Stickies... reads %APPDATA%\\Stickies\\stickies.db\r\n" +
                "  and copies every note (text, formatting, colour and position) into here.\r\n" +
                "  Running it again only imports notes that are not here yet.\r\n" +
                "\r\n" +
                "WHERE THINGS LIVE\r\n" +
                "  " + AppPaths.Root + "\r\n" +
                "  notes.xml, settings.xml, Backups\\ and Sounds\\ (built-in alarm sounds).\r\n" +
                "  In portable mode this is the Data folder beside JigudasStickies.exe.\r\n" +
                "\r\n" +
                "MANAGE NOTES\r\n" +
                "  Sections: All notes, Notes, Sleeping, Recurring, Closed, Calendar, Search.\r\n" +
                "  Each has a count, sorting and a preview. Right-click a note for actions\r\n" +
                "  (wake, close/restore, recurring, colour, print, save content, properties).\r\n" +
                "  Section limits... sets how many notes each section lists (0 = no limit).\r\n" +
                "  Closed notes stay saved and can be restored; they leave the desktop.\r\n" +
                "\r\n" +
                "PRINTING\r\n" +
                "  Ctrl+P in a note, or Print... on its menu, opens the print dialog.\r\n" +
                "  In Manage notes, Print... prints every selected note. Text wraps to\r\n" +
                "  the page and long notes continue on further pages.\r\n" +
                "\r\n" +
                "INSTALLING / PORTABLE\r\n" +
                "  Install-JigudasStickies.exe sets up the app on any PC: desktop icon,\r\n" +
                "  Start Menu, taskbar shortcut and optional Start with Windows.\r\n" +
                "  The Portable folder (or zip) keeps notes, settings and backups in its\r\n" +
                "  Data folder, so it can live on a USB drive or in Google Drive.\r\n";
        }
    }
}
