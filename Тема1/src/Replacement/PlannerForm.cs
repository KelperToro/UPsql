using System;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using Replacement.Core;

namespace Replacement
{
    /// <summary>План замены оборудования и проверка расчёта по таблице Беллмана.</summary>
    public sealed class PlannerForm : Form
    {
        private static readonly Color Ink = Color.FromArgb(22, 47, 73);
        private static readonly Color Teal = Color.FromArgb(0, 111, 108);
        private static readonly CultureInfo Ru = CultureInfo.GetCultureInfo("ru-RU");
        private readonly TextBox period = Input("4"), price = Input("5000"), age = Input("0");
        private readonly TextBox tariffs = Input("1000; 1500; 2500; 4000");
        private readonly DataGridView schedule = Table(), values = Table();
        private readonly Label summary = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };

        /// <summary>Открывает форму с рассчитанным примером на четыре года.</summary>
        public PlannerForm()
        {
            Text = "01   /   Замена оборудования";
            Font = new Font("Segoe UI", 10);
            ForeColor = Ink;
            BackColor = Color.FromArgb(244, 248, 250);
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(920, 590);
            MinimumSize = new Size(800, 540);
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, Padding = new Padding(20) };
            foreach (int height in new[] { 48, 64, 74, 0, 54 })
                layout.RowStyles.Add(height == 0 ? new RowStyle(SizeType.Percent, 100) : new RowStyle(SizeType.Absolute, height));
            layout.Controls.Add(new Label { Text = "План замены оборудования", AutoSize = true, Font = new Font(Font.FontFamily, 18, FontStyle.Bold) });
            var inputs = Row(34, 33, 33);
            AddField(inputs, 0, "Срок, лет (1–50)", period);
            AddField(inputs, 1, "Стоимость замены, руб.", price);
            AddField(inputs, 2, "Возраст в начале, лет", age);
            layout.Controls.Add(inputs);
            var bottom = Row(69, 31);
            AddField(bottom, 0, "Годовые затраты с возраста 0 лет, руб. Разделитель — точка с запятой", tariffs);
            var button = new Button {
                Text = "Рассчитать план", ForeColor = Color.White, BackColor = Teal,
                FlatStyle = FlatStyle.Flat, Dock = DockStyle.Fill, Margin = new Padding(10, 14, 3, 10)
            };
            button.FlatAppearance.BorderSize = 0;
            button.Click += (s, e) => Calculate();
            bottom.Controls.Add(button, 1, 0);
            bottom.SetRowSpan(button, 2);
            layout.Controls.Add(bottom);
            var tabs = new TabControl { Dock = DockStyle.Fill };
            tabs.TabPages.Add("План по годам");
            tabs.TabPages[0].Controls.Add(schedule);
            tabs.TabPages.Add("Остаток затрат F(год, возраст)");
            tabs.TabPages[1].Controls.Add(values);
            layout.Controls.Add(tabs);
            summary.Font = new Font(Font, FontStyle.Bold);
            layout.Controls.Add(summary);
            Controls.Add(layout);
            AcceptButton = button;
            foreach (var box in new[] { period, price, age, tariffs })
                box.TextChanged += (s, e) => Reset("Данные изменились. Нажмите «Рассчитать план».", Ink);
            Calculate();
        }

        private static TextBox Input(string text) => new TextBox { Text = text, Dock = DockStyle.Fill };
        private static TableLayoutPanel Row(params int[] sizes)
        {
            var row = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = sizes.Length, Margin = Padding.Empty };
            row.RowStyles.Add(new RowStyle(SizeType.Absolute, 25));
            foreach (int size in sizes) row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, size));
            return row;
        }

        private static void AddField(TableLayoutPanel panel, int index, string title, TextBox input)
        {
            input.AccessibleName = title;
            panel.Controls.Add(new Label { Text = title, AutoSize = true }, index, 0);
            panel.Controls.Add(input, index, 1);
        }

        private static DataGridView Table()
        {
            var grid = new DataGridView {
                BackgroundColor = Color.White, ReadOnly = true, AllowUserToAddRows = false,
                AllowUserToDeleteRows = false, AllowUserToResizeRows = false, RowHeadersVisible = false,
                Dock = DockStyle.Fill, BorderStyle = BorderStyle.None, GridColor = Color.Gainsboro,
                ColumnHeadersHeight = 38, EnableHeadersVisualStyles = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false
            };
            grid.ColumnHeadersDefaultCellStyle.BackColor = Ink;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(210, 238, 237);
            grid.DefaultCellStyle.SelectionForeColor = Ink;
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(243, 248, 250);
            grid.RowTemplate.Height = 34;
            return grid;
        }

        private static void Column(DataGridView grid, string label, int weight)
        {
            grid.Columns.Add(new DataGridViewTextBoxColumn {
                HeaderText = label, SortMode = DataGridViewColumnSortMode.NotSortable,
                FillWeight = weight, MinimumWidth = weight, Width = weight
            });
        }

        private void Reset(string text, Color color)
        {
            schedule.Columns.Clear();
            values.Columns.Clear();
            summary.ForeColor = color;
            summary.Text = text;
        }

        private static string Money(decimal amount) => amount.ToString("#,0.00##########################", Ru);

        private void Calculate()
        {
            Reset("", Teal);
            Plan plan;
            try { plan = EquipmentOptimizer.ParseAndSolve(period.Text, price.Text, age.Text, tariffs.Text); }
            catch (Exception ex) when (ex is ArgumentException || ex is FormatException || ex is OverflowException)
            {
                Reset(ex is OverflowException ? "Слишком большая сумма для расчёта." : ex.Message, Color.Firebrick);
                return;
            }

            Column(schedule, "Год", 48);
            Column(schedule, "Возраст, лет", 100);
            Column(schedule, "Решение", 110);
            Column(schedule, "Покупка", 96);
            Column(schedule, "Эксплуатация", 116);
            Column(schedule, "За год", 94);
            Column(schedule, "Накоплено", 105);
            decimal total = 0;
            foreach (var year in plan.Years)
            {
                total += year.Cost;
                int index = schedule.Rows.Add(year.Number, year.StartAge, year.Replace ? "Заменить" : "Сохранить",
                    Money(year.Purchase), Money(year.Service), Money(year.Cost), Money(total));
                if (year.Replace) schedule.Rows[index].DefaultCellStyle.ForeColor = Teal;
            }

            Column(values, "Возраст", 102);
            for (int year = 1; year <= plan.Years.Count; year++) Column(values, "Год " + year, 114);
            for (int band = 0; band < plan.Rates; band++)
            {
                var cells = new object[plan.Years.Count + 1];
                cells[0] = band + (band == plan.Rates - 1 ? "+" : "");
                for (int year = 1; year <= plan.Years.Count; year++) cells[year] = Money(plan.Remaining(year, band));
                values.Rows.Add(cells);
            }
            summary.Text = "Минимум за весь срок   " + Money(plan.Minimum) + " руб.       •       Замен по плану   " + plan.Years.Count(y => y.Replace);
        }
    }
}
