using System;
using System.Drawing;
using System.IO;
using System.Media;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace StickiesClone
{
    public class AlarmPopup : Form
    {
        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        private StickyApp app;
        private Note note;
        private bool handled = false;

        public AlarmPopup(StickyApp app, Note note)
        {
            this.app = app;
            this.note = note;

            Text = "Alarm - " + note.DisplayTitle;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            StartPosition = FormStartPosition.CenterScreen;
            MinimizeBox = false;
            MaximizeBox = false;
            TopMost = true;
            ShowInTaskbar = true;
            ClientSize = new Size(460, 320);
            BackColor = Color.FromArgb(255, 249, 177);
            Font = new Font("Segoe UI", 9F);

            Label head = new Label();
            head.Text = "Alarm: " + note.DisplayTitle;
            head.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            head.SetBounds(14, 12, 430, 26);
            Controls.Add(head);

            RichTextBox preview = new RichTextBox();
            preview.ReadOnly = true;
            preview.BorderStyle = BorderStyle.FixedSingle;
            preview.BackColor = Color.White;
            preview.SetBounds(14, 44, 430, 210);
            string text = note.PlainText;
            if (text == null) text = "";
            if (text.Length > 2000) text = text.Substring(0, 2000) + "...";
            preview.Text = text;
            Controls.Add(preview);

            Button open = new Button();
            open.Text = "Open note";
            open.SetBounds(14, 272, 100, 30);
            open.Click += delegate
            {
                handled = true;
                app.ShowNote(note);
                app.AlarmDismiss(note);
                Close();
            };
            Controls.Add(open);

            Button s5 = new Button();
            s5.Text = "Snooze 5 min";
            s5.SetBounds(124, 272, 110, 30);
            s5.Click += delegate
            {
                handled = true;
                app.AlarmSnooze(note, 5);
                Close();
            };
            Controls.Add(s5);

            Button s15 = new Button();
            s15.Text = "Snooze 15 min";
            s15.SetBounds(244, 272, 110, 30);
            s15.Click += delegate
            {
                handled = true;
                app.AlarmSnooze(note, 15);
                Close();
            };
            Controls.Add(s15);

            Button dismiss = new Button();
            dismiss.Text = "Dismiss";
            dismiss.SetBounds(364, 272, 80, 30);
            dismiss.Click += delegate
            {
                handled = true;
                app.AlarmDismiss(note);
                Close();
            };
            Controls.Add(dismiss);

            FormClosing += delegate
            {
                StopSound();
                if (!handled)
                {
                    handled = true;
                    app.AlarmDismiss(note);
                }
            };
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            StartSound();
            // TopMost keeps it above other windows; this asks for keyboard focus
            // so Dismiss/Snooze can be clicked straight away.
            try
            {
                SetForegroundWindow(Handle);
            }
            catch { }
            Activate();
            BringToFront();
        }

        private void StartSound()
        {
            try
            {
                if (Sounds.Play(note.AlarmSound, true)) return;
                SystemSounds.Exclamation.Play();
            }
            catch { }
        }

        private void StopSound()
        {
            try { Sounds.Stop(); }
            catch { }
        }
    }
}
