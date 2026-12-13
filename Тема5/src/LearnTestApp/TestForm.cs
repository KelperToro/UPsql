using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using LearnTestApp.Core;

namespace LearnTestApp
{
    internal sealed class TestForm : Form
    {
        private readonly Storage _storage;
        private readonly string _login;
        private readonly QuizSession _session;
        private readonly Stopwatch _stopwatch = new Stopwatch();
        private readonly Timer _timer = new Timer { Interval = 1000 };
        private readonly Label _progress = Theme.Label("");
        private readonly Label _question = Theme.Section("");
        private readonly Label _instructions = Theme.Label("");
        private readonly Button _next = Theme.Button("Далее", true);
        private readonly FlowLayoutPanel _options = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            BackColor = Color.White,
            Padding = new Padding(10),
            Margin = new Padding(0, 0, 0, 16)
        };
        private TestResult _pendingResult;
        private bool _saved;

        internal TestForm(Storage storage, string login, QuizSession session)
        {
            _storage = storage;
            _login = login;
            _session = session;
            Theme.Apply(this, "Тестирование", new Size(760, 500), new Size(590, 420));

            var frame = Theme.Layout(1, 6, new Padding(24));
            for (int row = 0; row < 4; row++)
                frame.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            frame.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            frame.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var title = Theme.Title(session.Topic);
            frame.Controls.Add(title, 0, 0);
            _progress.Margin = new Padding(0, 4, 0, 16);
            _progress.ForeColor = Theme.Muted;
            frame.Controls.Add(_progress, 0, 1);
            frame.Controls.Add(_question, 0, 2);
            _instructions.ForeColor = Theme.Muted;
            _instructions.Margin = new Padding(0, 0, 0, 10);
            frame.Controls.Add(_instructions, 0, 3);
            frame.Controls.Add(_options, 0, 4);

            var actions = Theme.Actions();
            var cancel = Theme.Button("Прервать тест");
            cancel.Click += (sender, args) => Close();
            actions.Controls.Add(_next);
            actions.Controls.Add(cancel);
            frame.Controls.Add(actions, 0, 5);
            Controls.Add(frame);

            AcceptButton = _next;
            CancelButton = cancel;
            frame.SizeChanged += (sender, args) =>
            {
                var limit = new Size(Math.Max(1, frame.ClientSize.Width - frame.Padding.Horizontal), 0);
                _question.MaximumSize = limit;
                title.MaximumSize = limit;
            };
            _options.SizeChanged += (sender, args) => ResizeOptions();
            _next.Click += (sender, args) => SubmitAnswer();
            _timer.Tick += (sender, args) => UpdateProgress();
            Shown += (sender, args) =>
            {
                _stopwatch.Start();
                _timer.Start();
            };
            RenderQuestion();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_saved && e.CloseReason == CloseReason.UserClosing
                && MessageBox.Show(this, "Прервать тест и сбросить ответы?", "Тестирование",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
            {
                e.Cancel = true;
            }

            base.OnFormClosing(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _timer.Dispose();

            base.Dispose(disposing);
        }

        private void RenderQuestion()
        {
            Question question = _session.CurrentQuestion;
            UpdateProgress();
            _question.Text = question.Text;
            _instructions.Text = question.Multiple ? "Отметьте все подходящие варианты." : "Выберите один вариант.";
            _next.Text = _session.Answered + 1 == _session.Count ? "Завершить тест" : "Далее";

            _options.SuspendLayout();
            try
            {
                foreach (Control old in _options.Controls.Cast<Control>().ToArray())
                    old.Dispose();

                for (int index = 0; index < question.Options.Count; index++)
                {
                    ButtonBase option = question.Multiple ? (ButtonBase)new CheckBox() : new RadioButton();
                    option.Text = question.Options[index];
                    option.UseMnemonic = false;
                    option.Tag = index;
                    option.AutoSize = true;
                    option.Margin = new Padding(0, 0, 0, 12);
                    _options.Controls.Add(option);
                }

                ResizeOptions();
            }
            finally
            {
                _options.ResumeLayout();
            }

            ActiveControl = _next;
        }

        private void ResizeOptions()
        {
            int width = Math.Max(1, _options.ClientSize.Width - _options.Padding.Horizontal
                - SystemInformation.VerticalScrollBarWidth);
            foreach (Control option in _options.Controls)
                option.MaximumSize = new Size(width, 0);
        }

        private void UpdateProgress()
        {
            int number = Math.Min(_session.Answered + 1, _session.Count);
            string bank = _session.UsesGeneralBank ? "Общий банк     " : "";
            _progress.Text = $"{bank}Вопрос {number} из {_session.Count}     Время {Theme.Duration(_stopwatch.Elapsed)}";
        }

        private void SubmitAnswer()
        {
            if (_pendingResult != null)
            {
                SaveResult();
                return;
            }

            var selection = new List<int>();
            foreach (Control option in _options.Controls)
            {
                bool selected = option is CheckBox check ? check.Checked : ((RadioButton)option).Checked;
                if (selected)
                    selection.Add((int)option.Tag);
            }

            if (!_session.TryAnswer(selection))
            {
                if (MessageBox.Show(this, "Не выбран ни один вариант. Ответить пустым?", "Подтверждение",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                    return;

                _session.TryAnswer(selection, allowEmpty: true);
            }

            if (_session.CurrentQuestion != null)
            {
                RenderQuestion();
                return;
            }

            _timer.Stop();
            _stopwatch.Stop();
            UpdateProgress();
            _pendingResult = _session.BuildResult(_login, _stopwatch.Elapsed, DateTime.UtcNow);
            _options.Enabled = false;
            SaveResult();
        }

        private void SaveResult()
        {
            try
            {
                _storage.AddResult(_pendingResult);
                _saved = true;
                MessageBox.Show(this,
                    $"Верных ответов: {_pendingResult.CorrectCount} из {_pendingResult.Total}\n" +
                    $"Результат: {_pendingResult.Percent():0.#}%\nВремя: {Theme.Duration(_stopwatch.Elapsed)}",
                    "Тест завершён", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DialogResult = DialogResult.OK;
            }
            catch (StorageException error)
            {
                _next.Text = "Повторить сохранение";
                Theme.Error(this, error);
            }
        }
    }
}
