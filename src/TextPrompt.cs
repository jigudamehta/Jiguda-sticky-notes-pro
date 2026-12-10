using System;
using System.Drawing;
using System.Windows.Forms;

namespace StickiesClone
{
    /// <summary>Small prompt used for renaming a note title.</summary>
    public class TextPrompt : Form
    {
        private TextBox text;
        public string Value = "";

        public TextPrompt(string title, string label, string initial)
        {
            Text = title;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(380, 120);
            Font = new Font("Segoe UI", 9F);

            Label l = new Label();
            l.Text = label;
            l.SetBounds(14, 12, 350, 20);
            Controls.Add(l);

            text = new TextBox();
            text.SetBounds(14, 36, 350, 24);
            text.Text = initial ?? "";
            Controls.Add(text);

            Button ok = new Button();
            ok.Text = "OK";
            ok.DialogResult = DialogResult.OK;
            ok.SetBounds(214, 78, 80, 28);
            ok.Click += delegate { Value = text.Text.Trim(); };
            Controls.Add(ok);

            Button cancel = new Button();
            cancel.Text = "Cancel";
            cancel.DialogResult = DialogResult.Cancel;
            cancel.SetBounds(304, 78, 60, 28);
            Controls.Add(cancel);

            AcceptButton = ok;
            CancelButton = cancel;
            Load += delegate { text.Focus(); text.SelectAll(); };
        }
    }
}
