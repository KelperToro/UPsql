using System;
using System.Drawing;
using System.Windows.Forms;

namespace OptimizationSuite
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new StartForm());
        }
    }

    internal sealed class StartForm : Form
    {
        public StartForm()
        {
            Text = "УП.02   /   Темы 1 и 2";
            Font = new Font("Segoe UI", 10);
            ForeColor = Color.FromArgb(22, 47, 73);
            BackColor = Color.FromArgb(244, 248, 250);
            ClientSize = new Size(550, 313);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            var panel = new TableLayoutPanel {
                Dock = DockStyle.Fill, RowCount = 5, ColumnCount = 1, Padding = new Padding(24)
            };
            panel.Controls.Add(new Label {
                Text = "Задачи оптимизации", Font = new Font(Font.FontFamily, 19, FontStyle.Bold),
                AutoSize = true, Margin = new Padding(0, 0, 0, 16)
            });
            AddOption(panel, "01     Замена оборудования", "План покупок и расходы по годам",
                () => new Replacement.PlannerForm());
            AddOption(panel, "02     Кратчайшие пути", "Матрица расстояний и маршрут на схеме",
                () => new GraphPathFinder.MainForm());
            Controls.Add(panel);
        }

        private void AddOption(TableLayoutPanel panel, string title, string hint, Func<Form> create)
        {
            var button = new Button {
                Text = title, Dock = DockStyle.Top, Height = 48, FlatStyle = FlatStyle.Flat,
                TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(14, 0, 0, 0),
                BackColor = Color.FromArgb(0, 111, 108), ForeColor = Color.White, Font = new Font(Font, FontStyle.Bold)
            };
            button.FlatAppearance.BorderSize = 0;
            button.Click += (sender, args) =>
            {
                using (var window = create()) window.ShowDialog(this);
            };
            panel.Controls.Add(button);
            panel.Controls.Add(new Label { AutoSize = true, Text = hint, Margin = new Padding(4, 3, 0, 14) });
        }
    }
}
