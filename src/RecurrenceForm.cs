using System;
using System.Drawing;
using System.Windows.Forms;

namespace StickiesClone
{
    /// <summary>
    /// The "Set recurrence" window, laid out like Stickies 10.2a: daily,
    /// weekly, monthly, yearly or "every N units", with on-wake options and a
    /// start and optional end date.
    /// </summary>
    public class RecurrenceForm : Form
    {
        private Note note;
        private AppSettings settings;
        private RecurrencePlan plan;

        private RadioButton rDaily, rWeekly, rMonthly, rYearly, rEvery;
        private DateTimePicker timeDaily, timeWeekly, timeMonthly, timeYearly;
        private CheckBox[] weekDays;
        private CheckBox checkAll;
        private RadioButton rMonthDay, rMonthNth;
        private NumericUpDown monthDay, yearDay, everyValue;
        private ComboBox nthCombo, weekdayCombo, monthCombo, everyUnit;
        private CheckBox chkEnabled, chkSound, chkTrigger, chkTop;
        private DateTimePicker startTime, startDate, endTime, endDate;
        private CheckBox chkEnd;
        private GroupBox repeatBox, monthBox;
        private Label summary;
        private bool updating;

        private static readonly string[] Ordinals = { "First", "Second", "Third", "Fourth", "Last" };

        public RecurrenceForm(Note note) : this(note, null) { }

