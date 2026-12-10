using System;
using System.Drawing;
using System.Windows.Forms;

namespace StickiesClone
{
    /// <summary>
    /// "How many notes stay in each section" - a per-section display limit.
    /// Zero means unlimited. Nothing is deleted by changing these values.
    /// </summary>
    public class SectionLimitsForm : Form
    {
        private AppSettings settings;
        private NumericUpDown active;
        private NumericUpDown sleeping;
        private NumericUpDown recurring;
        private NumericUpDown closed;
        private NumericUpDown calendar;

        public SectionLimitsForm(AppSettings settings)
        {
            this.settings = settings;

            Text = "Section limits — " + Brand.Name;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(440, 350);
            Font = new Font("Segoe UI", 9F);

            Label intro = new Label();
            intro.Text = "How many notes should Manage notes list in each section?\r\n" +
                         "0 = no limit. Notes beyond a limit stay saved and can still be found with Search.";
            intro.SetBounds(16, 14, 408, 40);
            Controls.Add(intro);

            active = Add("Active notes:", 62, settings.MaxActiveNotes);
            sleeping = Add("Sleeping notes:", 94, settings.MaxSleepingNotes);
            recurring = Add("Recurring notes:", 126, settings.MaxRecurringNotes);
            closed = Add("Closed notes:", 158, settings.MaxClosedNotes);
            calendar = Add("Calendar notes:", 190, settings.MaxCalendarNotes);

            Label note = new Label();
            note.ForeColor = Color.DimGray;
            note.Text = "The newest notes are listed first. Restoring, waking or editing a note\r\n" +
                        "brings it back into its section immediately.";
            note.SetBounds(16, 232, 408, 36);
            Controls.Add(note);

            Button ok = new Button();
            ok.Text = "OK";
            ok.DialogResult = DialogResult.OK;
            ok.SetBounds(280, 312, 80, 27);
            ok.Click += delegate { Apply(); };
            Controls.Add(ok);

            Button cancel = new Button();
            cancel.Text = "Cancel";
            cancel.DialogResult = DialogResult.Cancel;
            cancel.SetBounds(368, 312, 56, 27);
            Controls.Add(cancel);

            AcceptButton = ok;
            CancelButton = cancel;
        }

        private NumericUpDown Add(string label, int y, int value)
        {
            Label l = new Label();
            l.Text = label;
            l.SetBounds(20, y + 3, 220, 20);
            Controls.Add(l);

            NumericUpDown n = new NumericUpDown();
            n.Minimum = 0;
            n.Maximum = 100000;
            n.Value = Math.Max(0, Math.Min(100000, value));
            n.SetBounds(250, y, 100, 24);
            Controls.Add(n);
            return n;
        }

        private void Apply()
        {
            settings.MaxActiveNotes = (int)active.Value;
            settings.MaxSleepingNotes = (int)sleeping.Value;
            settings.MaxRecurringNotes = (int)recurring.Value;
            settings.MaxClosedNotes = (int)closed.Value;
            settings.MaxCalendarNotes = (int)calendar.Value;
        }
    }
}
