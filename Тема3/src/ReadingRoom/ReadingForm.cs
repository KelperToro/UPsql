using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using MyComponents;

namespace ReadingRoom
{
    public sealed class ReadingForm : Form
    {
        private readonly LabeledTextBox section = new LabeledTextBox {
            Caption = "Раздел библиотеки", Text = "Поэзия", Dock = DockStyle.Fill,
            ValidationRule = s => Validator.IsNonEmpty(s) ? "" : "Укажите раздел."
        };
        private readonly LabeledTextBox amount = new LabeledTextBox {
            Caption = "Выдано книг за месяц", Text = "18", Dock = DockStyle.Fill,
            ValidationRule = s => Validator.IsIntInRange(s, 1, 1000) ? "" : "Введите целое число от 1 до 1000."
        };
        private readonly SimpleBarChart chart = new SimpleBarChart { Dock = DockStyle.Fill };
        private readonly Label summary = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight };
        private readonly Label status = new Label { Dock = DockStyle.Fill, AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft };
        private readonly Logger log;

        public ReadingForm() : this(new Logger()) { }

        public ReadingForm(Logger journal)
        {
            log = journal;
            Text = "03   /   Библиотека компонентов";
            Font = new Font("Segoe UI", 10);
            ForeColor = Color.FromArgb(22, 47, 73);
            BackColor = Color.FromArgb(244, 248, 250);
            ClientSize = new Size(920, 550);
            MinimumSize = new Size(830, 510);
            StartPosition = FormStartPosition.CenterScreen;
            var grid = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(20), ColumnCount = 2, RowCount = 3 };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 290));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 60));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            grid.Controls.Add(new Label {
                Text = "Выдача книг", Font = new Font(Font.FontFamily, 18, FontStyle.Bold),
                Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft
            }, 0, 0);
            summary.Font = new Font(Font, FontStyle.Bold);
            grid.Controls.Add(summary, 1, 0);
            var actions = new TableLayoutPanel { ColumnCount = 1, RowCount = 6, Dock = DockStyle.Fill, Padding = new Padding(0, 6, 12, 0) };
            foreach (int h in new[] { 88, 88, 52, 52, 52 })
                actions.RowStyles.Add(new RowStyle(SizeType.Absolute, h));
            actions.Controls.Add(section);
            actions.Controls.Add(amount);
            var save = ActionButton("Добавить или обновить", SaveSection, true);
            actions.Controls.Add(save);
            AcceptButton = save;
            actions.Controls.Add(ActionButton("Показать сводку", ShowReport, false));
            actions.Controls.Add(ActionButton("Очистить диаграмму", ClearChart, false));
            grid.Controls.Add(actions, 0, 1);
            grid.Controls.Add(chart, 1, 1);
            grid.Controls.Add(status, 0, 2);
            grid.SetColumnSpan(status, 2);
            Controls.Add(grid);
            section.ValidationChanged += ShowChange;
            amount.ValidationChanged += ShowChange;
            RefreshData(new[] { Pair("Проза", 42), Pair("Наука", 27), Pair("Искусство", 15), Pair("История", 31) });
            Record("Загружен пример. Для изменения раздела введите его название и новое количество.");
            FormClosed += (s, e) => log.Info("Окно закрыто.");
        }

        private static KeyValuePair<string, double> Pair(string name, double value) =>
            new KeyValuePair<string, double>(name, value);

        private static Button ActionButton(string text, EventHandler click, bool primary)
        {
            var button = new Button { Dock = DockStyle.Fill, Text = text, FlatStyle = FlatStyle.Flat,
                BackColor = primary ? Color.FromArgb(0, 111, 108) : Color.White,
                ForeColor = primary ? Color.White : Color.FromArgb(22, 47, 73) };
            button.FlatAppearance.BorderSize = 0;
            button.Click += click;
            return button;
        }

        private void Record(string message, bool warning = false)
        {
            bool written = warning ? log.Warn(message) : log.Info(message);
            status.ForeColor = warning || !written ? Color.Firebrick : ForeColor;
            status.Text = written ? message : "Журнал недоступен. " + message;
        }

        private void ShowChange(object sender, EventArgs e)
        {
            var box = (LabeledTextBox)sender;
            Record(box.Caption + (box.IsValid ? " — ввод принят." : " — проверьте значение."), !box.IsValid);
        }

        private void RefreshData(IEnumerable<KeyValuePair<string, double>> rows)
        {
            chart.SetData(rows);
            summary.Text = $"Разделов   {chart.Items.Count}        •        Выдано книг   {chart.Items.Sum(x => x.Value)}";
        }

        private void SaveSection(object sender, EventArgs e)
        {
            if (!section.IsValid || !amount.IsValid)
            {
                Record("Исправьте отмеченные поля.", true);
                return;
            }
            var item = Pair(section.Text.Trim(), int.Parse(amount.Text, System.Globalization.CultureInfo.InvariantCulture));
            var rows = chart.Items.ToList();
            int found = rows.FindIndex(row => StringComparer.OrdinalIgnoreCase.Equals(row.Key, item.Key));
            if (found < 0) rows.Add(item);
            else rows[found] = item;
            RefreshData(rows);
            Record($"{(found < 0 ? "Добавлен" : "Обновлён")} раздел «{Formatter.Truncate(item.Key, 40)}». Выдано книг — {item.Value}.");
        }

        private void ShowReport(object sender, EventArgs e)
        {
            if (chart.Items.Count == 0) { Record("Для сводки нужен хотя бы один раздел.", true); return; }
            var leader = chart.Items.OrderByDescending(row => row.Value).First();
            double count = chart.Items.Sum(row => row.Value);
            string report = $"Сводка на {Formatter.Date(DateTime.Today)}\n\n" +
                $"Лидирует раздел «{Formatter.Truncate(leader.Key, 32)}».\n" +
                $"Его доля выдачи — {Formatter.Percent(leader.Value / count)}.\n" +
                $"Расходы на обработку при 2,50 руб. за книгу — {Formatter.Money((decimal)count * 2.5m)}";
            Record("Сформирована сводка.");
            MessageBox.Show(this, report, "Отчёт за месяц", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void ClearChart(object sender, EventArgs e)
        {
            if (!ConfirmHelper.Ask(this, "Удалить все разделы с диаграммы?"))
            {
                Record("Очистка отменена.");
                return;
            }
            RefreshData(Array.Empty<KeyValuePair<string, double>>());
            Record("Диаграмма очищена.");
        }
    }
}
