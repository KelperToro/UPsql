using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using LearnTestApp.Core;

namespace LearnTestApp
{
    internal sealed class LearnForm : Form
    {
        private readonly IReadOnlyList<Topic> _topics;
        private readonly Label _title = Theme.Title("");
        private readonly Label _position = Theme.Label("");
        private readonly TextBox _theory = ReadingArea(Theme.BodyFont, true);
        private readonly TextBox _example = ReadingArea(Theme.CodeFont, false);
        private readonly Button _previous = Theme.Button("Предыдущая");
        private readonly Button _next = Theme.Button("Следующая", true);
        private int _index;

        internal LearnForm(IReadOnlyList<Topic> topics, int index)
        {
            _topics = topics;
            _index = index;
            Theme.Apply(this, "Материал занятия", new Size(800, 620), new Size(630, 510));
            _theory.AccessibleName = "Теория";
            _example.AccessibleName = "Пример кода";
            _position.ForeColor = Theme.Muted;
            _position.Margin = new Padding(0, 0, 0, 16);

            var frame = Theme.Layout(1, 7, new Padding(24));
            frame.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            frame.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            frame.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            frame.RowStyles.Add(new RowStyle(SizeType.Percent, 54F));
            frame.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            frame.RowStyles.Add(new RowStyle(SizeType.Percent, 46F));
            frame.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            frame.Controls.Add(_title, 0, 0);
            frame.Controls.Add(_position, 0, 1);
            frame.Controls.Add(Theme.Section("Теория"), 0, 2);
            frame.Controls.Add(_theory, 0, 3);
            frame.Controls.Add(Theme.Section("Пример кода"), 0, 4);
            frame.Controls.Add(_example, 0, 5);

            var actions = Theme.Actions();
            var close = Theme.Button("Закрыть");
            close.Click += (sender, args) => Close();
            actions.Controls.Add(_previous);
            actions.Controls.Add(_next);
            actions.Controls.Add(close);
            frame.Controls.Add(actions, 0, 6);
            Controls.Add(frame);

            CancelButton = close;
            _previous.Click += (sender, args) => ChangeTopic(-1);
            _next.Click += (sender, args) => ChangeTopic(1);
            RenderTopic();
        }

        private static TextBox ReadingArea(Font font, bool wrap)
        {
            return new TextBox
            {
                Font = font,
                Multiline = true,
                ReadOnly = true,
                WordWrap = wrap,
                ScrollBars = wrap ? ScrollBars.Vertical : ScrollBars.Both,
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                ForeColor = Theme.Ink,
                Margin = new Padding(0, 0, 0, 14)
            };
        }

        private void ChangeTopic(int step)
        {
            _index += step;
            RenderTopic();
        }

        private void RenderTopic()
        {
            Topic topic = _topics[_index];
            _title.Text = topic.Title;
            _position.Text = $"Тема {_index + 1} из {_topics.Count}";
            _theory.Text = WindowsLines(topic.Theory);
            _example.Text = WindowsLines(topic.Example);
            _previous.Enabled = _index > 0;
            _next.Enabled = _index < _topics.Count - 1;
        }

        private static string WindowsLines(string text)
        {
            return text.Replace("\r\n", "\n").Replace("\n", Environment.NewLine);
        }
    }
}
