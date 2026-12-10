using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace LeanWin
{
    /// <summary>Asks the user to confirm a batch of changes before anything is applied.</summary>
    public sealed class ApplyDialog : Form
    {
        private readonly CheckBox _restore;
        private readonly CheckBox _acknowledge;
        private readonly Button _apply;

        public bool CreateRestorePoint
        {
            get { return _restore.Checked; }
        }

        public ApplyDialog(IList<Tweak> tweaks)
        {
            int safe = 0;
            int moderate = 0;
            int advanced = 0;
            foreach (Tweak t in tweaks)
            {
                if (t.Risk == RiskLevel.Safe) safe++;
                else if (t.Risk == RiskLevel.Moderate) moderate++;
                else advanced++;
            }

            Text = "Review changes";
            ClientSize = new Size(700, 614);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = Color.White;
            Font = UiTheme.Font(9.5f);

            Panel header = new Panel();
            header.Dock = DockStyle.Top;
            header.Height = 74;
            header.BackColor = UiTheme.Navy;
            Controls.Add(header);

            Label title = new Label();
            title.Text = "Review changes";
            title.AutoSize = true;
            title.ForeColor = Color.White;
            title.Font = UiTheme.Font(15f, FontStyle.Bold);
            title.Location = new Point(22, 14);
            header.Controls.Add(title);

            Label subtitle = new Label();
            subtitle.Text = "Nothing is applied until you press Apply changes.";
            subtitle.AutoSize = true;
            subtitle.ForeColor = Color.FromArgb(170, 188, 220);
            subtitle.Font = UiTheme.Font(9f);
            subtitle.Location = new Point(24, 44);
            header.Controls.Add(subtitle);

            Label summary = new Label();
            summary.AutoSize = false;
            summary.Location = new Point(24, 88);
            summary.Size = new Size(650, 22);
            summary.Font = UiTheme.Font(9.5f, FontStyle.Bold);
            summary.ForeColor = UiTheme.Text;
            summary.Text = tweaks.Count + " changes: " + safe + " safe, " + moderate +
                " moderate, " + advanced + " advanced.";
            Controls.Add(summary);

            RichTextBox list = new RichTextBox();
            list.Location = new Point(24, 116);
            list.Size = new Size(652, 296);
            list.ReadOnly = true;
            list.BorderStyle = BorderStyle.FixedSingle;
            list.BackColor = Color.FromArgb(248, 250, 253);
            list.Font = UiTheme.Mono(9f);
            list.WordWrap = false;
            list.ScrollBars = RichTextBoxScrollBars.Vertical;
            Controls.Add(list);

            StringBuilder sb = new StringBuilder();
            foreach (Tweak t in tweaks)
            {
                sb.Append("[" + t.RiskLabel.PadRight(8) + "]  " + t.Name);
                if (t.Kind == TweakKind.Appx) sb.Append("   (Store app)");
                sb.AppendLine();
            }
            list.Text = sb.ToString();

            _restore = new CheckBox();
            _restore.Text = "Create a System Restore point first (recommended)";
            _restore.AutoSize = true;
            _restore.Location = new Point(24, 424);
            _restore.Checked = true;
            _restore.Font = UiTheme.Font(9.5f);
            Controls.Add(_restore);

            if (advanced > 0)
            {
                _acknowledge = new CheckBox();
                _acknowledge.Text =
                    "I understand that ADVANCED changes can break features I use,\r\n" +
                    "and I have read their descriptions.";
                _acknowledge.AutoSize = false;
                _acknowledge.Size = new Size(652, 44);
                _acknowledge.Location = new Point(24, 452);
                _acknowledge.ForeColor = UiTheme.Red;
                _acknowledge.Font = UiTheme.Font(9f, FontStyle.Bold);
                _acknowledge.CheckedChanged += delegate { UpdateEnabled(); };
                Controls.Add(_acknowledge);
            }

            Label note = new Label();
            note.AutoSize = false;
            note.Location = new Point(24, 504);
            note.Size = new Size(652, 34);
            note.ForeColor = UiTheme.Muted;
            note.Font = UiTheme.Font(8.5f);
            note.Text = "Every change is backed up first. Undo it later from the Backups tab, " +
                "or roll the whole PC back with the restore point if something breaks.";
            Controls.Add(note);

            Panel footer = new Panel();
            footer.Dock = DockStyle.Bottom;
            footer.Height = 56;
            footer.BackColor = Color.FromArgb(246, 248, 252);
            Controls.Add(footer);

            _apply = UiTheme.PrimaryButton("Apply changes");
            _apply.AutoSize = false;
            _apply.Size = new Size(150, 38);
            _apply.Location = new Point(430, 9);
            _apply.DialogResult = DialogResult.OK;
            footer.Controls.Add(_apply);

            Button cancel = UiTheme.SecondaryButton("Cancel");
            cancel.AutoSize = false;
            cancel.Size = new Size(110, 38);
            cancel.Location = new Point(590, 9);
            cancel.DialogResult = DialogResult.Cancel;
            footer.Controls.Add(cancel);

            AcceptButton = _apply;
            CancelButton = cancel;

            UpdateEnabled();
        }

        private void UpdateEnabled()
        {
            if (_apply == null) return;
            bool ok = _acknowledge == null || _acknowledge.Checked;
            _apply.Enabled = ok;
            _apply.BackColor = ok ? UiTheme.Accent : Color.FromArgb(160, 172, 192);
        }
    }
}
