using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Printing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace StickiesClone
{
    /// <summary>
    /// Stickies-style manager: a section rail, a sortable note list, a live
    /// preview and a section-aware context menu. Each section can have its own
    /// "how many notes to show" limit (Settings > Section limits).
    /// </summary>
    public class ManageForm : Form
    {
        private StickyApp app;
        private TextBox search;
        private ListView list;
        private Label status;
        private Label header;
        private Label countLabel;
        private ComboBox sort;
        private RichTextBox preview;
        private Panel previewPaper;
        private Label previewTitle;
        private Label previewSub;
        private MonthCalendar calendar;
        private Panel rail;
        private List<Label> railItems = new List<Label>();

        private string section = "all";
        private string[] sections = { "all", "notes", "sleeping", "recurring", "closed", "calendar", "search" };
        private string[] sectionNames = { "All notes", "Notes", "Sleeping", "Recurring", "Closed", "Calendar", "Search" };
        private string[] railGlyphs = { "▤", "▣", "☾", "⟳", "✕", "▦", "⌕" };
        private bool loadingSort = false;

        public ManageForm(StickyApp app)
        {
            this.app = app;

            Text = Brand.Name + " — Manage notes";
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(1000, 620);
            MinimumSize = new Size(900, 460);
            Font = new Font("Segoe UI", 9F);
            ShowInTaskbar = true;

            // --- section rail ------------------------------------------------
            rail = new Panel();
            rail.Dock = DockStyle.Left;
            rail.Width = 106;
            rail.BackColor = Color.FromArgb(0, 102, 204);
            for (int i = 0; i < sections.Length; i++)
            {
                Label b = new Label();
                b.Text = railGlyphs[i] + "   " + sectionNames[i];
                b.ForeColor = Color.White;
                b.BackColor = Color.FromArgb(0, 102, 204);
                b.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
                b.TextAlign = ContentAlignment.MiddleLeft;
                b.Padding = new Padding(10, 0, 0, 0);
                b.Dock = DockStyle.Top;
                b.Height = 44;
                b.Cursor = Cursors.Hand;
                string captured = sections[i];
                b.Click += delegate { SelectSection(captured); };
                rail.Controls.Add(b);
                railItems.Add(b);
            }
            railItems.Reverse();
            for (int i = 0; i < railItems.Count; i++) rail.Controls.SetChildIndex(railItems[i], i);

            Panel content = new Panel();
            content.Dock = DockStyle.Fill;

            // --- top strip ---------------------------------------------------
            // Two columns: the title on the left, and sort/limits/search on
            // the right. A fixed-width right column means the search box can
            // never be pushed outside the window, however narrow it is.
            TableLayoutPanel top = new TableLayoutPanel();
            top.Dock = DockStyle.Top;
            top.Height = 78;
            top.BackColor = Color.White;
            top.ColumnCount = 2;
            top.RowCount = 1;
            top.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 544));
            top.Padding = Padding.Empty;

            Panel heading = new Panel();
            heading.Dock = DockStyle.Fill;
            heading.Margin = Padding.Empty;
            top.Controls.Add(heading, 0, 0);

            header = new Label();
            header.Font = new Font("Segoe UI", 20F);
            header.ForeColor = Color.FromArgb(32, 32, 32);
            header.AutoEllipsis = true;
            header.SetBounds(20, 10, 380, 34);
            heading.Controls.Add(header);

            countLabel = new Label();
            countLabel.ForeColor = Color.FromArgb(0, 102, 204);
            countLabel.AutoEllipsis = true;
            countLabel.SetBounds(22, 48, 380, 20);
            heading.Controls.Add(countLabel);

            heading.Resize += delegate
            {
                int width = Math.Max(80, heading.ClientSize.Width - 28);
                header.Width = width;
                countLabel.Width = width;
            };

            FlowLayoutPanel tools = new FlowLayoutPanel();
            tools.Dock = DockStyle.Fill;
            tools.Margin = Padding.Empty;
            tools.FlowDirection = FlowDirection.LeftToRight;
            tools.WrapContents = false;
            tools.Padding = new Padding(0, 46, 12, 0);
            top.Controls.Add(tools, 1, 0);

            sort = new ComboBox();
            sort.DropDownStyle = ComboBoxStyle.DropDownList;
            sort.Width = 240;
            sort.Height = 23;
            sort.Margin = new Padding(0, 0, 8, 0);
            sort.Items.Add("Title (a-z)");
            sort.Items.Add("Modified (newest at top)");
            sort.Items.Add("Wake date (soonest at top)");
            sort.Items.Add("Date closed (most recent at top)");
            sort.SelectedIndexChanged += delegate
            {
                if (!loadingSort) RefreshList();
            };
            tools.Controls.Add(sort);

            Button limits = new Button();
            limits.Text = "Section limits...";
            limits.Width = 130;
            limits.Height = 26;
            limits.Margin = new Padding(0, 0, 8, 0);
            limits.Click += delegate { EditLimits(); };
            tools.Controls.Add(limits);

            search = new TextBox();
            search.Width = 144;
            search.Height = 23;
            search.Margin = Padding.Empty;
            search.HandleCreated += delegate
            {
                // Grey "Search notes" hint inside the empty box.
                SendMessage(search.Handle, 0x1501, (IntPtr)1, "Search notes");
            };
            search.TextChanged += delegate
            {
                if (search.Text.Trim().Length > 0) SelectSection("search");
                RefreshList();
            };
            tools.Controls.Add(search);

            // --- note list ---------------------------------------------------
            calendar = new MonthCalendar();
            calendar.Dock = DockStyle.Top;
            calendar.Height = 232;
            calendar.Visible = false;
            calendar.DateSelected += delegate { RefreshList(); };

            list = new ListView();
            list.Dock = DockStyle.Fill;
            list.View = View.Details;
            list.FullRowSelect = true;
            list.MultiSelect = true;
            list.HideSelection = false;
            list.GridLines = false;
            list.Columns.Add("Note", 220);
            list.Columns.Add("Date", 140);
            list.Columns.Add("Alarm / sleep", 150);
            list.Columns.Add("Colour", 60);
            list.Resize += delegate { LayoutListColumns(); };
            list.DoubleClick += delegate { OpenSelected(); };
            list.KeyDown += delegate (object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter) { OpenSelected(); e.Handled = true; }
                if (e.KeyCode == Keys.Delete) { DeleteSelected(); e.Handled = true; }
            };
            list.MouseDown += delegate (object s, MouseEventArgs e)
            {
                if (e.Button != MouseButtons.Right) return;
                ListViewItem hit = list.GetItemAt(e.X, e.Y);
                if (hit != null && !hit.Selected)
                {
                    list.SelectedItems.Clear();
                    hit.Selected = true;
                }
                ShowContextMenu(list.PointToScreen(new Point(e.X, e.Y)));
            };
            list.SelectedIndexChanged += delegate { UpdatePreview(); };

            // --- preview -----------------------------------------------------
            Panel previewPanel = new Panel();
            previewPanel.Dock = DockStyle.Right;
            previewPanel.Width = 312;
            previewPanel.BackColor = Color.White;
            previewPanel.Padding = new Padding(12);

            Panel paper = new Panel();
            paper.Dock = DockStyle.Fill;
            paper.BackColor = Color.FromArgb(255, 249, 177);
            paper.Padding = new Padding(8, 8, 8, 8);
            previewPaper = paper;

            // Title, subtitle and text stacked in rows, so they cannot overlap.
            TableLayoutPanel stack = new TableLayoutPanel();
            stack.Dock = DockStyle.Fill;
            stack.ColumnCount = 1;
            stack.RowCount = 3;
            stack.Padding = Padding.Empty;
            stack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            stack.RowStyles.Add(new RowStyle(SizeType.Absolute, 60));
            stack.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            stack.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            paper.Controls.Add(stack);

            previewTitle = new Label();
            previewTitle.Font = new Font("Segoe UI", 16F, FontStyle.Bold);
            previewTitle.AutoEllipsis = true;
            previewTitle.Dock = DockStyle.Fill;
            previewTitle.Margin = Padding.Empty;
            stack.Controls.Add(previewTitle, 0, 0);

            previewSub = new Label();
            previewSub.ForeColor = Color.DimGray;
            previewSub.AutoEllipsis = true;
            previewSub.Dock = DockStyle.Fill;
            previewSub.Margin = Padding.Empty;
            stack.Controls.Add(previewSub, 0, 1);

            preview = new RichTextBox();
            preview.Dock = DockStyle.Fill;
            preview.ReadOnly = true;
            preview.BorderStyle = BorderStyle.None;
            preview.BackColor = Color.FromArgb(255, 249, 177);
            preview.Font = new Font("Segoe UI", 11F);
            preview.Margin = Padding.Empty;
            stack.Controls.Add(preview, 0, 2);

            previewPanel.Controls.Add(paper);

            // --- bottom buttons ---------------------------------------------
            Panel bottom = new Panel();
            bottom.Dock = DockStyle.Bottom;
            bottom.Height = 48;
            bottom.BackColor = Color.White;

            FlowLayoutPanel buttons = new FlowLayoutPanel();
            buttons.Dock = DockStyle.Fill;
            buttons.FlowDirection = FlowDirection.RightToLeft;
            buttons.WrapContents = false;
            buttons.Padding = new Padding(8, 8, 8, 8);
            buttons.Controls.Add(MakeButton("Close", delegate { Close(); }));
            buttons.Controls.Add(MakeButton("Settings", delegate { app.ShowSettings(this); }));
            buttons.Controls.Add(MakeButton("Restore...", delegate
            {
                using (RestoreForm f = new RestoreForm(app)) f.ShowDialog(this);
                RefreshList();
            }));
            buttons.Controls.Add(MakeButton("Backup & sync...", delegate { app.ShowBackupSync(this); }));
            buttons.Controls.Add(MakeButton("Backup now", delegate { app.BackupNow(true, null); }));
            buttons.Controls.Add(MakeButton("Sync now", delegate { app.SyncNowAsync(null); }));
            buttons.Controls.Add(MakeButton("Delete", delegate { DeleteSelected(); }));
            buttons.Controls.Add(MakeButton("Duplicate", delegate { DuplicateSelected(); }));
            buttons.Controls.Add(MakeButton("Open", delegate { OpenSelected(); }));
            buttons.Controls.Add(MakeButton("New", delegate { app.NewNote(); }));
            bottom.Controls.Add(buttons);

            status = new Label();
            status.Dock = DockStyle.Bottom;
            status.Height = 20;
            status.ForeColor = Color.DimGray;
            status.Padding = new Padding(12, 0, 0, 0);

            Panel listArea = new Panel();
            listArea.Dock = DockStyle.Fill;
            listArea.Controls.Add(list);
            listArea.Controls.Add(calendar);
            content.Controls.Add(listArea);
            content.Controls.Add(previewPanel);
            content.Controls.Add(status);
            content.Controls.Add(bottom);
            content.Controls.Add(top);

            Controls.Add(content);
            Controls.Add(rail);

            FormClosed += delegate { app.ManageClosed(this); };
            SelectSection("all");
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        /// <summary>Gives the title column the leftover width, so all four columns fit.</summary>
        private void LayoutListColumns()
        {
            if (list == null || list.Columns.Count < 4) return;
            int fixedWidth = list.Columns[1].Width + list.Columns[2].Width + list.Columns[3].Width;
            int noteWidth = list.ClientSize.Width - fixedWidth - SystemInformation.VerticalScrollBarWidth - 6;
            list.Columns[0].Width = Math.Max(140, noteWidth);
        }

        private Button MakeButton(string text, EventHandler onClick)
        {
            Button b = new Button();
            b.Text = text;
            // Size to the caption: a fixed 92 px clipped "Backup & sync...",
            // and ten of them did not fit inside a 900 px window (New and
            // Open were pushed off the left edge).
            b.AutoSize = true;
            b.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            b.MinimumSize = new Size(0, 28);
            // Show the "&" in "Backup & sync..." instead of treating it as an
            // accelerator key.
            b.UseMnemonic = false;
            b.Margin = new Padding(3, 0, 0, 0);
            b.Click += onClick;
            return b;
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.P))
            {
                PrintSelected();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void SelectSection(string name)
        {
            section = name;
            int index = Array.IndexOf(sections, name);
            for (int i = 0; i < railItems.Count; i++)
            {
                railItems[i].BackColor = i == index
                    ? Color.FromArgb(0, 72, 153) : Color.FromArgb(0, 102, 204);
            }
            header.Text = sectionNames[Math.Max(0, index)];
            calendar.Visible = name == "calendar";
            loadingSort = true;
            if (name == "sleeping") sort.SelectedIndex = 2;
            else if (name == "closed") sort.SelectedIndex = 3;
            else sort.SelectedIndex = 0;
            loadingSort = false;
            RefreshList();
        }

        private int LimitFor(string sectionName)
        {
            AppSettings s = app.Settings;
            if (sectionName == "notes" || sectionName == "all") return s.MaxActiveNotes;
            if (sectionName == "sleeping") return s.MaxSleepingNotes;
            if (sectionName == "recurring") return s.MaxRecurringNotes;
            if (sectionName == "closed") return s.MaxClosedNotes;
            if (sectionName == "calendar") return s.MaxCalendarNotes;
            return 0;
        }

        private string SortText
        {
            get { return sort.SelectedIndex < 0 ? "Title (a-z)" : (string)sort.SelectedItem; }
        }

        public void RefreshList()
        {
            if (list == null) return;
            string q = search.Text.Trim().ToLowerInvariant();
            DateTime day = calendar.SelectionStart.Date;

            List<Note> pool = new List<Note>();
            for (int i = 0; i < app.Store.Notes.Count; i++)
            {
                Note n = app.Store.Notes[i];
                if (!InSection(n, day)) continue;
                string hay = (n.DisplayTitle + "\n" + n.PlainText).ToLowerInvariant();
                if (q.Length > 0 && hay.IndexOf(q) < 0) continue;
                pool.Add(n);
            }

            SortBy(pool);
            int total = pool.Count;
            int limit = LimitFor(section);
            if (limit > 0 && pool.Count > limit) pool.RemoveRange(limit, pool.Count - limit);

            list.BeginUpdate();
            list.Items.Clear();
            for (int i = 0; i < pool.Count; i++)
            {
                Note n = pool[i];
                ListViewItem it = new ListViewItem(n.DisplayTitle);
                it.SubItems.Add(DateFor(n).ToString("dd MMM yyyy  HH:mm"));
                it.SubItems.Add(SubtitleFor(n));
                it.SubItems.Add(ColourName(n.Colour));
                it.BackColor = Color.FromArgb(n.Colour);
                it.ForeColor = Theme.TextOn(Color.FromArgb(n.Colour));
                it.Tag = n;
                list.Items.Add(it);
            }
            if (list.Items.Count > 0)
            {
                list.Items[0].Selected = true;
                list.Select();
            }
            list.EndUpdate();

            countLabel.Text = "Count: " + total;
            status.Text = limit > 0 && total > limit
                ? string.Format("Showing {0} of {1} notes (section limit {2})", list.Items.Count, total, limit)
                : (total == 1 ? "1 note" : total + " notes");
            UpdatePreview();
        }

        private bool InSection(Note n, DateTime day)
        {
            if (section == "search") return true;
            if (section == "closed") return n.Closed;
            if (n.Closed) return false;
            if (section == "sleeping") return n.IsSleeping;
            if (section == "recurring") return n.AlarmRepeat != "none";
            if (section == "calendar")
            {
                DateTime d = DateFor(n).Date;
                return d.Year == day.Year && d.Month == day.Month && d.Day == day.Day;
            }
            if (section == "notes") return !n.IsSleeping;
            return true; // all
        }

        private DateTime DateFor(Note n)
        {
            string s = SortText;
            if (s.StartsWith("Wake") && n.SleepUntil.HasValue) return n.SleepUntil.Value;
            if (s.StartsWith("Date closed") && n.ClosedAt != DateTime.MinValue) return n.ClosedAt;
            if (section == "closed" && n.ClosedAt != DateTime.MinValue) return n.ClosedAt;
            if (section == "sleeping" && n.SleepUntil.HasValue) return n.SleepUntil.Value;
            if (section == "calendar")
            {
                if (n.Closed && n.ClosedAt != DateTime.MinValue) return n.ClosedAt;
                if (n.SleepUntil.HasValue) return n.SleepUntil.Value;
                if (n.AlarmTime.HasValue) return n.AlarmTime.Value;
                return n.Modified;
            }
            return n.Modified;
        }

        private void SortBy(List<Note> notes)
        {
            string s = SortText;
            if (s.StartsWith("Modified")) notes.Sort(delegate (Note a, Note b) { return b.Modified.CompareTo(a.Modified); });
            else if (s.StartsWith("Wake")) notes.Sort(delegate (Note a, Note b)
            {
                DateTime x = a.SleepUntil.HasValue ? a.SleepUntil.Value : DateTime.MaxValue;
                DateTime y = b.SleepUntil.HasValue ? b.SleepUntil.Value : DateTime.MaxValue;
                return x.CompareTo(y);
            });
            else if (s.StartsWith("Date closed")) notes.Sort(delegate (Note a, Note b) { return b.ClosedAt.CompareTo(a.ClosedAt); });
            else notes.Sort(delegate (Note a, Note b) { return string.Compare(a.DisplayTitle, b.DisplayTitle, StringComparison.CurrentCultureIgnoreCase); });
        }

        private static string SubtitleFor(Note n)
        {
            if (n.Closed) return "Closed " + n.ClosedAt.ToString("dd MMM HH:mm");
            if (n.IsSleeping) return "Wake: " + n.SleepUntil.Value.ToString("dd MMM HH:mm");
            if (n.AlarmTime.HasValue)
                return n.AlarmTime.Value.ToString("dd MMM HH:mm") +
                    (n.AlarmRepeat != "none" ? "  (" + n.AlarmRepeat + ")" : "");
            return "";
        }

        private static string ColourName(int argb)
        {
            for (int i = 0; i < Theme.Palette.Length; i++)
            {
                if (Theme.Palette[i].ToArgb() == argb) return Theme.PaletteNames[i];
            }
            Color c = Color.FromArgb(argb);
            return string.Format("#{0:X2}{1:X2}{2:X2}", c.R, c.G, c.B);
        }

        private void UpdatePreview()
        {
            List<Note> sel = SelectedNotes();
            if (sel.Count == 0)
            {
                previewTitle.Text = "";
                previewSub.Text = "";
                preview.Clear();
                return;
            }
            Note n = sel[0];
            previewTitle.Text = n.DisplayTitle;
            previewSub.Text = SubtitleFor(n) +
                "\nModified " + n.Modified.ToString("d MMM yyyy HH:mm");
            try
            {
                // A note restored from an older profile can have no RTF, so
                // fall back to its plain text instead of showing an empty box.
                if (string.IsNullOrEmpty(n.Rtf)) preview.Text = n.PlainText;
                else preview.Rtf = n.Rtf;
            }
            catch { preview.Text = n.PlainText; }
            Color c = Color.FromArgb(n.Colour);
            previewPanelBackColour(c);
        }

        private void previewPanelBackColour(Color c)
        {
            // A light tint of the note colour keeps the preview recognisable
            // without losing contrast with the text.
            int r = (c.R + 255) / 2;
            int g = (c.G + 255) / 2;
            int b = (c.B + 255) / 2;
            Color tint = Color.FromArgb(r, g, b);
            preview.BackColor = tint;
            if (preview.Parent != null) preview.Parent.BackColor = tint;
            // The paper border around the preview belongs to the note too.
            if (previewPaper != null) previewPaper.BackColor = tint;
        }

        private List<Note> SelectedNotes()
        {
            List<Note> result = new List<Note>();
            for (int i = 0; i < list.SelectedItems.Count; i++)
            {
                Note n = list.SelectedItems[i].Tag as Note;
                if (n != null) result.Add(n);
            }
            return result;
        }

        // --- actions --------------------------------------------------------

        private void OpenSelected()
        {
            List<Note> sel = SelectedNotes();
            if (sel.Count == 0) return;
            app.ShowNote(sel[0]);
        }

        private void DuplicateSelected()
        {
            List<Note> sel = SelectedNotes();
            for (int i = 0; i < sel.Count; i++) app.DuplicateNote(sel[i]);
            RefreshList();
        }

        private void DeleteSelected()
        {
            List<Note> sel = SelectedNotes();
            if (sel.Count == 0) return;
            string msg = sel.Count == 1 ? "Delete this note?" : "Delete these " + sel.Count + " notes?";
            if (app.Ask(this, msg + "\n\nThey are removed for good and are not kept in the Closed list.",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            app.RemoveNotes(sel);
            RefreshList();
        }

        private void CloseSelected()
        {
            List<Note> sel = SelectedNotes();
            if (sel.Count == 0) return;
            if (app.Settings.ConfirmNoteClosure)
            {
                string msg = sel.Count == 1
                    ? "Close this note?"
                    : "Close these " + sel.Count + " notes?";
                if (app.Ask(this, msg + "\n\nThey are kept in Manage notes > Closed and can be restored later.",
                        MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;
            }
            app.CloseNotes(sel);
            RefreshList();
        }

        private void RestoreSelected()
        {
            List<Note> sel = SelectedNotes();
            for (int i = 0; i < sel.Count; i++) app.RestoreNote(sel[i]);
            RefreshList();
        }

        private void WakeSelected()
        {
            List<Note> sel = SelectedNotes();
            if (sel.Count == 0) return;
            // Shows only the chosen notes and works even when the notes were
            // started hidden or "show all" is off.
            app.WakeNotes(sel);
            RefreshList();
        }

        private void WakeCopySelected()
        {
            List<Note> sel = SelectedNotes();
            for (int i = 0; i < sel.Count; i++)
            {
                Note copy = app.Store.Duplicate(sel[i]);
                copy.SleepUntil = null;
                copy.Closed = false;
                copy.Touch();
            }
            app.SaveNow();
            RefreshList();
        }

        private void ToggleLockSelected()
        {
            List<Note> sel = SelectedNotes();
            if (sel.Count == 0) return;
            bool value = !sel[0].Locked;
            for (int i = 0; i < sel.Count; i++)
            {
                sel[i].Locked = value;
                sel[i].Touch();
            }
            app.SaveNow();
            RefreshList();
        }

        private void SetColour(int argb)
        {
            List<Note> sel = SelectedNotes();
            for (int i = 0; i < sel.Count; i++)
            {
                sel[i].Colour = argb;
                sel[i].Touch();
            }
            app.SaveNow();
            RefreshList();
        }

        private void SleepSelected()
        {
            List<Note> sel = SelectedNotes();
            if (sel.Count == 0) return;
            using (SleepForm f = new SleepForm(sel[0]))
            {
                if (f.ShowDialog(this) != DialogResult.OK) return;
            }
            // Multi-select: the dialog edits the first note, so give the rest
            // the same choice instead of silently leaving them awake.
            for (int i = 1; i < sel.Count; i++)
            {
                Note n = sel[i];
                n.SleepSoundOnWake = sel[0].SleepSoundOnWake;
                n.SleepTriggerAlarm = sel[0].SleepTriggerAlarm;
                n.SleepTopOnWake = sel[0].SleepTopOnWake;
                n.SleepType = sel[0].SleepType;
                n.SleepHours = sel[0].SleepHours;
                n.SleepMinutes = sel[0].SleepMinutes;
                if (n.SleepType == "alarm" && n.AlarmTime.HasValue && n.AlarmTime.Value > DateTime.Now)
                    n.SleepUntil = n.AlarmTime.Value;
                else
                    n.SleepUntil = sel[0].SleepUntil;
                n.Touch();
            }
            app.ApplySleepState();
            app.SaveNow();
            RefreshList();
        }

        private void RecurringSelected()
        {
            List<Note> sel = SelectedNotes();
            if (sel.Count == 0) return;
            using (RecurrenceForm f = new RecurrenceForm(sel[0]))
            {
                if (f.ShowDialog(this) != DialogResult.OK) return;
            }
            for (int i = 1; i < sel.Count; i++) app.CopyRecurrence(sel[0], sel[i]);
            app.SaveNow();
            RefreshList();
        }

        private void SaveContentSelected()
        {
            List<Note> sel = SelectedNotes();
            if (sel.Count == 0) return;
            using (SaveFileDialog d = new SaveFileDialog())
            {
                d.Filter = "Rich text (*.rtf)|*.rtf|Plain text (*.txt)|*.txt";
                d.FileName = SafeFileName(sel[0].DisplayTitle);
                if (d.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    if (d.FilterIndex == 1) File.WriteAllText(d.FileName, sel[0].Rtf);
                    else File.WriteAllText(d.FileName, sel[0].PlainText);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, ex.Message, "Save content", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        private static string SafeFileName(string text)
        {
            foreach (char c in Path.GetInvalidFileNameChars()) text = text.Replace(c, '_');
            return text.Length == 0 ? "note" : text;
        }

        private void PrintSelected()
        {
            List<Note> sel = SelectedNotes();
            if (sel.Count == 0) return;
            NotePrinter.Print(this, sel);
        }

        private void PropertiesSelected()
        {
            List<Note> sel = SelectedNotes();
            if (sel.Count == 0) return;
            Note n = sel[0];
            string s = string.Format(
                "Title: {0}\n\nCreated: {1}\nModified: {2}\nClosed: {3}\n" +
                "Alarm: {4}\nSleep until: {5}\nColour: {6}\n" +
                "Size: {7} x {8}\nCharacters: {9}\nID: {10}",
                n.DisplayTitle, n.Created.ToString("f"), n.Modified.ToString("f"),
                n.Closed ? n.ClosedAt.ToString("f") : "no",
                n.AlarmTime.HasValue ? n.AlarmTime.Value.ToString("f") : "none",
                n.SleepUntil.HasValue ? n.SleepUntil.Value.ToString("f") : "awake",
                ColourName(n.Colour), n.Width, n.Height,
                n.PlainText == null ? 0 : n.PlainText.Length, n.Id);
            MessageBox.Show(this, s, "Note properties", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void EditLimits()
        {
            using (SectionLimitsForm f = new SectionLimitsForm(app.Settings))
            {
                if (f.ShowDialog(this) != DialogResult.OK) return;
            }
            app.OnSettingsChanged();
            RefreshList();
        }

        // --- context menu ---------------------------------------------------

        private void ShowContextMenu(Point where)
        {
            List<Note> sel = SelectedNotes();
            if (sel.Count == 0) return;
            ContextMenuStrip m = new ContextMenuStrip();
            bool closed = section == "closed";
            bool sleeping = section == "sleeping";
            bool recurring = section == "recurring";

            // Sleep is the most used action, so it leads every menu.
            m.Items.Add("Sleep...", null, delegate { SleepSelected(); });
            if (closed)
            {
                m.Items.Add("Restore", null, delegate { RestoreSelected(); });
                m.Items.Add("Delete", null, delegate { DeleteSelected(); });
            }
            else
            {
                m.Items.Add("Open / Edit...", null, delegate { OpenSelected(); });
                m.Items.Add("Wake a copy", null, delegate { WakeCopySelected(); });
                if (sleeping || nIsSleeping(sel))
                    m.Items.Add("Wake permanently", null, delegate { WakeSelected(); });
                if (recurring)
                    m.Items.Add("Clear recurring", null, delegate { ClearRecurring(sel); });
            }
            m.Items.Add("Lock contents", null, delegate { ToggleLockSelected(); });
            ToolStripMenuItem print = new ToolStripMenuItem("Print...", null, delegate { PrintSelected(); });
            print.ShortcutKeyDisplayString = "Ctrl+P";
            m.Items.Add(print);
            m.Items.Add("Save content...", null, delegate { SaveContentSelected(); });
            m.Items.Add(new ToolStripSeparator());
            if (!closed)
            {
                m.Items.Add("Recurring...", null, delegate { RecurringSelected(); });
            }
            if (!closed) m.Items.Add("Close", null, delegate { CloseSelected(); });
            m.Items.Add("Duplicate", null, delegate { DuplicateSelected(); });

            ToolStripMenuItem colour = new ToolStripMenuItem("Set colour...");
            for (int i = 0; i < Theme.Palette.Length; i++)
            {
                int argb = Theme.Palette[i].ToArgb();
                string name = Theme.PaletteNames[i];
                colour.DropDownItems.Add(name, null, delegate { SetColour(argb); });
            }
            m.Items.Add(colour);
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add("Properties...", null, delegate { PropertiesSelected(); });
            m.Show(where);
        }

        private static bool nIsSleeping(List<Note> notes)
        {
            for (int i = 0; i < notes.Count; i++) if (notes[i].IsSleeping) return true;
            return false;
        }

        private void ClearRecurring(List<Note> notes)
        {
            for (int i = 0; i < notes.Count; i++)
            {
                notes[i].AlarmRepeat = "none";
                notes[i].AlarmTime = null;
                notes[i].Touch();
            }
            app.SaveNow();
            RefreshList();
        }
    }
}