        public RecurrenceForm(Note note, AppSettings settings)
        {
            this.note = note;
            this.settings = settings;
            this.plan = RecurrencePlan.FromNote(note, settings);

            Text = "Set recurrence";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(800, 440);
            Font = new Font("Segoe UI", 9F);

            // --- the repeat mode and its details -------------------------
            // The modes live in their own container, so checking a monthly
            // option cannot silently untick "Monthly" as it used to.
            repeatBox = new GroupBox();
            repeatBox.Text = "Repeat";
            repeatBox.SetBounds(12, 10, 480, 314);
            Controls.Add(repeatBox);

            rDaily = Mode("Daily", 12, 24);
            timeDaily = Time(repeatBox, 104, 22, plan.TimeOfDay);

            rWeekly = Mode("Weekly", 12, 56);
            timeWeekly = Time(repeatBox, 104, 54, plan.TimeOfDay);
            weekDays = new CheckBox[7];
            for (int i = 0; i < 7; i++)
            {
                weekDays[i] = new CheckBox();
                weekDays[i].Text = RecurrencePlan.DayNames[i];
                weekDays[i].SetBounds(104 + i * 52, 82, 48, 20);
                weekDays[i].Checked = plan.Days.Contains(RecurrencePlan.DayValues[i]);
                weekDays[i].CheckedChanged += delegate { UpdateEnabled(); };
                repeatBox.Controls.Add(weekDays[i]);
            }
            checkAll = new CheckBox();
            checkAll.Text = "All days";
            checkAll.SetBounds(104, 106, 100, 20);
            checkAll.CheckedChanged += delegate
            {
                if (updating) return;
                bool value = checkAll.Checked;
                for (int i = 0; i < weekDays.Length; i++) weekDays[i].Checked = value;
            };
            repeatBox.Controls.Add(checkAll);

            rMonthly = Mode("Monthly", 12, 134);
            timeMonthly = Time(repeatBox, 104, 132, plan.TimeOfDay);

            monthBox = new GroupBox();
            monthBox.SetBounds(12, 158, 456, 78);
            repeatBox.Controls.Add(monthBox);

            rMonthDay = new RadioButton();
            rMonthDay.SetBounds(8, 8, 20, 20);
            rMonthDay.Checked = plan.Nth == 0;
            rMonthDay.CheckedChanged += delegate { UpdateEnabled(); };
            monthBox.Controls.Add(rMonthDay);

            monthDay = new NumericUpDown();
            monthDay.Minimum = 1;
            monthDay.Maximum = 31;
            monthDay.Value = Math.Max(1, Math.Min(31, plan.MonthDay));
            monthDay.SetBounds(30, 6, 52, 24);
            monthBox.Controls.Add(monthDay);

            Label dayOfMonth = new Label();
            dayOfMonth.Text = "day of every month";
            dayOfMonth.SetBounds(90, 10, 150, 20);
            monthBox.Controls.Add(dayOfMonth);

            rMonthNth = new RadioButton();
            rMonthNth.SetBounds(8, 42, 20, 20);
            rMonthNth.Checked = plan.Nth > 0;
            rMonthNth.CheckedChanged += delegate { UpdateEnabled(); };
            monthBox.Controls.Add(rMonthNth);

            nthCombo = new ComboBox();
            nthCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            for (int i = 0; i < Ordinals.Length; i++) nthCombo.Items.Add(Ordinals[i]);
            nthCombo.SelectedIndex = Math.Max(0, Math.Min(4, plan.Nth == 0 ? 0 : plan.Nth - 1));
            nthCombo.SetBounds(30, 40, 96, 24);
            monthBox.Controls.Add(nthCombo);

            weekdayCombo = new ComboBox();
            weekdayCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            for (int i = 0; i < 7; i++) weekdayCombo.Items.Add(RecurrencePlan.DayValues[i].ToString());
            weekdayCombo.SelectedIndex = Math.Max(0, Math.Min(6, plan.Weekday));
            weekdayCombo.SetBounds(132, 40, 110, 24);
            monthBox.Controls.Add(weekdayCombo);

            rYearly = Mode("Yearly", 12, 244);
            timeYearly = Time(repeatBox, 104, 242, plan.TimeOfDay);
            Label yd = new Label();
            yd.Text = "Day:";
            yd.SetBounds(196, 246, 34, 20);
            repeatBox.Controls.Add(yd);

            yearDay = new NumericUpDown();
            yearDay.Minimum = 1;
            yearDay.Maximum = 31;
            yearDay.Value = Math.Max(1, Math.Min(31, plan.MonthDay));
            yearDay.SetBounds(232, 242, 52, 24);
            repeatBox.Controls.Add(yearDay);

            monthCombo = new ComboBox();
            monthCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            for (int i = 0; i < 12; i++)
                monthCombo.Items.Add(new DateTime(2026, i + 1, 1).ToString("MMMM"));
            monthCombo.SelectedIndex = Math.Max(0, Math.Min(11, plan.YearMonth - 1));
            monthCombo.SetBounds(292, 242, 120, 24);
            repeatBox.Controls.Add(monthCombo);

            rEvery = Mode("Every", 12, 276);
            everyValue = new NumericUpDown();
            everyValue.Minimum = 1;
            everyValue.Maximum = 999;
            everyValue.Value = Math.Max(1, Math.Min(999, plan.Every));
            everyValue.SetBounds(104, 274, 52, 24);
            repeatBox.Controls.Add(everyValue);

            everyUnit = new ComboBox();
            everyUnit.DropDownStyle = ComboBoxStyle.DropDownList;
            for (int i = 0; i < RecurrencePlan.UnitNames.Length; i++)
                everyUnit.Items.Add(RecurrencePlan.UnitNames[i]);
            everyUnit.SelectedIndex = Math.Max(0, Array.IndexOf(RecurrencePlan.UnitNames, plan.EveryUnit));
            everyUnit.SetBounds(164, 274, 100, 24);
            repeatBox.Controls.Add(everyUnit);

            // --- right hand column ---------------------------------------
            GroupBox wakeBox = new GroupBox();
            wakeBox.Text = "When the alarm sounds";
            wakeBox.SetBounds(508, 10, 280, 112);
            Controls.Add(wakeBox);

            chkSound = Check(wakeBox, "Play sound", 12, 22, plan.PlaySoundOnWake);
            chkTrigger = Check(wakeBox, "Trigger the alarm (jiggle, flash)", 12, 48, plan.TriggerAlarmOnWake);
            chkTop = Check(wakeBox, "Keep the note on top", 12, 74, plan.TopOnWake);

            chkEnabled = new CheckBox();
            chkEnabled.Text = "Repeat (clear for a single alarm)";
            chkEnabled.SetBounds(508, 134, 280, 22);
            chkEnabled.Checked = plan.Repeat;
            chkEnabled.CheckedChanged += delegate { UpdateEnabled(); };
            Controls.Add(chkEnabled);

            Label sl = new Label();
            sl.Text = "First alarm:";
            sl.SetBounds(508, 168, 80, 20);
            Controls.Add(sl);

            startDate = Date(592, 164, plan.Start);
            startTime = Time(this, 716, 164, plan.TimeOfDay);

            chkEnd = new CheckBox();
            chkEnd.Text = "Last alarm:";
            chkEnd.SetBounds(508, 200, 80, 22);
            chkEnd.Checked = plan.End.HasValue;
            chkEnd.CheckedChanged += delegate { UpdateEnabled(); };
            Controls.Add(chkEnd);

            endDate = Date(592, 196, plan.End.HasValue ? plan.End.Value : plan.Start.AddMonths(1));
            endTime = Time(this, 716, 196, plan.TimeOfDay);

            summary = new Label();
            summary.SetBounds(508, 232, 284, 80);
            summary.ForeColor = Color.FromArgb(96, 96, 96);
            Controls.Add(summary);

            // --- buttons --------------------------------------------------
            Button clear = new Button();
            clear.Text = "Remove alarm";
            clear.SetBounds(12, 356, 120, 32);
            clear.Click += delegate
            {
                RecurrencePlan.ClearAlarm(note);
                DialogResult = DialogResult.OK;
                Close();
            };
            Controls.Add(clear);

            Label hint = new Label();
            hint.Text = "Stickies-style recurrence: an alarm opens the note, then schedules the next one.";
            hint.SetBounds(150, 362, 430, 22);
            hint.ForeColor = Color.FromArgb(120, 120, 120);
            Controls.Add(hint);

            Button ok = new Button();
            ok.Text = "Recur";
            ok.SetBounds(610, 356, 80, 32);
            ok.Click += delegate { if (Apply()) { DialogResult = DialogResult.OK; Close(); } };
            Controls.Add(ok);

            Button cancel = new Button();
            cancel.Text = "Cancel";
            cancel.DialogResult = DialogResult.Cancel;
            cancel.SetBounds(698, 356, 80, 32);
            Controls.Add(cancel);

            AcceptButton = ok;
            CancelButton = cancel;

            // Reflect the saved mode, then enable only what that mode uses.
            if (plan.Mode == "weekly") rWeekly.Checked = true;
            else if (plan.Mode == "monthly") rMonthly.Checked = true;
            else if (plan.Mode == "yearly") rYearly.Checked = true;
            else if (plan.Mode == "every") rEvery.Checked = true;
            else rDaily.Checked = true;

            rDaily.CheckedChanged += delegate { UpdateEnabled(); };
            rWeekly.CheckedChanged += delegate { UpdateEnabled(); };
            rMonthly.CheckedChanged += delegate { UpdateEnabled(); };
            rYearly.CheckedChanged += delegate { UpdateEnabled(); };
            rEvery.CheckedChanged += delegate { UpdateEnabled(); };
            everyValue.ValueChanged += delegate { UpdateSummary(); };
            everyUnit.SelectedIndexChanged += delegate { UpdateSummary(); };
            startDate.ValueChanged += delegate { UpdateSummary(); };
            startTime.ValueChanged += delegate { UpdateSummary(); };

            UpdateEnabled();
        }

