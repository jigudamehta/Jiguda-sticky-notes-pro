using System;
using System.Drawing;
using System.IO;
using System.Media;
using System.Windows.Forms;

namespace StickiesClone
{
    public class AlarmForm : Form
    {
        private Note note;
        private DateTimePicker when;
        private ComboBox repeat;
        private ComboBox sound;
        private Button test;

        public AlarmForm(Note note)
        {
            this.note = note;

            Text = "Alarm";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(430, 205);
            Font = new Font("Segoe UI", 9F);

            Label l1 = new Label();
            l1.Text = "Alarm at:";
            l1.SetBounds(14, 18, 80, 20);
            Controls.Add(l1);

            when = new DateTimePicker();
            when.Format = DateTimePickerFormat.Custom;
            when.CustomFormat = "dddd d MMMM yyyy   HH:mm";
            when.ShowUpDown = true;
            when.SetBounds(100, 15, 310, 24);
            when.Value = note.AlarmTime.HasValue ? note.AlarmTime.Value : DateTime.Now.AddMinutes(10);
            Controls.Add(when);

            Label l2 = new Label();
            l2.Text = "Repeat:";
            l2.SetBounds(14, 56, 80, 20);
            Controls.Add(l2);

            repeat = new ComboBox();
            repeat.DropDownStyle = ComboBoxStyle.DropDownList;
            repeat.Items.AddRange(new object[] { "None", "Every day", "Every week", "Every month" });
            repeat.SetBounds(100, 53, 160, 24);
            repeat.SelectedIndex = RepeatIndex(note.AlarmRepeat);
            Controls.Add(repeat);

            Label l3 = new Label();
            l3.Text = "Sound:";
            l3.SetBounds(14, 94, 80, 20);
            Controls.Add(l3);

            sound = new ComboBox();
            sound.DropDownStyle = ComboBoxStyle.DropDown;
            sound.SetBounds(100, 91, 230, 24);
            sound.Items.AddRange(Sounds.Names);
            sound.Text = string.IsNullOrEmpty(note.AlarmSound) ? Sounds.DefaultName : note.AlarmSound;
            Controls.Add(sound);

            Button browse = new Button();
            browse.Text = "...";
            browse.SetBounds(336, 90, 32, 25);
            browse.Click += delegate
            {
                using (OpenFileDialog d = new OpenFileDialog())
                {
                    d.Filter = "Wave files (*.wav)|*.wav|All files (*.*)|*.*";
                    if (d.ShowDialog(this) == DialogResult.OK) sound.Text = d.FileName;
                }
            };
            Controls.Add(browse);

            test = new Button();
            test.Text = "Test";
            test.SetBounds(374, 90, 46, 25);
            test.Click += delegate { PlayTest(); };
            Controls.Add(test);

            Label hint = new Label();
            hint.Text = "Nine built-in sounds; Dong is the default.\r\nOr Browse for any .wav file.";
            hint.ForeColor = Color.Gray;
            hint.SetBounds(100, 118, 320, 32);
            Controls.Add(hint);

            Button ok = new Button();
            ok.Text = "OK";
            ok.DialogResult = DialogResult.OK;
            ok.SetBounds(250, 160, 80, 27);
            ok.Click += delegate { Apply(); };
            Controls.Add(ok);

            Button cancel = new Button();
            cancel.Text = "Cancel";
            cancel.DialogResult = DialogResult.Cancel;
            cancel.SetBounds(340, 160, 80, 27);
            Controls.Add(cancel);

            AcceptButton = ok;
            CancelButton = cancel;
        }

        private int RepeatIndex(string value)
        {
            if (value == "daily") return 1;
            if (value == "weekly") return 2;
            if (value == "monthly") return 3;
            return 0;
        }

        private string RepeatValue()
        {
            if (repeat.SelectedIndex == 1) return "daily";
            if (repeat.SelectedIndex == 2) return "weekly";
            if (repeat.SelectedIndex == 3) return "monthly";
            return "none";
        }

        private void Apply()
        {
            note.AlarmTime = when.Value;
            note.AlarmRepeat = RepeatValue();
            string chosen = sound.Text.Trim();
            if (chosen.Length == 0) chosen = Sounds.DefaultName;
            note.AlarmSound = chosen;
        }

        private void PlayTest()
        {
            try
            {
                if (Sounds.Play(sound.Text.Trim(), false)) return;
                SystemSounds.Exclamation.Play();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Could not play sound: " + ex.Message, "Alarm");
            }
        }
    }
}
