using System;
using System.Drawing;
using System.Windows.Forms;

namespace StickiesClone
{
    /// <summary>
    /// The Sleep dialog, modelled on Stickies: sleep for a period, until a date
    /// and time, or until the note's alarm sounds, plus what should happen when
    /// the note wakes up.
    /// </summary>
    public class SleepForm : Form
    {
        private Note note;
        private AppSettings settings;

        private RadioButton rFor;
        private NumericUpDown amount;
        private ComboBox unit;
        private RadioButton rUntil;
        private DateTimePicker until;
        private RadioButton rAlarm;
        private CheckBox chkTrigger;
        private CheckBox chkSound;
        private CheckBox chkTop;

        public SleepForm(Note note) : this(note, null) { }

        public SleepForm(Note note, AppSettings settings)
        {
            this.note = note;
            this.settings = settings;

            Text = "Sleep note";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(470, 300);
            Font = new Font("Segoe UI", 9F);

            // --- how to sleep ---------------------------------------------
            GroupBox sleepBox = new GroupBox();
            sleepBox.Text = "Sleep";
            sleepBox.SetBounds(12, 10, 446, 132);
            Controls.Add(sleepBox);

            rFor = new RadioButton();
            rFor.Text = "Sleep for";
            rFor.SetBounds(12, 24, 84, 22);
            rFor.CheckedChanged += delegate { UpdateEnabled(); };
            sleepBox.Controls.Add(rFor);

            amount = new NumericUpDown();
            amount.Minimum = 1;
            amount.Maximum = 9999;
            amount.SetBounds(100, 23, 70, 24);
            sleepBox.Controls.Add(amount);

            unit = new ComboBox();
            unit.DropDownStyle = ComboBoxStyle.DropDownList;
            for (int i = 0; i < NoteForm.SleepUnits.Length; i++) unit.Items.Add(NoteForm.SleepUnits[i]);
            unit.SetBounds(178, 23, 148, 24);
            sleepBox.Controls.Add(unit);

            // Show the saved duration in the largest unit that divides it
            // exactly, so "90 minutes" does not turn into "1 hour" on OK.
            int saved = note.SleepHours * 60 + note.SleepMinutes;
            int best = -1;
            for (int i = NoteForm.SleepUnitMinutes.Length - 1; i >= 0; i--)
            {
                if (saved > 0 && saved % NoteForm.SleepUnitMinutes[i] == 0 &&
                    saved / NoteForm.SleepUnitMinutes[i] <= 9999)
                {
                    best = i;
                    break;
                }
            }
            if (best < 0) best = 0;
            unit.SelectedIndex = best;
            amount.Value = Math.Max(1, Math.Min(9999, Math.Max(1, saved) / NoteForm.SleepUnitMinutes[best]));

            // --- sleep until a date and time ------------------------------
            rUntil = new RadioButton();
            rUntil.Text = "Sleep until";
            rUntil.SetBounds(12, 56, 84, 22);
            rUntil.CheckedChanged += delegate { UpdateEnabled(); };
            sleepBox.Controls.Add(rUntil);

            until = new DateTimePicker();
            until.Format = DateTimePickerFormat.Custom;
            until.CustomFormat = "dddd d MMMM yyyy   HH:mm";
            until.ShowUpDown = true;
            until.SetBounds(100, 55, 300, 24);
            if (note.SleepType == "until" && note.SleepUntil.HasValue && note.SleepUntil.Value > DateTime.Now)
                until.Value = note.SleepUntil.Value;
            else
                until.Value = DateTime.Now.AddHours(1);
            sleepBox.Controls.Add(until);

            // --- sleep until the alarm sounds -----------------------------
            rAlarm = new RadioButton();
            rAlarm.SetBounds(12, 88, 420, 22);
            if (note.AlarmTime.HasValue)
                rAlarm.Text = "Sleep until the alarm sounds (" + note.AlarmTime.Value.ToString("ddd d MMM HH:mm") + ")";
            else
                rAlarm.Text = "Sleep until the alarm sounds (no alarm set)";
            rAlarm.Enabled = note.AlarmTime.HasValue && note.AlarmTime.Value > DateTime.Now;
            rAlarm.CheckedChanged += delegate { UpdateEnabled(); };
            sleepBox.Controls.Add(rAlarm);

            // --- on wake ---------------------------------------------------
            GroupBox wake = new GroupBox();
            wake.Text = "On wake";
            wake.SetBounds(12, 152, 446, 96);
            Controls.Add(wake);

            bool untouched = !note.SleepTriggerAlarm && !note.SleepSoundOnWake && !note.SleepTopOnWake;
            chkTrigger = new CheckBox();
            chkTrigger.Text = "Trigger the alarm on wake";
            chkTrigger.SetBounds(12, 22, 420, 22);
            chkTrigger.Checked = untouched && settings != null
                ? settings.DefaultTriggerAlarmOnWake : note.SleepTriggerAlarm;
            wake.Controls.Add(chkTrigger);

            chkSound = new CheckBox();
            chkSound.Text = "Play a sound on wake";
            chkSound.SetBounds(12, 46, 420, 22);
            chkSound.Checked = untouched && settings != null
                ? settings.DefaultPlaySoundOnWake : note.SleepSoundOnWake;
            wake.Controls.Add(chkSound);

            chkTop = new CheckBox();
            chkTop.Text = "Keep the note on top";
            chkTop.SetBounds(12, 70, 420, 22);
            chkTop.Checked = untouched && settings != null
                ? settings.OnTopOnWakeMode == "on" : note.SleepTopOnWake;
            wake.Controls.Add(chkTop);

            // --- buttons ---------------------------------------------------
            Button wakeNow = new Button();
            wakeNow.Text = "Wake permanently";
            wakeNow.SetBounds(12, 258, 140, 30);
            wakeNow.Enabled = note.IsSleeping;
            wakeNow.Click += delegate
            {
                note.SleepUntil = null;
                note.Touch();
                DialogResult = DialogResult.OK;
                Close();
            };
            Controls.Add(wakeNow);

            Button ok = new Button();
            ok.Text = "OK";
            ok.SetBounds(298, 258, 75, 30);
            ok.Click += delegate { if (Accept()) { DialogResult = DialogResult.OK; Close(); } };
            Controls.Add(ok);

            Button cancel = new Button();
            cancel.Text = "Cancel";
            cancel.DialogResult = DialogResult.Cancel;
            cancel.SetBounds(383, 258, 75, 30);
            Controls.Add(cancel);

            AcceptButton = ok;
            CancelButton = cancel;

            // Preselect what was used last time.
            if (note.SleepType == "for") rFor.Checked = true;
            else if (note.SleepType == "alarm" && rAlarm.Enabled) rAlarm.Checked = true;
            else rUntil.Checked = true;

            UpdateEnabled();
        }