        private RadioButton Mode(string text, int x, int y)
        {
            RadioButton r = new RadioButton();
            r.Text = text;
            r.SetBounds(x, y, 90, 22);
            repeatBox.Controls.Add(r);
            return r;
        }

        private DateTimePicker Time(Control parent, int x, int y, TimeSpan value)
        {
            DateTimePicker p = new DateTimePicker();
            p.Format = DateTimePickerFormat.Custom;
            p.CustomFormat = "HH:mm";
            p.ShowUpDown = true;
            p.SetBounds(x, y, 70, 24);
            p.Value = DateTime.Today.Add(value);
            p.ValueChanged += delegate { UpdateSummary(); };
            parent.Controls.Add(p);
            return p;
        }

        private DateTimePicker Date(int x, int y, DateTime value)
        {
            DateTimePicker p = new DateTimePicker();
            p.Format = DateTimePickerFormat.Custom;
            p.CustomFormat = "dd-MMM-yyyy";
            p.SetBounds(x, y, 118, 24);
            p.Value = value.Date < p.MinDate ? p.MinDate : value.Date;
            p.ValueChanged += delegate { UpdateSummary(); };
            Controls.Add(p);
            return p;
        }

        private static CheckBox Check(Control parent, string text, int x, int y, bool value)
        {
            CheckBox c = new CheckBox();
            c.Text = text;
            c.SetBounds(x, y, 260, 22);
            c.Checked = value;
            parent.Controls.Add(c);
            return c;
        }

        private bool MonthlyNth
        {
            get { return rMonthNth.Checked; }
        }

        /// <summary>Enables only the fields that the selected mode actually uses.</summary>
        private void UpdateEnabled()
        {
            if (updating) return;
            updating = true;
            try
            {
                UpdateEnabledCore();
            }
            finally
            {
                updating = false;
            }
            UpdateSummary();
        }

