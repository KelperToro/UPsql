using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using MyComponents;
using ReadingRoom;

internal static class Program
{
    private sealed class TestForm : ReadingForm
    {
        internal TestForm(Logger journal) : base(journal)
        {
            ShowInTaskbar = false;
            Opacity = 0;
            StartPosition = FormStartPosition.Manual;
            Location = new System.Drawing.Point(SystemInformation.VirtualScreen.Right + 100, 0);
        }

        protected override bool ShowWithoutActivation => true;
    }

    private static void Check(bool success, string scenario)
    {
        if (!success) throw new Exception(scenario);
    }

    private static IEnumerable<T> Find<T>(Control parent) where T : Control
    {
        foreach (Control child in parent.Controls)
        {
            if (child is T typed) yield return typed;
            foreach (var nested in Find<T>(child)) yield return nested;
        }
    }

    [STAThread]
    private static void Main()
    {
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        Check(typeof(Logger).Assembly.GetName().Version == new Version(1, 0, 0, 0), "Версия");
        Check(!Validator.IsNonEmpty(null) && !Validator.IsNonEmpty("  ") && Validator.IsNonEmpty(" А"), "Текст");
        foreach (var input in new[] { "1", "1000", " 456 " }) Check(Validator.IsIntInRange(input, 1, 1000), input);
        foreach (var input in new[] { "0", "1001", "2.5", "abc", "" }) Check(!Validator.IsIntInRange(input, 1, 1000), input);
        Check(Validator.IsDouble("3.4") && Validator.IsDouble("3,4") && !Validator.IsDouble("NaN")
            && !Validator.IsDouble("Infinity") && !Validator.IsDouble("1,2.3"), "Вещественные числа");
        Check(Validator.MatchesPattern("А12", @"^А\d{2}$") && !Validator.MatchesPattern("x", "["), "Шаблон");
        Check(Formatter.Date(new DateTime(2026, 2, 1)) == "01.02.2026", "Дата");
        Check(Formatter.Money(12.5m) == "12,50 руб." && Formatter.Percent(.125) == "12,5%", "Числа");
        Check(Formatter.Truncate("книга", 0) == "" && Formatter.Truncate("книга", 1) == "…"
            && Formatter.Truncate("книга", 3) == "кн…" && Formatter.Truncate("книга", 5) == "книга", "Обрезка");
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".log");
        try
        {
            var log = new Logger(path);
            Check(log.Error("Тест\nзаписи"), "Файл журнала");
            using (var form = new TestForm(log))
            {
                form.Show();
                var fields = Find<LabeledTextBox>(form).ToArray();
                var chart = Find<SimpleBarChart>(form).Single();
                var add = Find<Button>(form).Single(b => b.Text.StartsWith("Добавить"));
                int before = chart.Items.Count, changes = 0;
                fields[1].ValidationChanged += (sender, args) => changes++;
                fields[1].Text = "0";
                add.PerformClick();
                Check(!fields[1].IsValid && chart.Items.Count == before, "Отклонение ввода");
                fields[1].Text = "1000";
                add.PerformClick();
                Check(changes == 2 && chart.Items.Count == before + 1 && chart.Items.Last().Value == 1000, "Добавление");
                fields[1].Text = "1";
                add.PerformClick();
                chart.SetData(chart.Items);
                Check(chart.Items.Count == before + 1 && chart.Items.Last().Value == 1, "Обновление и копия данных");
                form.Close();
            }
            var lines = File.ReadAllLines(path);
            foreach (string level in new[] { "INFO", "WARN", "ERROR" })
                Check(lines.Any(x => x.Contains("[" + level + "]")), level);
            Check(lines[0].EndsWith("Тест записи"), "Многострочный ввод");
        }
        finally { File.Delete(path); }
        Console.WriteLine("OK 3: API, границы, журнал и добавление через форму.");
    }
}