        private void UpdateEnabled()
        {
            amount.Enabled = rFor.Checked;
            unit.Enabled = rFor.Checked;
            until.Enabled = rUntil.Checked;
        }

        /// <summary>
        /// Turns "amount + unit" into the date and time the note should wake.
        /// Long arithmetic and a range check keep large choices (9999 years)
        /// from throwing an overflow instead of showing a friendly message.
        /// </summary>
        public static bool TryWakeTime(DateTime now, decimal amount, int unitIndex, out DateTime when, out string error)
        {
            when = now;
            error = null;
            if (unitIndex < 0 || unitIndex >= NoteForm.SleepUnitMinutes.Length)
            {
                error = "Choose how long the note should sleep.";
                return false;
            }
            decimal minutes = amount * NoteForm.SleepUnitMinutes[unitIndex];
            if (minutes < 1)
            {
                error = "Choose how long the note should sleep.";
                return false;
            }
            decimal maxMinutes = (decimal)(DateTime.MaxValue - now).TotalMinutes;
            if (minutes > maxMinutes - 1)
            {
                error = "That sleep is too far in the future. Choose a shorter period.";
                return false;
            }
            when = now.AddMinutes((double)minutes);
            return true;
        }

        private bool Accept()
        {
            string error;
            bool ok = TryAccept(out error);
            if (!string.IsNullOrEmpty(error))
                MessageBox.Show(this, error, "Sleep note", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return ok;
        }

        /// <summary>
        /// Applies the dialog. A hard problem returns false; a harmless notice
        /// (the chosen time has already passed) returns true with a message.
        /// Used by the UI smoke test so no message box can block it.
        /// </summary>
        internal bool TryAccept(out string error)
        {
            error = null;
            note.SleepTriggerAlarm = chkTrigger.Checked;
            note.SleepSoundOnWake = chkSound.Checked;
            note.SleepTopOnWake = chkTop.Checked;

            if (rFor.Checked)
            {
                DateTime now = DateTime.Now;
                DateTime when;
                if (!TryWakeTime(now, amount.Value, unit.SelectedIndex, out when, out error))
                    return false;

                long minutes = (long)Math.Round((when - now).TotalMinutes);
                if (minutes < 1) minutes = 1;
                note.SleepType = "for";
                note.SleepHours = (int)Math.Min(int.MaxValue, minutes / 60);
                note.SleepMinutes = (int)(minutes % 60);
                note.SleepUntil = when;
                return true;
            }

            if (rAlarm.Checked)
            {
                if (!note.AlarmTime.HasValue)
                {
                    error = "This note has no alarm to wake up to.";
                    return false;
                }
                if (note.AlarmTime.Value <= DateTime.Now)
                {
                    error = "That time has already passed, so the note will stay awake.";
                    note.SleepUntil = null;
                    return true;
                }
                note.SleepType = "alarm";
                note.SleepUntil = note.AlarmTime.Value;
                return true;
            }

            note.SleepType = "until";
            DateTime untilWhen = until.Value;
            DateTime at = DateTime.Now;
            // DateTimePicker works to the minute, so allow the current minute.
            if (untilWhen <= at.AddSeconds(-30))
            {
                error = "That time has already passed, so the note will stay awake.";
                note.SleepUntil = null;
                return true;
            }
            if (untilWhen <= at) untilWhen = at.AddMinutes(1);
            note.SleepUntil = untilWhen;
            return true;
        }
    }
}
