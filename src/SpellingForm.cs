using System;
using System.Drawing;
using System.Windows.Forms;

namespace StickiesClone
{
    /// <summary>One step of the spelling check: word, suggestions and actions.</summary>
    public class SpellingForm : Form
    {
        private ListBox suggestions;
        public string Choice = "";

        public SpellingForm(WindowsSpellCheck.Issue issue)
        {
            Text = "Check spelling — " + Brand.Name;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(360, 280);
            Font = new Font("Segoe UI", 9F);

            Label l = new Label();
            l.Text = "Misspelled word:";
            l.SetBounds(16, 14, 330, 20);
            Controls.Add(l);

            Label word = new Label();
            word.Text = issue.Word;
            word.Font = new Font("Segoe UI", 13F, FontStyle.Bold);
            word.ForeColor = Color.Maroon;
            word.SetBounds(16, 38, 330, 28);
            Controls.Add(word);

            Label l2 = new Label();
            l2.Text = "Suggestions:";
            l2.SetBounds(16, 76, 330, 20);
            Controls.Add(l2);

            suggestions = new ListBox();
            suggestions.SetBounds(16, 98, 328, 120);
            for (int i = 0; i < issue.Suggestions.Count; i++) suggestions.Items.Add(issue.Suggestions[i]);
            if (suggestions.Items.Count > 0) suggestions.SelectedIndex = 0;
            suggestions.DoubleClick += delegate { Apply(true); };
            Controls.Add(suggestions);

            Button replace = new Button();
            replace.Text = "Replace";
            replace.SetBounds(16, 236, 90, 30);
            replace.Click += delegate { Apply(true); };
            Controls.Add(replace);

            Button ignore = new Button();
            ignore.Text = "Ignore";
            ignore.SetBounds(116, 236, 90, 30);
            ignore.Click += delegate { Choice = "!ignore"; DialogResult = DialogResult.OK; Close(); };
            Controls.Add(ignore);

            Button cancel = new Button();
            cancel.Text = "Cancel";
            cancel.DialogResult = DialogResult.Cancel;
            cancel.SetBounds(216, 236, 90, 30);
            Controls.Add(cancel);

            CancelButton = cancel;
        }

        private void Apply(bool useSuggestion)
        {
            if (useSuggestion && suggestions.SelectedIndex >= 0)
                Choice = (string)suggestions.SelectedItem;
            else
                Choice = "!skip";
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
