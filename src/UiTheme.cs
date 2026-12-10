using System;
using System.Drawing;
using System.Windows.Forms;

namespace LeanWin
{
    public static class UiTheme
    {
        public static readonly Color Navy = Color.FromArgb(15, 27, 51);
        public static readonly Color NavyLight = Color.FromArgb(30, 48, 84);
        public static readonly Color Accent = Color.FromArgb(47, 111, 237);
        public static readonly Color AccentDark = Color.FromArgb(34, 88, 198);
        public static readonly Color Bg = Color.FromArgb(244, 246, 250);
        public static readonly Color Card = Color.White;
        public static readonly Color Border = Color.FromArgb(221, 227, 238);
        public static readonly Color Text = Color.FromArgb(23, 32, 51);
        public static readonly Color Muted = Color.FromArgb(103, 115, 138);
        public static readonly Color Green = Color.FromArgb(23, 166, 115);
        public static readonly Color Amber = Color.FromArgb(217, 138, 11);
        public static readonly Color Red = Color.FromArgb(214, 69, 69);

        public static Font Font(float size)
        {
            return new Font("Segoe UI", size, FontStyle.Regular);
        }

        public static Font Font(float size, FontStyle style)
        {
            return new Font("Segoe UI", size, style);
        }

        public static Font Mono(float size)
        {
            return new Font("Consolas", size, FontStyle.Regular);
        }

        public static Color RiskColor(RiskLevel risk)
        {
            switch (risk)
            {
                case RiskLevel.Safe: return Green;
                case RiskLevel.Moderate: return Amber;
                default: return Red;
            }
        }

        public static Button PrimaryButton(string text)
        {
            Button b = BaseButton(text);
            b.BackColor = Accent;
            b.ForeColor = Color.White;
            b.FlatAppearance.MouseOverBackColor = AccentDark;
            return b;
        }

        public static Button SecondaryButton(string text)
        {
            Button b = BaseButton(text);
            b.BackColor = Color.White;
            b.ForeColor = Text;
            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.BorderColor = Border;
            b.FlatAppearance.MouseOverBackColor = Color.FromArgb(236, 241, 250);
            return b;
        }

        public static Button LinkButton(string text)
        {
            Button b = BaseButton(text);
            b.BackColor = Color.Transparent;
            b.ForeColor = Accent;
            b.Font = Font(9f, FontStyle.Regular);
            return b;
        }

        private static Button BaseButton(string text)
        {
            Button b = new Button();
            b.Text = text;
            b.AutoSize = true;
            b.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            b.MinimumSize = new Size(0, 34);
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.Font = Font(9f, FontStyle.Bold);
            b.Cursor = Cursors.Hand;
            b.UseVisualStyleBackColor = false;
            b.Padding = new Padding(14, 0, 14, 0);
            b.Margin = new Padding(0, 0, 8, 0);
            return b;
        }

        public static Label FieldLabel(string text)
        {
            Label l = new Label();
            l.Text = text;
            l.AutoSize = true;
            l.ForeColor = Muted;
            l.Font = Font(8.5f, FontStyle.Bold);
            return l;
        }

        public static Label BodyLabel(string text)
        {
            Label l = new Label();
            l.Text = text;
            l.AutoSize = false;
            l.ForeColor = Text;
            l.Font = Font(9.5f, FontStyle.Regular);
            return l;
        }
    }
}
