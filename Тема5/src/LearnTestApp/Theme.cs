using System;
using System.Drawing;
using System.Windows.Forms;

namespace LearnTestApp
{
    internal static class Theme
    {
        internal static readonly Color Ink = Color.FromArgb(25, 48, 73);
        internal static readonly Color Muted = Color.FromArgb(71, 96, 117);
        internal static readonly Color Surface = Color.FromArgb(242, 247, 251);
        internal static readonly Color Border = Color.FromArgb(186, 206, 220);
        internal static readonly Color Teal = Color.FromArgb(0, 110, 108);
        internal static readonly Color Selection = Color.FromArgb(223, 242, 241);
        internal static readonly Font BodyFont = new Font("Segoe UI", 10F);
        private static readonly Font TitleFont = new Font("Segoe UI", 19F, FontStyle.Bold);
        private static readonly Font SectionFont = new Font("Segoe UI", 11F, FontStyle.Bold);
        internal static readonly Font CodeFont = new Font("Consolas", 10F);

        internal static void Apply(Form form, string title, Size clientSize, Size minimumSize)
        {
            form.Font = BodyFont;
            form.ForeColor = Ink;
            form.BackColor = Surface;
            form.AutoScaleMode = AutoScaleMode.Font;
            form.Text = title;
            form.ClientSize = clientSize;
            form.MinimumSize = minimumSize;
            form.StartPosition = FormStartPosition.CenterParent;
        }

        internal static TableLayoutPanel Layout(int columns, int rows, Padding padding)
        {
            return new TableLayoutPanel
            {
                ColumnCount = columns,
                RowCount = rows,
                Dock = DockStyle.Fill,
                GrowStyle = TableLayoutPanelGrowStyle.FixedSize,
                Margin = Padding.Empty,
                Padding = padding
            };
        }

        internal static Label Title(string text)
        {
            return new Label
            {
                Text = text,
                AutoSize = true,
                UseMnemonic = false,
                Font = TitleFont,
                Margin = new Padding(0, 0, 0, 3)
            };
        }

        internal static Label Section(string text)
        {
            return new Label
            {
                Text = text,
                UseMnemonic = false,
                AutoSize = true,
                Font = SectionFont,
                Margin = new Padding(0, 0, 0, 8)
            };
        }

        internal static Label Label(string text)
        {
            return new Label { Text = text, AutoSize = true, UseMnemonic = false, Margin = Padding.Empty };
        }

        internal static Button Button(string text, bool primary = false)
        {
            var button = new Button
            {
                Text = text,
                AutoSize = true,
                UseVisualStyleBackColor = false,
                FlatStyle = FlatStyle.Flat,
                ForeColor = primary ? Color.White : Ink,
                BackColor = primary ? Teal : Color.White,
                Padding = new Padding(12, 4, 12, 4),
                Margin = new Padding(0, 0, 8, 0)
            };
            button.FlatAppearance.BorderColor = primary ? Teal : Border;
            return button;
        }

        internal static FlowLayoutPanel Actions()
        {
            return new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                Dock = DockStyle.Fill,
                Margin = Padding.Empty
            };
        }

        internal static void Error(IWin32Window owner, Exception error)
        {
            MessageBox.Show(owner, error.Message, "Проверьте данные", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        internal static string Duration(TimeSpan elapsed)
        {
            return string.Format("{0:00}:{1:00}", Math.Floor(elapsed.TotalMinutes), elapsed.Seconds);
        }
    }
}
