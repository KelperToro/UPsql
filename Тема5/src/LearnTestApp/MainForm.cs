using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using LearnTestApp.Core;

namespace LearnTestApp
{
    internal sealed class MainForm : Form
    {
        private readonly Storage _storage;
        private readonly Profile _profile;
        private readonly ListBox _topicList = new ListBox
        {
            Dock = DockStyle.Fill,
            IntegralHeight = false,
            Margin = new Padding(0, 0, 0, 10),
            BackColor = Color.White,
            ForeColor = Theme.Ink,
            AccessibleName = "Темы обучения"
        };
        private readonly Button _learn = Theme.Button("Открыть материал", true);
        private readonly Button _test = Theme.Button("Начать тест");
        private readonly Label _statistics = Theme.Label("");
        private readonly DataGridView _history = new DataGridView();
        private IReadOnlyList<Topic> _topics = Array.Empty<Topic>();

        internal MainForm(Storage storage, Profile profile)
        {
            _storage = storage;
            _profile = profile;
            Theme.Apply(this, "Учебный практикум", new Size(920, 660), new Size(790, 560));

            var frame = Theme.Layout(1, 8, new Padding(24));
            frame.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            frame.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            frame.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            frame.RowStyles.Add(new RowStyle(SizeType.Percent, 36F));
            frame.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            frame.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            frame.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            frame.RowStyles.Add(new RowStyle(SizeType.Percent, 64F));

            var header = Theme.Layout(2, 1, Padding.Empty);
            header.AutoSize = true;
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            header.Controls.Add(Theme.Title("Темы и результаты"), 0, 0);
            var logOut = Theme.Button("Выйти из профиля");
            logOut.Margin = Padding.Empty;
            logOut.Click += (sender, args) => Close();
            header.Controls.Add(logOut, 1, 0);
            frame.Controls.Add(header, 0, 0);

            var name = Theme.Label(profile.FullName);
            name.ForeColor = Theme.Muted;
            name.Margin = new Padding(0, 2, 0, 20);
            frame.Controls.Add(name, 0, 1);
            frame.Controls.Add(Theme.Section("Темы обучения"), 0, 2);
            frame.Controls.Add(_topicList, 0, 3);

            var actions = Theme.Actions();
            actions.Margin = new Padding(0, 0, 0, 16);
            actions.Controls.Add(_learn);
            actions.Controls.Add(_test);
            frame.Controls.Add(actions, 0, 4);

            _statistics.Margin = new Padding(0, 0, 0, 20);
            frame.Controls.Add(_statistics, 0, 5);
            frame.Controls.Add(Theme.Section("Последние результаты всех пользователей"), 0, 6);
            SetupHistory();
            frame.Controls.Add(_history, 0, 7);
            Controls.Add(frame);

            _topicList.SelectedIndexChanged += (sender, args) => EnableActions();
            _topicList.DoubleClick += (sender, args) => OpenLesson();
            _learn.Click += (sender, args) => OpenLesson();
            _test.Click += (sender, args) => OpenTest();
            EnableActions();
            Shown += (sender, args) => ReadDashboard();
        }

        private void ReadDashboard()
        {
            try
            {
                _topics = _storage.LoadTopics();
                foreach (Topic topic in _topics)
                    _topicList.Items.Add(topic);

                if (_topics.Count > 0)
                    _topicList.SelectedIndex = 0;
                else
                    _topicList.Items.Add("Список тем пуст.");
            }
            catch (StorageException error)
            {
                _topicList.Items.Add("Темы недоступны.");
                Theme.Error(this, error);
            }

            RefreshStatistics();
        }

        private void EnableActions()
        {
            _learn.Enabled = _test.Enabled = _topicList.SelectedItem is Topic;
        }

        private void OpenLesson()
        {
            if (!(_topicList.SelectedItem is Topic))
                return;

            using (var lesson = new LearnForm(_topics, _topicList.SelectedIndex))
                lesson.ShowDialog(this);
        }

        private void OpenTest()
        {
            if (!(_topicList.SelectedItem is Topic topic))
                return;

            try
            {
                QuizSession quiz = _storage.CreateQuiz(topic.Title);
                if (quiz.Count == 0)
                {
                    MessageBox.Show(this, "Банк вопросов пуст. Добавьте вопросы, чтобы начать тест.",
                        "Тестирование", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                using (var test = new TestForm(_storage, _profile.Login, quiz))
                {
                    if (test.ShowDialog(this) == DialogResult.OK)
                        RefreshStatistics();
                }
            }
            catch (StorageException error)
            {
                Theme.Error(this, error);
            }
        }

        private void RefreshStatistics()
        {
            try
            {
                Statistics statistics = _storage.GetStatistics(_profile.Login);
                _statistics.Text = statistics.AttemptCount == 0
                    ? "Попыток тестирования пока не было."
                    : $"Ваши попытки: {statistics.AttemptCount}     Средний результат: {statistics.AveragePercent:0.#}%     Лучший: {statistics.BestPercent:0.#}%";

                _history.Rows.Clear();
                foreach (TestResult result in statistics.Recent)
                {
                    _history.Rows.Add(result.FinishedAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm"), result.Login,
                        result.Topic, $"{result.CorrectCount} из {result.Total} · {result.Percent():0.#}%",
                        Theme.Duration(TimeSpan.FromSeconds(result.SecondsSpent)));
                }
            }
            catch (StorageException error)
            {
                _history.Rows.Clear();
                _statistics.Text = "Статистика недоступна.";
                Theme.Error(this, error);
            }
        }

        private void SetupHistory()
        {
            _history.Dock = DockStyle.Fill;
            _history.Margin = Padding.Empty;
            _history.BackgroundColor = Color.White;
            _history.GridColor = Theme.Border;
            _history.BorderStyle = BorderStyle.FixedSingle;
            _history.ColumnHeadersVisible = true;
            _history.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            _history.ColumnHeadersDefaultCellStyle.BackColor = Theme.Selection;
            _history.ColumnHeadersDefaultCellStyle.ForeColor = Theme.Ink;
            _history.EnableHeadersVisualStyles = false;
            _history.DefaultCellStyle.ForeColor = Theme.Ink;
            _history.DefaultCellStyle.SelectionBackColor = Theme.Selection;
            _history.DefaultCellStyle.SelectionForeColor = Theme.Ink;
            _history.AllowUserToAddRows = false;
            _history.AllowUserToDeleteRows = false;
            _history.AllowUserToResizeRows = false;
            _history.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            _history.RowHeadersVisible = false;
            _history.ReadOnly = true;
            _history.MultiSelect = false;
            _history.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _history.AccessibleName = "Последние результаты всех пользователей";
            AddHistoryColumn("Дата и время", 26F);
            AddHistoryColumn("Логин", 18F);
            AddHistoryColumn("Тема", 28F);
            AddHistoryColumn("Результат", 19F);
            AddHistoryColumn("Время", 9F);
        }

        private void AddHistoryColumn(string caption, float weight)
        {
            _history.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = caption,
                SortMode = DataGridViewColumnSortMode.NotSortable,
                FillWeight = weight
            });
        }
    }
}
