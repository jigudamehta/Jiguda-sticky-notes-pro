using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace StickiesClone
{
    public class NoteForm : Form
    {
        private int titleHeight = 30;
        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int WM_NCLBUTTONDBLCLK = 0xA3;
        private const int WM_NCHITTEST = 0x84;
        private const int WM_NCCALCSIZE = 0x83;
        private const int WM_NCLBUTTONUP = 0xA2;
        private const int WM_NCRBUTTONDOWN = 0xA4;
        private const int WM_NCRBUTTONUP = 0xA5;

        // The Sleep menu from Stickies 10.2a: amounts first, units second.
        internal static readonly int[] SleepAmounts = { 1, 2, 3, 4, 5, 6, 10, 12, 15, 20, 30, 45, 90 };
        internal static readonly string[] SleepUnits = { "minutes", "hours", "days", "weeks", "months", "years" };
        internal static readonly int[] SleepUnitMinutes = { 1, 60, 1440, 10080, 43200, 525600 };
        private const int WM_MOUSEMOVE = 0x0200;
        private const int WM_LBUTTONUP = 0x0202;
        private const int WS_THICKFRAME = 0x00040000;
        private const int HTCLIENT = 1;
        private const int HTCAPTION = 2;

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        private StickyApp app;
        private Note note;

        private Panel titleBar;
        private Label titleLabel;
        private Label menuLabel;
        private ToolTip titleTip;
        private Label closeLabel;
        private Panel body;
        private RichTextBox editor;
        private Panel formatStrip;
        private bool layingOutStrip;
        private PictureBox selectedImage;
        private bool imageDragging;
        private bool imageResizing;
        private Point imageDragStart;
        private Rectangle imageDragBounds;

        private ContextMenuStrip menu;
        private ToolStripMenuItem topItem;
        private ToolStripMenuItem rollItem;
        private ToolStripMenuItem lockItem;
        private ToolStripMenuItem wakeItem;
        private ToolStripMenuItem sleepAlarmItem;
        private ToolStripMenuItem rotateImageItem;
        private ToolStripMenuItem removeImageItem;
        private ToolStripMenuItem dismissAlarmItem;
        private ToolStripMenuItem snoozeAlarmItem;
        private ToolStripMenuItem printItem;
        private DateTime lastRollToggle = DateTime.MinValue;
        private DateTime lastMenuOpen = DateTime.MinValue;

        private bool loading = true;
        private bool applyingRoll = false;
        private bool closingForReal = false;
        private bool resizing = false;
        private int resizeCode = 0;
        private Point resizeStartCursor;
        private Rectangle resizeStartBounds;
        private Color noteColour;

        public NoteForm(StickyApp app, Note note)
        {
            this.app = app;
            this.note = note;
            this.noteColour = Color.FromArgb(note.Colour);
            titleHeight = Math.Max(20, Math.Min(80, app.Settings.TitleHeight));

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            BackColor = noteColour;
            DoubleBuffered = true;
            AutoScaleMode = AutoScaleMode.None;
            KeyPreview = true;
            // Leave a thin exposed strip so the form itself receives
            // WM_NCHITTEST and edge/corner resizing works.
            Padding = new Padding(4, 0, 4, 4);

            int w = Math.Max(180, note.Width);
            int h = Math.Max(90, note.Height);
            int x = note.X;
            int y = note.Y;
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            if (app.Settings.PreventOffscreen)
            {
                if (x < wa.Left - 50 || x > wa.Right - 100) x = wa.Left + 120;
                if (y < wa.Top - 20 || y > wa.Bottom - 80) y = wa.Top + 120;
            }
            SetBounds(x, y, w, h);

            Opacity = Clamp(note.Opacity, 0.25, 1.0);
            TopMost = note.TopMost && !app.DialogOpen;

            // Body first, then the title bar, so docking reserves the top strip.
            body = new Panel();
            body.Dock = DockStyle.Fill;
            body.BackColor = noteColour;
            body.Padding = new Padding(10, 8, 10, 10);

            editor = new RichTextBox();
            editor.Dock = DockStyle.Fill;
            editor.BorderStyle = BorderStyle.None;
            editor.BackColor = noteColour;
            editor.ForeColor = Theme.TextOn(noteColour);
            editor.Font = new Font("Segoe UI", 10F);
            editor.DetectUrls = true;
            editor.ScrollBars = RichTextBoxScrollBars.Vertical;
            editor.AcceptsTab = true;
            editor.HideSelection = false;
            editor.ReadOnly = note.Locked;
            editor.LinkClicked += EditorLinkClicked;
            editor.TextChanged += EditorTextChanged;
            editor.KeyDown += EditorKeyDown;
            editor.KeyUp += EditorKeyUp;
            editor.Enter += delegate { if (app.Settings.OpaqueWhenEditing) Opacity = 1.0; };
            editor.Leave += delegate
            {
                if (app.Settings.SnapBackTransparent) Opacity = Clamp(note.Opacity, 0.25, 1.0);
                else if (app.Settings.OpaqueWhenEditing) Opacity = 1.0;
            };
            body.Controls.Add(editor);

            BuildFormatStrip();
            body.Controls.Add(formatStrip);

            // Pictures are separate objects on the note, so they can be moved,
            // resized and rotated after being pasted.
            for (int i = 0; i < note.Images.Count; i++) AddImageControl(note.Images[i]);

            titleBar = new Panel();
            titleBar.Dock = DockStyle.Top;
            titleBar.Height = titleHeight;
            titleBar.BackColor = Theme.Darken(noteColour, 0.93);
            titleBar.Cursor = Cursors.SizeAll;
            titleBar.MouseDown += TitleMouseDown;
            titleBar.MouseUp += TitleMouseUp;
            titleBar.MouseDoubleClick += delegate { ToggleRoll(); };

            closeLabel = new Label();
            closeLabel.Text = "X";
            closeLabel.TextAlign = ContentAlignment.MiddleCenter;
            closeLabel.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            closeLabel.Cursor = Cursors.Hand;
            closeLabel.ForeColor = Theme.TextOn(noteColour);
            closeLabel.Click += delegate { app.RequestCloseNote(note, this); };
            closeLabel.MouseEnter += delegate { closeLabel.BackColor = Color.FromArgb(220, 90, 80); closeLabel.ForeColor = Color.White; };
            closeLabel.MouseLeave += delegate { closeLabel.BackColor = Color.Transparent; closeLabel.ForeColor = Theme.TextOn(noteColour); };

            menuLabel = new Label();
            menuLabel.Text = "...";
            menuLabel.TextAlign = ContentAlignment.MiddleCenter;
            menuLabel.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            menuLabel.Cursor = Cursors.Hand;
            menuLabel.ForeColor = Theme.TextOn(noteColour);
            menuLabel.Click += delegate { ShowNoteMenu(); };

            titleLabel = new Label();
            titleLabel.TextAlign = ContentAlignment.MiddleLeft;
            titleLabel.AutoEllipsis = true;
            titleLabel.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            titleLabel.ForeColor = Theme.TextOn(noteColour);
            titleLabel.Cursor = Cursors.SizeAll;
            titleLabel.MouseDown += TitleMouseDown;
            titleLabel.MouseUp += TitleMouseUp;
            titleLabel.MouseDoubleClick += delegate { ToggleRoll(); };

            titleBar.Controls.Add(titleLabel);
            titleBar.Controls.Add(menuLabel);
            titleBar.Controls.Add(closeLabel);
            // Right-click anywhere on the title bar, including its labels.
            titleLabel.MouseUp += TitlePartMouseUp;
            menuLabel.MouseUp += TitlePartMouseUp;
            closeLabel.MouseUp += TitlePartMouseUp;
            titleBar.Resize += delegate { LayoutTitleBar(); };

            Controls.Add(body);
            Controls.Add(titleBar);

            BuildMenu();
            LayoutTitleBar();

            // The full note menu is also the text area's right-click menu,
            // as in Stickies.
            editor.ContextMenuStrip = menu;

            if (!string.IsNullOrEmpty(note.Rtf))
            {
                try { editor.Rtf = note.Rtf; }
                catch { editor.Text = note.PlainText; }
            }
            else
            {
                editor.Text = note.PlainText;
            }

            loading = false;
            UpdateScrollBars();

            if (note.Rolled) ApplyRoll();
            UpdateTitle();
        }

        // --- text formatting ------------------------------------------------

        private void BuildFormatStrip()
        {
            FlowLayoutPanel strip = new FlowLayoutPanel();
            strip.Dock = DockStyle.Top;
            strip.Height = 30;
            strip.FlowDirection = FlowDirection.LeftToRight;
            // On a narrow note the buttons wrap onto a second row instead of
            // being cut off at the window edge (Image/Rotate/Remove used to be
            // unreachable on a standard-width note).
            strip.WrapContents = true;
            strip.Margin = Padding.Empty;
            strip.Padding = new Padding(2, 2, 2, 1);
            strip.BackColor = Theme.Darken(noteColour, 0.96);

            Color text = Theme.TextOn(noteColour);
            strip.Controls.Add(ToolButton("B", new Font("Segoe UI", 9F, FontStyle.Bold), 25, text,
                delegate { ToggleStyle(FontStyle.Bold); }));
            strip.Controls.Add(ToolButton("I", new Font("Segoe UI", 9F, FontStyle.Italic), 25, text,
                delegate { ToggleStyle(FontStyle.Italic); }));
            strip.Controls.Add(ToolButton("U", new Font("Segoe UI", 9F, FontStyle.Underline), 25, text,
                delegate { ToggleStyle(FontStyle.Underline); }));
            strip.Controls.Add(ToolButton("S", new Font("Segoe UI", 9F, FontStyle.Strikeout), 25, text,
                delegate { ToggleStyle(FontStyle.Strikeout); }));
            strip.Controls.Add(ToolButton("≡", new Font("Segoe UI", 12F), 26, text,
                delegate { ToggleBullet(); }));
            strip.Controls.Add(ToolButton("L", new Font("Segoe UI", 8F), 22, text,
                delegate { SetAlignment(HorizontalAlignment.Left); }));
            strip.Controls.Add(ToolButton("C", new Font("Segoe UI", 8F), 22, text,
                delegate { SetAlignment(HorizontalAlignment.Center); }));
            strip.Controls.Add(ToolButton("R", new Font("Segoe UI", 8F), 22, text,
                delegate { SetAlignment(HorizontalAlignment.Right); }));
            strip.Controls.Add(ToolButton("A", new Font("Segoe UI", 8F), 22, text,
                delegate { SetTextColour(); }));
            strip.Controls.Add(ToolButton("H", new Font("Segoe UI", 8F), 22, text,
                delegate { SetHighlight(); }));
            strip.Controls.Add(ToolButton("Image", new Font("Segoe UI", 8F), 52, text,
                delegate { PasteImage(); }));
            strip.Controls.Add(ToolButton("Rotate", new Font("Segoe UI", 8F), 54, text,
                delegate { RotateSelected(); }));
            strip.Controls.Add(ToolButton("Remove", new Font("Segoe UI", 8F), 58, text,
                delegate { RemoveSelected(); }));

            formatStrip = strip;
            strip.SizeChanged += delegate { LayoutFormatStrip(); };
        }

        /// <summary>Grows the format strip when its buttons need more than one row.</summary>
        private void LayoutFormatStrip()
        {
            FlowLayoutPanel strip = formatStrip as FlowLayoutPanel;
            if (strip == null || layingOutStrip) return;
            int usable = strip.ClientSize.Width - strip.Padding.Horizontal;
            if (usable <= 0) return;

            int rowWidth = 0;
            int rows = 1;
            for (int i = 0; i < strip.Controls.Count; i++)
            {
                Control c = strip.Controls[i];
                int w = c.Width + c.Margin.Horizontal;
                if (rowWidth > 0 && rowWidth + w > usable)
                {
                    rows++;
                    rowWidth = 0;
                }
                rowWidth += w;
            }

            int height = strip.Padding.Vertical + rows * 25 + 2;
            if (rows > 4) height = strip.Padding.Vertical + 4 * 25 + 2;
            if (strip.Height == height) return;
            layingOutStrip = true;
            try { strip.Height = height; }
            finally { layingOutStrip = false; }
        }

        private static Button ToolButton(string text, Font font, int width, Color fore, EventHandler onClick)
        {
            Button b = new Button();
            b.Text = text;
            b.Font = font;
            b.Width = width;
            b.Height = 23;
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.BackColor = Color.Transparent;
            b.ForeColor = fore;
            b.Margin = new Padding(1, 0, 1, 0);
            b.Padding = Padding.Empty;
            b.Click += onClick;
            return b;
        }

        private void ToggleStyle(FontStyle style)
        {
            Font f = editor.SelectionFont;
            if (f == null) return;
            FontStyle fs = f.Style;
            if ((fs & style) != 0) fs &= ~style;
            else fs |= style;
            editor.SelectionFont = new Font(f.FontFamily, f.Size, fs, f.Unit);
            editor.Focus();
        }

        private void ToggleBullet()
        {
            editor.SelectionBullet = !editor.SelectionBullet;
            editor.Focus();
        }

        private void SetAlignment(HorizontalAlignment value)
        {
            editor.SelectionAlignment = value;
            editor.Focus();
        }

        private void SetTextColour()
        {
            using (ColorDialog d = new ColorDialog())
            {
                d.Color = editor.SelectionColor;
                if (d.ShowDialog(this) != DialogResult.OK) return;
                editor.SelectionColor = d.Color;
                editor.Focus();
            }
        }

        private void SetHighlight()
        {
            using (ColorDialog d = new ColorDialog())
            {
                d.Color = editor.SelectionBackColor;
                if (d.ShowDialog(this) != DialogResult.OK) return;
                editor.SelectionBackColor = d.Color;
                editor.Focus();
            }
        }

        private void EditorKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.V)
            {
                bool hasImage = false;
                try { hasImage = Clipboard.ContainsImage(); }
                catch { }
                if (hasImage)
                {
                    e.Handled = true;
                    PasteImage();
                    return;
                }
            }
            if (e.Control && !e.Shift && !e.Alt)
            {
                if (e.KeyCode == Keys.B) { e.Handled = true; ToggleStyle(FontStyle.Bold); return; }
                if (e.KeyCode == Keys.I) { e.Handled = true; ToggleStyle(FontStyle.Italic); return; }
                if (e.KeyCode == Keys.U) { e.Handled = true; ToggleStyle(FontStyle.Underline); return; }
            }
            if (e.Control && e.Shift && e.KeyCode == Keys.S)
            {
                e.Handled = true;
                ToggleStyle(FontStyle.Strikeout);
                return;
            }
            if (e.Control && e.Shift && e.KeyCode == Keys.L)
            {
                e.Handled = true;
                ToggleBullet();
                return;
            }
            if (e.KeyCode == Keys.Enter && !e.Shift)
            {
                string line = CurrentLineBeforeCaret();
                int n = NumberedPrefix(line);
                if (n > 0)
                {
                    e.Handled = true;
                    editor.SelectedText = "\r\n" + (n + 1) + ". ";
                }
            }
        }

        private void EditorKeyUp(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space) ApplyAutoList();
            else if (e.KeyCode == Keys.Oemplus) CalculateCurrentLine();
        }

        private string CurrentLineBeforeCaret()
        {
            int start = editor.GetFirstCharIndexOfCurrentLine();
            int pos = editor.SelectionStart;
            if (pos <= start || pos > editor.TextLength) return "";
            return editor.Text.Substring(start, pos - start);
        }

        private static int NumberedPrefix(string line)
        {
            int i = 0;
            while (i < line.Length && char.IsDigit(line[i])) i++;
            if (i == 0 || i + 1 >= line.Length) return -1;
            if (line[i] != '.' || line[i + 1] != ' ') return -1;
            int n;
            return int.TryParse(line.Substring(0, i), out n) ? n : -1;
        }

        /// <summary>"- " becomes a bullet, "1) " becomes a numbered item.</summary>
        private void ApplyAutoList()
        {
            string line = CurrentLineBeforeCaret();
            if (line == "- ")
            {
                int start = editor.GetFirstCharIndexOfCurrentLine();
                int pos = editor.SelectionStart;
                editor.Select(start, 2);
                editor.SelectedText = "";
                editor.SelectionStart = start;
                editor.SelectionBullet = true;
                editor.SelectionStart = start;
            }
            else if (line.Length >= 3 && line[line.Length - 1] == ' ' &&
                     line[line.Length - 2] == ')')
            {
                int i = 0;
                while (i < line.Length - 2 && char.IsDigit(line[i])) i++;
                if (i > 0 && i == line.Length - 2)
                {
                    int start = editor.GetFirstCharIndexOfCurrentLine();
                    editor.Select(start, line.Length);
                    editor.SelectedText = line.Substring(0, i) + ". ";
                    editor.SelectionStart = start + i + 2;
                }
            }
            note.Rtf = editor.Rtf;
            note.PlainText = editor.Text;
            note.Touch();
            app.ScheduleSave();
        }

        /// <summary>Pressing "=" after an arithmetic expression appends the answer.</summary>
        private void CalculateCurrentLine()
        {
            string line = CurrentLineBeforeCaret();
            int eq = line.LastIndexOf('=');
            if (eq <= 0) return;
            string expression = line.Substring(0, eq).Trim();
            double value;
            if (!ExpressionEvaluator.TryEvaluate(expression, out value)) return;

            string answer = Math.Abs(value - Math.Round(value)) < 0.0000001
                ? Math.Round(value).ToString()
                : value.ToString("0.########", System.Globalization.CultureInfo.InvariantCulture);
            int start = editor.GetFirstCharIndexOfCurrentLine();
            editor.Select(start + eq, 1);
            editor.SelectedText = " = " + answer;
            editor.SelectionStart = start + eq + 3 + answer.Length;
        }

        // --- pictures -------------------------------------------------------

        private void PasteImage()
        {
            Image source = null;
            try { source = Clipboard.GetImage(); }
            catch { }
            if (source == null)
            {
                MessageBox.Show(this, "The clipboard does not contain an image.",
                    "Paste image", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string data;
            using (MemoryStream ms = new MemoryStream())
            {
                source.Save(ms, ImageFormat.Png);
                data = Convert.ToBase64String(ms.ToArray());
            }

            NoteImage img = new NoteImage();
            img.Data = data;
            double scale = Math.Min(1.0, Math.Min(240.0 / source.Width, 180.0 / source.Height));
            img.Width = Math.Max(32, (int)(source.Width * scale));
            img.Height = Math.Max(32, (int)(source.Height * scale));
            img.X = 20 + (note.Images.Count % 5) * 24;
            img.Y = 38 + (note.Images.Count % 5) * 24;
            note.Images.Add(img);
            SelectImage(AddImageControl(img));
            note.Touch();
            app.ScheduleSave();
        }

        private static Image LoadImage(NoteImage img)
        {
            byte[] bytes = Convert.FromBase64String(img.Data);
            Bitmap source;
            using (MemoryStream ms = new MemoryStream(bytes)) { source = new Bitmap(ms); }
            int angle = ((img.Rotation % 360) + 360) % 360;
            if (angle == 0) return source;

            Bitmap result = angle == 180 ? new Bitmap(source.Width, source.Height)
                                         : new Bitmap(source.Height, source.Width);
            using (Graphics g = Graphics.FromImage(result))
            {
                g.Clear(Color.Transparent);
                g.TranslateTransform(result.Width / 2, result.Height / 2);
                g.RotateTransform(angle);
                g.DrawImage(source, -source.Width / 2, -source.Height / 2);
            }
            source.Dispose();
            return result;
        }

        private PictureBox AddImageControl(NoteImage img)
        {
            PictureBox pb = new PictureBox();
            pb.Tag = img;
            pb.SizeMode = PictureBoxSizeMode.StretchImage;
            pb.BorderStyle = BorderStyle.None;
            pb.Location = new Point(img.X, img.Y);
            pb.Size = new Size(img.Width, img.Height);
            try { pb.Image = LoadImage(img); }
            catch (Exception ex) { Log.Write("Could not load a note picture: " + ex.Message); }
            pb.MouseDown += ImageMouseDown;
            pb.MouseMove += ImageMouseMove;
            pb.MouseUp += ImageMouseUp;
            body.Controls.Add(pb);
            pb.BringToFront();
            return pb;
        }

        private void SelectImage(PictureBox pb)
        {
            if (selectedImage != null && !selectedImage.IsDisposed)
                selectedImage.BorderStyle = BorderStyle.None;
            selectedImage = pb;
            if (selectedImage != null) selectedImage.BorderStyle = BorderStyle.FixedSingle;
        }

        private void ImageMouseDown(object sender, MouseEventArgs e)
        {
            PictureBox pb = (PictureBox)sender;
            SelectImage(pb);
            if (e.Button != MouseButtons.Left) return;
            imageDragStart = new Point(e.X, e.Y);
            imageDragBounds = pb.Bounds;
            imageResizing = e.X >= pb.Width - 12 && e.Y >= pb.Height - 12;
            imageDragging = !imageResizing;
        }

        private void ImageMouseMove(object sender, MouseEventArgs e)
        {
            PictureBox pb = (PictureBox)sender;
            if (!imageDragging && !imageResizing) return;
            int dx = e.X - imageDragStart.X;
            int dy = e.Y - imageDragStart.Y;
            if (imageResizing)
            {
                int w = Math.Max(32, Math.Min(imageDragBounds.Width + dx, body.ClientSize.Width - pb.Left));
                int h = Math.Max(32, Math.Min(imageDragBounds.Height + dy, body.ClientSize.Height - pb.Top));
                pb.Size = new Size(w, h);
            }
            else
            {
                int x = Math.Max(0, Math.Min(body.ClientSize.Width - pb.Width, imageDragBounds.X + dx));
                int y = Math.Max(34, Math.Min(body.ClientSize.Height - pb.Height, imageDragBounds.Y + dy));
                pb.Location = new Point(x, y);
            }
        }

        private void ImageMouseUp(object sender, MouseEventArgs e)
        {
            if (!imageDragging && !imageResizing) return;
            imageDragging = false;
            imageResizing = false;
            PictureBox pb = (PictureBox)sender;
            NoteImage img = (NoteImage)pb.Tag;
            img.X = pb.Left;
            img.Y = pb.Top;
            img.Width = pb.Width;
            img.Height = pb.Height;
            note.Touch();
            app.ScheduleSave();
        }

        private void RotateSelected()
        {
            if (selectedImage == null || selectedImage.IsDisposed) return;
            NoteImage img = (NoteImage)selectedImage.Tag;
            img.Rotation = (img.Rotation + 90) % 360;
            int w = img.Width;
            img.Width = img.Height;
            img.Height = w;
            Image old = selectedImage.Image;
            selectedImage.Image = LoadImage(img);
            if (old != null) old.Dispose();
            selectedImage.Size = new Size(img.Width, img.Height);
            note.Touch();
            app.ScheduleSave();
        }

        private void RemoveSelected()
        {
            if (selectedImage == null || selectedImage.IsDisposed) return;
            PictureBox pb = selectedImage;
            NoteImage img = (NoteImage)pb.Tag;
            note.Images.Remove(img);
            SelectImage(null);
            body.Controls.Remove(pb);
            if (pb.Image != null) pb.Image.Dispose();
            pb.Dispose();
            note.Touch();
            app.ScheduleSave();
        }

        private double Clamp(double v, double lo, double hi)
        {
            if (v < lo) return lo;
            if (v > hi) return hi;
            return v;
        }

        private void LayoutTitleBar()
        {
            if (titleBar == null || titleLabel == null) return;
            int w = titleBar.ClientSize.Width;
            closeLabel.SetBounds(w - 26, 0, 26, titleHeight);
            menuLabel.SetBounds(w - 52, 0, 26, titleHeight);
            // One line only: a long title ends in an ellipsis instead of
            // wrapping into a second row that the title bar cannot show.
            int line = Math.Min(titleHeight, titleLabel.Font.Height + 4);
            titleLabel.SetBounds(8, Math.Max(0, (titleHeight - line) / 2),
                Math.Max(20, w - 60), line);
        }

        private void BuildMenu()
        {
            menu = new ContextMenuStrip();
            menu.ShowImageMargin = true;

            menu.Items.Add("Rename title...", null, delegate { RenameTitle(); });
            menu.Items.Add("New note", null, delegate { app.NewNote(); });
            menu.Items.Add("Manage notes...", null, delegate { app.ShowManage(); });
            menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem colourItem = new ToolStripMenuItem("Colour");
            for (int i = 0; i < Theme.Palette.Length; i++)
            {
                Color c = Theme.Palette[i];
                ToolStripMenuItem mi = new ToolStripMenuItem(Theme.PaletteNames[i]);
                mi.Image = Theme.ColourSwatch(c, 16);
                mi.Click += delegate { SetColour(c); };
                colourItem.DropDownItems.Add(mi);
            }
            menu.Items.Add(colourItem);

            ToolStripMenuItem alphaItem = new ToolStripMenuItem("Transparency");
            int[] steps = new int[] { 100, 90, 80, 70, 60, 50 };
            for (int i = 0; i < steps.Length; i++)
            {
                int pct = steps[i];
                ToolStripMenuItem mi = new ToolStripMenuItem(pct + "%");
                mi.Click += delegate
                {
                    note.Opacity = pct / 100.0;
                    note.Touch();
                    Opacity = note.Opacity;
                    app.ScheduleSave();
                };
                alphaItem.DropDownItems.Add(mi);
            }
            menu.Items.Add(alphaItem);

            topItem = new ToolStripMenuItem("Always on top");
            topItem.CheckOnClick = true;
            topItem.Click += delegate
            {
                note.TopMost = topItem.Checked;
                note.TopMostSet = true;
                note.Touch();
                TopMost = note.TopMost;
                app.ScheduleSave();
            };
            menu.Items.Add(topItem);

            rollItem = new ToolStripMenuItem("Roll up");
            rollItem.CheckOnClick = true;
            rollItem.Click += delegate
            {
                note.Rolled = rollItem.Checked;
                ApplyRoll();
                app.ScheduleSave();
            };
            menu.Items.Add(rollItem);

            lockItem = new ToolStripMenuItem("Lock contents");
            lockItem.CheckOnClick = true;
            lockItem.Click += delegate
            {
                note.Locked = lockItem.Checked;
                note.Touch();
                editor.ReadOnly = note.Locked;
                UpdateTitle();
                app.ScheduleSave();
            };
            menu.Items.Add(lockItem);

            // Formatting is also in the menu, so it is reachable from a
            // right-click on the title bar without using the toolbar.
            ToolStripMenuItem formatItem = new ToolStripMenuItem("Format");
            formatItem.DropDownItems.Add("Bold", null, delegate { ToggleStyle(FontStyle.Bold); });
            formatItem.DropDownItems.Add("Italic", null, delegate { ToggleStyle(FontStyle.Italic); });
            formatItem.DropDownItems.Add("Underline", null, delegate { ToggleStyle(FontStyle.Underline); });
            formatItem.DropDownItems.Add("Strike-through", null, delegate { ToggleStyle(FontStyle.Strikeout); });
            formatItem.DropDownItems.Add("Bullet list", null, delegate { ToggleBullet(); });
            formatItem.DropDownItems.Add(new ToolStripSeparator());
            formatItem.DropDownItems.Add("Align left", null, delegate { SetAlignment(HorizontalAlignment.Left); });
            formatItem.DropDownItems.Add("Align centre", null, delegate { SetAlignment(HorizontalAlignment.Center); });
            formatItem.DropDownItems.Add("Align right", null, delegate { SetAlignment(HorizontalAlignment.Right); });
            formatItem.DropDownItems.Add(new ToolStripSeparator());
            formatItem.DropDownItems.Add("Text colour...", null, delegate { SetTextColour(); });
            formatItem.DropDownItems.Add("Highlight colour...", null, delegate { SetHighlight(); });
            menu.Items.Add(formatItem);

            rotateImageItem = new ToolStripMenuItem("Rotate image");
            rotateImageItem.Click += delegate { RotateSelected(); };
            removeImageItem = new ToolStripMenuItem("Remove image");
            removeImageItem.Click += delegate { RemoveSelected(); };
            ToolStripMenuItem imageItem = new ToolStripMenuItem("Picture");
            imageItem.DropDownItems.Add("Paste image", null, delegate { PasteImage(); });
            imageItem.DropDownItems.Add(rotateImageItem);
            imageItem.DropDownItems.Add(removeImageItem);
            menu.Items.Add(imageItem);

            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Duplicate note", null, delegate { app.DuplicateNote(note); });
            dismissAlarmItem = new ToolStripMenuItem("Dismiss alarm");
            dismissAlarmItem.Click += delegate { app.DismissAlarm(note); };
            menu.Items.Add(dismissAlarmItem);

            snoozeAlarmItem = new ToolStripMenuItem("Snooze");
            snoozeAlarmItem.DropDownItems.Add("5 minutes", null, delegate { app.AlarmSnooze(note, 5); });
            snoozeAlarmItem.DropDownItems.Add("15 minutes", null, delegate { app.AlarmSnooze(note, 15); });
            snoozeAlarmItem.DropDownItems.Add("1 hour", null, delegate { app.AlarmSnooze(note, 60); });
            menu.Items.Add(snoozeAlarmItem);
            menu.Items.Add("Alarm / recurring...", null, delegate { EditAlarm(); });

            ToolStripMenuItem sleep = new ToolStripMenuItem("Sleep");
            // Stickies' own layout: a list of amounts, each with a submenu of
            // units, then the special sleep commands.
            for (int a = 0; a < SleepAmounts.Length; a++)
            {
                int n = SleepAmounts[a];
                ToolStripMenuItem number = new ToolStripMenuItem(n.ToString());
                for (int u = 0; u < SleepUnits.Length; u++)
                {
                    int minutes = checked(n * SleepUnitMinutes[u]);
                    number.DropDownItems.Add(SleepUnits[u], null,
                        delegate { SleepForMinutes(minutes); });
                }
                sleep.DropDownItems.Add(number);
            }
            sleep.DropDownItems.Add(new ToolStripSeparator());

            sleep.DropDownItems.Add("Until tomorrow", null, delegate
            {
                DateTime when = DateTime.Today.AddDays(1)
                    .AddHours(Math.Max(0, Math.Min(23, app.Settings.WakeTomorrowHour)))
                    .AddMinutes(Math.Max(0, Math.Min(59, app.Settings.WakeTomorrowMinute)));
                SleepUntil(when, "until");
            });
            sleep.DropDownItems.Add("Recurring...", null, delegate { EditAlarm(); });
            sleep.DropDownItems.Add("Custom...", null, delegate { EditSleep(); });

            sleepAlarmItem = new ToolStripMenuItem("Until alarm sounds");
            sleepAlarmItem.Click += delegate
            {
                if (note.AlarmTime.HasValue && note.AlarmTime.Value > DateTime.Now)
                    SleepUntil(note.AlarmTime.Value, "alarm");
            };
            sleep.DropDownItems.Add(sleepAlarmItem);

            wakeItem = new ToolStripMenuItem("Wake now");
            wakeItem.Click += delegate
            {
                // ShowNote clears the sleep, marks the note as changed, shows
                // the window (even if all notes were hidden) and files the
                // change, so Wake now cannot leave the note invisible.
                app.ShowNote(note);
                RefreshFromNote();
                UpdateTitle();
            };
            sleep.DropDownItems.Add(wakeItem);

            sleep.DropDownOpening += delegate
            {
                sleepAlarmItem.Enabled = note.AlarmTime.HasValue && note.AlarmTime.Value > DateTime.Now;
                wakeItem.Enabled = note.IsSleeping;
                wakeItem.Text = note.IsSleeping && note.SleepUntil.HasValue
                    ? "Wake now  (until " + note.SleepUntil.Value.ToString("ddd d MMM HH:mm") + ")"
                    : "Wake now";
            };
            menu.Items.Add(sleep);
            // Sleep is the most used action, so keep it at the top.
            menu.Items.Remove(sleep);
            menu.Items.Insert(0, sleep);

            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Backup && sync...", null, delegate { app.ShowBackupSync(null); });
            menu.Items.Add("Quick guide", null, delegate { app.ShowGuide(this); });
            menu.Items.Add("Check spelling...", null, delegate { CheckSpelling(); });

            printItem = new ToolStripMenuItem("Print...");
            printItem.ShortcutKeyDisplayString = "Ctrl+P";
            printItem.Click += delegate { PrintNote(); };
            menu.Items.Add(printItem);

            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Close note", null, delegate { app.RequestCloseNote(note, this); });
            menu.Items.Add("Delete note", null, delegate { app.DeleteNote(note); });

            menu.Opening += delegate
            {
                topItem.Checked = note.TopMost;
                rollItem.Checked = note.Rolled;
                rollItem.Text = note.Rolled ? "Roll down" : "Roll up";
                lockItem.Checked = note.Locked;
                bool due = app.IsAlarmDue(note);
                dismissAlarmItem.Visible = due;
                snoozeAlarmItem.Visible = due;
                bool hasImage = selectedImage != null && !selectedImage.IsDisposed;
                rotateImageItem.Enabled = hasImage;
                removeImageItem.Enabled = hasImage;
            };
        }

        internal static int SleepMinutesFor(int amount, int unitIndex)
        {
            if (unitIndex < 0 || unitIndex >= SleepUnitMinutes.Length) return 0;
            return checked(amount * SleepUnitMinutes[unitIndex]);
        }

        /// <summary>Sleep for a fixed period, straight from the Sleep submenu.</summary>
        public void SleepForMinutes(int minutes)
        {
            if (minutes <= 0) return;
            note.SleepType = "for";
            note.SleepHours = minutes / 60;
            note.SleepMinutes = minutes % 60;
            SleepUntil(DateTime.Now.AddMinutes(minutes), "for");
        }

        private void SleepUntil(DateTime when, string type)
        {
            if (when <= DateTime.Now)
            {
                MessageBox.Show(this, "That time has already passed.", "Sleep note",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            note.SleepType = type;
            note.SleepUntil = when;
            note.Touch();
            app.ApplySleepState();
            app.ScheduleSave();
            app.RefreshManage();
            UpdateTitle();
        }

        private void ShowNoteMenu()
        {
            Point p = menuLabel.PointToScreen(new Point(0, menuLabel.Height));
            ShowNoteMenu(p);
        }

        private void ShowNoteMenu(Point screenPoint)
        {
            // A right-click on the client title bar and the non-client title
            // bar can both report the same click; only open once.
            if ((DateTime.Now - lastMenuOpen).TotalMilliseconds < 250) return;
            lastMenuOpen = DateTime.Now;
            menu.Show(screenPoint);
        }

        public void FocusEditor()
        {
            editor.Focus();
            editor.SelectionStart = editor.TextLength;
            editor.ScrollToCaret();
        }

        public Note Note
        {
            get { return note; }
        }

        public void RefreshFromNote()
        {
            loading = true;
            noteColour = Color.FromArgb(note.Colour);
            BackColor = noteColour;
            body.BackColor = noteColour;
            editor.BackColor = noteColour;
            editor.ForeColor = Theme.TextOn(noteColour);
            titleBar.BackColor = Theme.Darken(noteColour, 0.93);
            if (formatStrip != null)
            {
                formatStrip.BackColor = Theme.Darken(noteColour, 0.96);
                Color ui = Theme.TextOn(noteColour);
                for (int i = 0; i < formatStrip.Controls.Count; i++)
                    formatStrip.Controls[i].ForeColor = ui;
            }
            closeLabel.ForeColor = Theme.TextOn(noteColour);
            menuLabel.ForeColor = Theme.TextOn(noteColour);
            titleLabel.ForeColor = Theme.TextOn(noteColour);
            editor.ReadOnly = note.Locked;
            Opacity = Clamp(note.Opacity, 0.25, 1.0);
            TopMost = note.TopMost && !app.DialogOpen;
            if (!note.IsSleeping && Visible == false && !app.AllHidden) Show();
            loading = false;
            UpdateTitle();
            Invalidate(true);
        }

        private void SetColour(Color c)
        {
            note.Colour = c.ToArgb();
            note.Touch();
            RefreshFromNote();
            app.ScheduleSave();
        }

        private void EditorLinkClicked(object sender, LinkClickedEventArgs e)
        {
            try
            {
                string url = e.LinkText;
                if (url.IndexOf("://") < 0 && !url.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase))
                    url = "http://" + url;
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Could not open link: " + ex.Message, Brand.Name);
            }
        }

        private void EditorTextChanged(object sender, EventArgs e)
        {
            if (loading) return;
            note.Rtf = editor.Rtf;
            note.PlainText = editor.Text;
            note.Touch();
            UpdateTitle();
            UpdateScrollBars();
            app.ScheduleSave();
        }

        private void UpdateScrollBars()
        {
            try
            {
                Point end = editor.GetPositionFromCharIndex(editor.TextLength);
                bool overflow = end.Y + editor.Font.Height > editor.ClientSize.Height + 4;
                RichTextBoxScrollBars wanted = overflow
                    ? RichTextBoxScrollBars.ForcedVertical : RichTextBoxScrollBars.Vertical;
                if (editor.ScrollBars != wanted) editor.ScrollBars = wanted;
            }
            catch { }
        }

        private void UpdateTitle()
        {
            string prefix = note.Rolled ? "> " : "";
            if (note.IsSleeping && note.SleepUntil.HasValue)
                prefix = "zZ " + note.SleepUntil.Value.ToString("d MMM HH:mm") + "  ";
            string suffix = note.Locked ? "  [locked]" : "";
            string stamp = note.Modified.ToString("dd-MM-yy") + " - " + note.Modified.ToString("HH:mm");
            titleLabel.Text = prefix + note.DisplayTitle + "  " + stamp + suffix;
            if (titleTip == null) titleTip = new ToolTip();
            titleTip.SetToolTip(titleLabel, note.DisplayTitle);
        }

        private void TitleMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            if (note.Locked && app.Settings.LockPreventsMove) return;
            ReleaseCapture();
            SendMessage(Handle, WM_NCLBUTTONDOWN, (IntPtr)HTCAPTION, IntPtr.Zero);
        }

        private void TitleMouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right) ShowNoteMenu(Cursor.Position);
        }

        private void TitlePartMouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right) ShowNoteMenu(Cursor.Position);
        }

        /// <summary>
        /// Double-clicking an edge fits the note to its content: the text is
        /// measured at the current font and every picture is included.
        /// </summary>
        private void AutoSizeToContent()
        {
            if (note.Rolled)
            {
                note.Rolled = false;
                ApplyRoll();
            }

            int textWidth = 220;
            int textHeight = 80;
            try
            {
                using (Graphics g = CreateGraphics())
                {
                    float step = editor.Font.GetHeight(g) + 3;
                    string[] lines = (editor.Text ?? "").Replace("\r", "").Split('\n');
                    for (int i = 0; i < lines.Length; i++)
                    {
                        float lineWidth = g.MeasureString(lines[i], editor.Font).Width;
                        if (lineWidth > textWidth) textWidth = (int)Math.Ceiling(lineWidth);
                    }
                    textHeight = lines.Length * (int)Math.Ceiling(step);
                }
            }
            catch { }

            for (int i = 0; i < body.Controls.Count; i++)
            {
                PictureBox pb = body.Controls[i] as PictureBox;
                if (pb == null) continue;
                textWidth = Math.Max(textWidth, pb.Right + 30);
                textHeight = Math.Max(textHeight, pb.Bottom + 40);
            }

            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            int newWidth = Math.Max(220, Math.Min(wa.Width - 40, textWidth + 40));
            int newHeight = Math.Max(140, Math.Min(wa.Height - 60, textHeight + 90));
            int x = Math.Max(wa.Left, Math.Min(note.X, wa.Right - newWidth));
            int y = Math.Max(wa.Top, Math.Min(note.Y, wa.Bottom - newHeight));

            SetBounds(x, y, newWidth, newHeight);
            note.X = x;
            note.Y = y;
            note.Width = newWidth;
            note.Height = newHeight;
            note.UnrolledHeight = newHeight;
            note.Touch();
            app.ScheduleSave();
        }

        public void ToggleRoll()
        {
            // Both the child controls and WM_NCLBUTTONDBLCLK can report the same
            // double-click; only act once.
            if ((DateTime.Now - lastRollToggle).TotalMilliseconds < 250) return;
            lastRollToggle = DateTime.Now;

            note.Rolled = !note.Rolled;
            ApplyRoll();
            note.Touch();
            app.ScheduleSave();
        }

        private void ApplyRoll()
        {
            applyingRoll = true;
            if (note.Rolled)
            {
                if (Height > titleHeight) note.UnrolledHeight = Height;
                if (app.Settings.RolledDifferentPositions)
                {
                    note.X += 8;
                    note.Y += 8;
                    Left = note.X;
                    Top = note.Y;
                }
                MinimumSize = new Size(140, titleHeight);
                body.Visible = false;
                Height = titleHeight;
            }
            else
            {
                MinimumSize = new Size(170, 90);
                body.Visible = true;
                int h = note.UnrolledHeight;
                if (h < 90) h = 240;
                Height = h;
            }
            applyingRoll = false;
            UpdateTitle();
        }

        private void RenameTitle()
        {
            using (TextPrompt p = new TextPrompt("Rename note", "Title shown in the title bar:",
                note.CustomTitle ?? ""))
            {
                if (p.ShowDialog(this) != DialogResult.OK) return;
                note.CustomTitle = p.Value;
                note.Touch();
                app.ScheduleSave();
                app.RefreshManage();
                UpdateTitle();
            }
        }

        private void CheckSpelling()
        {
            HashSet<string> skipped = new HashSet<string>();
            int guard = 0;
            while (guard++ < 100)
            {
                List<WindowsSpellCheck.Issue> issues = WindowsSpellCheck.Check(editor.Text);
                WindowsSpellCheck.Issue issue = null;
                for (int i = 0; i < issues.Count; i++)
                {
                    if (!skipped.Contains(issues[i].Word)) { issue = issues[i]; break; }
                }
                if (issue == null)
                {
                    MessageBox.Show(this, "No spelling errors found.", Brand.Name,
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                try
                {
                    editor.Select(issue.Start, issue.Length);
                    editor.ScrollToCaret();
                }
                catch { }

                using (SpellingForm f = new SpellingForm(issue))
                {
                    if (f.ShowDialog(this) != DialogResult.OK) return;
                    if (f.Choice == "!ignore")
                    {
                        WindowsSpellCheck.Ignore(issue.Word);
                        skipped.Add(issue.Word);
                        continue;
                    }
                    if (f.Choice == "!skip")
                    {
                        skipped.Add(issue.Word);
                        continue;
                    }
                    editor.SelectedText = f.Choice;
                    note.Rtf = editor.Rtf;
                    note.PlainText = editor.Text;
                    note.Touch();
                    app.ScheduleSave();
                    UpdateTitle();
                }
            }
        }

        private void EditAlarm()
        {
            using (RecurrenceForm f = new RecurrenceForm(note, app.Settings))
            {
                if (f.ShowDialog(this) == DialogResult.OK)
                {
                    app.ScheduleSave();
                    app.RefreshManage();
                    UpdateTitle();
                }
            }
        }

        private void EditSleep()
        {
            using (SleepForm f = new SleepForm(note, app.Settings))
            {
                if (f.ShowDialog(this) == DialogResult.OK)
                {
                    note.Touch();
                    app.ApplySleepState();
                    app.ScheduleSave();
                    app.RefreshManage();
                }
            }
        }

        /// <summary>Prints this note (note menu and Ctrl+P).</summary>
        private void PrintNote()
        {
            if (note == null) return;

            // A topmost note would otherwise cover the print dialog.
            bool top = TopMost;
            try
            {
                if (top) TopMost = false;
                NotePrinter.Print(this, new List<Note> { note });
            }
            finally
            {
                if (top && !IsDisposed) TopMost = true;
            }
        }

        /// <summary>Ctrl+P is the standard print shortcut, including in the note text.</summary>
        internal static bool IsPrintShortcut(Keys keyData)
        {
            return keyData == (Keys.Control | Keys.P);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (IsPrintShortcut(keyData))
            {
                PrintNote();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        /// <summary>The Print... entry, for the UI smoke test.</summary>
        internal ToolStripMenuItem PrintMenuItem
        {
            get { return printItem; }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (loading || applyingRoll) return;
            note.Width = Width;
            if (!note.Rolled)
            {
                note.Height = Height;
                note.UnrolledHeight = Height;
            }
            app.ScheduleSave();
        }

        protected override void OnMove(EventArgs e)
        {
            base.OnMove(e);
            if (loading || applyingRoll || alarmTimer != null) return;
            note.X = Left;
            note.Y = Top;
            app.ScheduleSave();
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                // A sizing frame is what lets Windows run its resize loop for the
                // hit-test codes below; the borderless look is kept by forcing the
                // client area over the whole window (WM_NCCALCSIZE).
                cp.Style |= WS_THICKFRAME;
                return cp;
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_NCLBUTTONDBLCLK)
            {
                int code = m.WParam.ToInt32();
                if (code == HTCAPTION)
                {
                    string action = app.Settings.DoubleClickTitle;
                    if (action == "maximize")
                    {
                        WindowState = WindowState == FormWindowState.Maximized
                            ? FormWindowState.Normal : FormWindowState.Maximized;
                    }
                    else if (action != "none")
                    {
                        ToggleRoll();
                    }
                    return;
                }
                if (IsResizeCode(code))
                {
                    AutoSizeToContent();
                    return;
                }
            }

            if (m.Msg == WM_NCRBUTTONDOWN || m.Msg == WM_NCRBUTTONUP)
            {
                int code = m.WParam.ToInt32();
                if (code == HTCAPTION)
                {
                    ShowNoteMenu(Cursor.Position);
                    return;
                }
            }

            if (m.Msg == WM_NCCALCSIZE && m.WParam != IntPtr.Zero)
            {
                m.Result = IntPtr.Zero;
                return;
            }

            if (m.Msg == WM_NCHITTEST)
            {
                base.WndProc(ref m);
                if ((int)m.Result == HTCLIENT)
                {
                    // Use the coordinates Windows passes in, not Cursor.Position:
                    // during fast moves (and synthetic input) Cursor.Position lags.
                    long lp = m.LParam.ToInt64();
                    int sx = unchecked((short)(lp & 0xFFFF));
                    int sy = unchecked((short)((lp >> 16) & 0xFFFF));
                    m.Result = (IntPtr)HitTestCode(PointToClient(new Point(sx, sy)));
                }
                return;
            }

            // Windows' own sizing loop needs a real thick frame, so the edges are
            // resized here instead.
            if (m.Msg == WM_NCLBUTTONDOWN)
            {
                int code = m.WParam.ToInt32();
                if (IsResizeCode(code))
                {
                    BeginManualResize(code);
                    return;
                }
            }

            if (resizing)
            {
                if (m.Msg == WM_MOUSEMOVE)
                {
                    UpdateManualResize();
                    return;
                }
                if (m.Msg == WM_LBUTTONUP || m.Msg == WM_NCLBUTTONUP)
                {
                    EndManualResize();
                    return;
                }
            }

            base.WndProc(ref m);
        }

        private static bool IsResizeCode(int code)
        {
            return code == 10 || code == 11 || code == 12 || code == 13 ||
                   code == 14 || code == 15 || code == 16 || code == 17;
        }

        private int HitTestCode(Point p)
        {
            int edge = 7;
            int corner = 14;
            bool left = p.X < edge;
            bool right = p.X > ClientSize.Width - edge;
            bool top = !note.Rolled && p.Y < edge;
            bool bottom = !note.Rolled && p.Y > ClientSize.Height - edge;
            bool topLeft = p.X < corner && p.Y < corner && !note.Rolled;
            bool topRight = p.X > ClientSize.Width - corner && p.Y < corner && !note.Rolled;
            bool bottomLeft = p.X < corner && p.Y > ClientSize.Height - corner && !note.Rolled;
            bool bottomRight = p.X > ClientSize.Width - corner && p.Y > ClientSize.Height - corner && !note.Rolled;

            if (topLeft) return 13;
            if (topRight) return 14;
            if (bottomLeft) return 16;
            if (bottomRight) return 17;
            if (left) return 10;
            if (right) return 11;
            if (top) return 12;
            if (bottom) return 15;
            return HTCLIENT;
        }

        private void BeginManualResize(int code)
        {
            resizing = true;
            resizeCode = code;
            resizeStartCursor = Cursor.Position;
            resizeStartBounds = Bounds;
            Cursor = ResizeCursorFor(code);
            Capture = true;
        }

        private void UpdateManualResize()
        {
            Point now = Cursor.Position;
            int dx = now.X - resizeStartCursor.X;
            int dy = now.Y - resizeStartCursor.Y;

            Rectangle b = resizeStartBounds;
            int minW = MinimumSize.Width > 0 ? MinimumSize.Width : 170;
            int minH = MinimumSize.Height > 0 ? MinimumSize.Height : 90;

            if (resizeCode == 10 || resizeCode == 13 || resizeCode == 16)
            {
                int newLeft = Math.Min(b.Left + dx, b.Right - minW);
                b.X = newLeft;
                b.Width = resizeStartBounds.Right - newLeft;
            }
            if (resizeCode == 11 || resizeCode == 14 || resizeCode == 17)
            {
                b.Width = Math.Max(minW, resizeStartBounds.Width + dx);
            }
            if (resizeCode == 12 || resizeCode == 13 || resizeCode == 14)
            {
                int newTop = Math.Min(b.Top + dy, resizeStartBounds.Bottom - minH);
                b.Y = newTop;
                b.Height = resizeStartBounds.Bottom - newTop;
            }
            if (resizeCode == 15 || resizeCode == 16 || resizeCode == 17)
            {
                b.Height = Math.Max(minH, resizeStartBounds.Height + dy);
            }

            if (Bounds != b) Bounds = b;
        }

        private void EndManualResize()
        {
            resizing = false;
            Capture = false;
            Cursor = Cursors.Default;
            app.ScheduleSave();
        }

        private static Cursor ResizeCursorFor(int code)
        {
            if (code == 10 || code == 11) return Cursors.SizeWE;
            if (code == 12 || code == 15) return Cursors.SizeNS;
            if (code == 13 || code == 17) return Cursors.SizeNWSE;
            return Cursors.SizeNESW;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            int code = HitTestCode(e.Location);
            if (e.Button == MouseButtons.Left && IsResizeCode(code))
            {
                BeginManualResize(code);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (resizing) UpdateManualResize();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (resizing) EndManualResize();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (Pen p = new Pen(Theme.Darken(noteColour, 0.72)))
            {
                e.Graphics.DrawRectangle(p, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (closingForReal || app.SuppressClose || app.IsShuttingDown ||
                e.CloseReason == CloseReason.WindowsShutDown ||
                e.CloseReason == CloseReason.TaskManagerClosing)
            {
                base.OnFormClosing(e);
                return;
            }

            // The X, Alt+F4 and the system menu all mean "close this note":
            // file it under Closed, without destroying it. Doing that from
            // inside FormClosing would dispose the window while it is still
            // handling its own close, so it is deferred to the message loop.
            e.Cancel = true;
            Note closing = note;
            try
            {
                BeginInvoke((MethodInvoker)delegate
                {
                    if (IsDisposed || app.IsShuttingDown) return;
                    app.RequestCloseNote(closing, this);
                });
            }
            catch (InvalidOperationException)
            {
                // The window lost its handle during shutdown; nothing to close.
            }
        }

        public void CloseForReal()
        {
            closingForReal = true;
            Close();
        }

        // --- alarm presentation ---------------------------------------------

        private Timer alarmTimer;
        private Point alarmOrigin;
        private int alarmTicks;
        private bool alarmFlashOn;
        private bool alarmOriginSet;

        /// <summary>
        /// Jiggles and flashes the note while its alarm is ringing, following
        /// Settings &gt; Alerts. Stops by itself after about twenty seconds, and
        /// when the alarm is dismissed.
        /// </summary>
        public void StartAlarmEffects()
        {
            if (!app.Settings.AlarmFlash && !app.Settings.AlarmJiggle) return;
            StopAlarmEffects();
            alarmOrigin = Location;
            alarmOriginSet = true;
            alarmTicks = 0;
            alarmTimer = new Timer();
            alarmTimer.Interval = 250;
            alarmTimer.Tick += delegate { AlarmEffectTick(); };
            alarmTimer.Start();
        }

        private void AlarmEffectTick()
        {
            if (IsDisposed || Disposing)
            {
                if (alarmTimer != null) { alarmTimer.Stop(); alarmTimer.Dispose(); alarmTimer = null; }
                return;
            }
            alarmTicks++;
            if (alarmTicks > 80) { StopAlarmEffects(); return; }

            if (app.Settings.AlarmFlash && titleBar != null)
            {
                alarmFlashOn = !alarmFlashOn;
                titleBar.BackColor = alarmFlashOn
                    ? Color.FromArgb(255, 214, 128)
                    : Theme.Darken(noteColour, 0.93);
            }
            if (app.Settings.AlarmJiggle)
            {
                int dx = (alarmTicks % 4 < 2) ? 3 : -3;
                Location = new Point(alarmOrigin.X + dx, alarmOrigin.Y);
            }
            Invalidate(true);
        }

        public void StopAlarmEffects()
        {
            if (alarmTimer != null)
            {
                alarmTimer.Stop();
                alarmTimer.Dispose();
                alarmTimer = null;
            }
            if (IsDisposed || Disposing) return;
            alarmFlashOn = false;
            if (titleBar != null) titleBar.BackColor = Theme.Darken(noteColour, 0.93);
            if (alarmOriginSet)
            {
                if (alarmOrigin != Location) Location = alarmOrigin;
                alarmOriginSet = false;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && alarmTimer != null)
            {
                alarmTimer.Stop();
                alarmTimer.Dispose();
                alarmTimer = null;
            }
            if (disposing && titleTip != null)
            {
                titleTip.Dispose();
                titleTip = null;
            }
            base.Dispose(disposing);
        }
    }
}