        private void UpdateEnabledCore()
        {
            bool weekly = rWeekly.Checked;
            bool monthly = rMonthly.Checked;
            bool yearly = rYearly.Checked;
            bool every = rEvery.Checked;

            timeDaily.Enabled = rDaily.Checked && chkEnabled.Checked;
            timeWeekly.Enabled = weekly && chkEnabled.Checked;
            timeMonthly.Enabled = monthly && chkEnabled.Checked;
            timeYearly.Enabled = yearly && chkEnabled.Checked;

            for (int i = 0; i < weekDays.Length; i++) weekDays[i].Enabled = weekly;
            checkAll.Enabled = weekly;
            monthBox.Enabled = monthly;
            rMonthDay.Enabled = monthly;
            rMonthNth.Enabled = monthly;
            monthDay.Enabled = monthly && !MonthlyNth;
            nthCombo.Enabled = monthly && MonthlyNth;
            weekdayCombo.Enabled = monthly && MonthlyNth;
            yearDay.Enabled = yearly;
            monthCombo.Enabled = yearly;
            everyValue.Enabled = every;
            everyUnit.Enabled = every;

            endDate.Enabled = chkEnd.Checked;
            endTime.Enabled = chkEnd.Checked;
            startDate.Enabled = true;
            startTime.Enabled = true;

            bool any = false;
            for (int i = 0; i < weekDays.Length; i++) if (weekDays[i].Checked) any = true;
            checkAll.Checked = weekly && any && AllDaysChecked();
        }

        private bool AllDaysChecked()
        {
            for (int i = 0; i < weekDays.Length; i++) if (!weekDays[i].Checked) return false;
            return true;
        }

        private TimeSpan SelectedTime()
        {
            if (rWeekly.Checked) return timeWeekly.Value.TimeOfDay;
            if (rMonthly.Checked) return timeMonthly.Value.TimeOfDay;
            if (rYearly.Checked) return timeYearly.Value.TimeOfDay;
            if (rEvery.Checked) return startTime.Value.TimeOfDay;
            return timeDaily.Value.TimeOfDay;
        }

        private void UpdateSummary()
        {
            if (summary == null) return;
            RecurrencePlan preview = ReadPlan();
            string when = preview.Describe();
            if (chkEnd.Checked) when += ", until " + endDate.Value.ToString("ddd d MMM yyyy");
            summary.Text = when;
        }

        /// <summary>Reads the controls into a plan (no validation, no side effects).</summary>
        private RecurrencePlan ReadPlan()
        {
            RecurrencePlan p = new RecurrencePlan();
            p.Repeat = chkEnabled.Checked;
            p.Mode = rWeekly.Checked ? "weekly" : rMonthly.Checked ? "monthly"
                : rYearly.Checked ? "yearly" : rEvery.Checked ? "every" : "daily";
            p.Start = startDate.Value.Date;
            p.End = chkEnd.Checked ? endDate.Value.Date : (DateTime?)null;
            p.TimeOfDay = SelectedTime();
            p.Days.Clear();
            for (int i = 0; i < weekDays.Length; i++)
                if (weekDays[i].Checked) p.Days.Add(RecurrencePlan.DayValues[i]);
            p.MonthDay = (int)(rYearly.Checked ? yearDay.Value : monthDay.Value);
            p.Nth = rMonthNth.Checked ? nthCombo.SelectedIndex + 1 : 0;
            p.Weekday = weekdayCombo.SelectedIndex;
            p.YearMonth = monthCombo.SelectedIndex + 1;
            p.Every = (int)everyValue.Value;
            p.EveryUnit = (string)everyUnit.SelectedItem ?? "hour";
            p.PlaySoundOnWake = chkSound.Checked;
            p.TriggerAlarmOnWake = chkTrigger.Checked;
            p.TopOnWake = chkTop.Checked;
            return p;
        }

        private bool Apply()
        {
            string error;
            if (!TrySave(out error))
            {
                Log.Write("Recurrence rejected: " + error);
                MessageBox.Show(this, error, "Set recurrence", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }
            return true;
        }

        /// <summary>Reads, validates and applies the dialog; used by the UI smoke test.</summary>
        internal bool TrySave(out string error)
        {
            RecurrencePlan p = ReadPlan();
            if (!p.Validate(DateTime.Now, out error)) return false;
            p.ApplyTo(note);
            return true;
        }
    }
}
