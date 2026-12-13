using System;
using System.Drawing;
using System.Windows.Forms;
using LearnTestApp.Core;

namespace LearnTestApp
{
    internal sealed class ReviewForm : Form
    {
        internal ReviewForm(TestResult result, string details)
        {
            Theme.Apply(this, "Разбор ответов", new Size(740, 490), new Size(550, 370));
            var panel = Theme.Layout(1, 4, new Padding(22));
            panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            string elapsed = Theme.Duration(TimeSpan.FromSeconds(result.SecondsSpent));
            panel.Controls.Add(Theme.Title($"Результат   {result.Percent():0.#}%"), 0, 0);
            var score = Theme.Section($"Верных ответов   {result.CorrectCount} из {result.Total}      Время   {elapsed}");
            score.ForeColor = Theme.Teal;
            panel.Controls.Add(score, 0, 1);
            var answers = new TextBox
            {
                Multiline = true, ReadOnly = true, Dock = DockStyle.Fill,
                Text = details, BackColor = Color.White, ForeColor = Theme.Ink,
                ScrollBars = ScrollBars.Vertical, WordWrap = true, TabStop = false,
                BorderStyle = BorderStyle.FixedSingle, AccessibleName = "Вопросы и пояснения",
                Margin = new Padding(0, 8, 0, 16)
            };
            panel.Controls.Add(answers, 0, 2);
            var done = Theme.Button("К списку тем", true);
            done.DialogResult = DialogResult.OK;
            done.Anchor = AnchorStyles.Right;
            panel.Controls.Add(done, 0, 3);
            Controls.Add(panel);
            AcceptButton = CancelButton = done;
            ActiveControl = done;
        }
    }
}
