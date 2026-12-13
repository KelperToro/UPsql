using System;
using System.Collections.Generic;
using System.Linq;

namespace LearnTestApp.Core
{
    public sealed class QuizSession
    {
        private readonly List<Question> _questions;
        private readonly List<string> _review = new List<string>();
        private readonly string _attemptId = Guid.NewGuid().ToString("D");
        private int _correct;

        internal QuizSession(string topic, List<Question> questions, bool usesGeneralBank)
        {
            Topic = topic;
            _questions = questions;
            UsesGeneralBank = usesGeneralBank;
        }

        public string Topic { get; }
        public bool UsesGeneralBank { get; }
        public int Count => _questions.Count;
        public int Answered { get; private set; }
        public Question CurrentQuestion => Answered < Count ? _questions[Answered] : null;

        public bool TryAnswer(IEnumerable<int> options, bool allowEmpty = false)
        {
            Question question = CurrentQuestion;
            if (question == null)
                throw new InvalidOperationException("В сеансе нет открытых вопросов.");

            var selection = new HashSet<int>(options);
            if (selection.Count == 0 && !allowEmpty)
                return false;

            if ((!question.Multiple && selection.Count > 1)
                || selection.Any(index => index < 0 || index >= question.Options.Count))
                throw new ArgumentException("Недопустимый вариант ответа.", nameof(options));

            bool right = selection.SetEquals(question.Correct);
            if (right)
                _correct++;

            string given = selection.Count == 0 ? "Ответ пропущен" :
                string.Join(", ", selection.OrderBy(i => i).Select(i => question.Options[i]));
            string expected = string.Join(", ", question.Correct.Select(i => question.Options[i]));
            string note = $"{Answered + 1}. {question.Text}\r\n" +
                (right ? "Верно — " + given : $"Ваш ответ — {given}\r\nПравильный ответ — {expected}");
            if (!string.IsNullOrWhiteSpace(question.Explanation))
                note += "\r\n" + question.Explanation;
            _review.Add(note);
            Answered++;
            return true;
        }

        /// <summary>Пояснения доступны после последнего вопроса и не записываются в общую историю.</summary>
        public string Review()
        {
            if (Count == 0 || Answered != Count)
                throw new InvalidOperationException("Сначала завершите тест.");
            return string.Join("\r\n\r\n", _review);
        }

        public TestResult BuildResult(string login, TimeSpan duration, DateTime finishedAt)
        {
            if (Count == 0 || Answered != Count)
                throw new InvalidOperationException("Завершите тест перед сохранением результата.");

            return new TestResult
            {
                AttemptId = _attemptId,
                Login = login,
                Topic = Topic,
                Total = Count,
                CorrectCount = _correct,
                SecondsSpent = (int)duration.TotalSeconds,
                FinishedAt = finishedAt
            };
        }
    }

    public sealed class Statistics
    {
        internal Statistics(List<TestResult> personal, IReadOnlyList<TestResult> recent)
        {
            AttemptCount = personal.Count;
            AveragePercent = personal.Count == 0 ? 0m : personal.Average(attempt => attempt.Percent());
            BestPercent = personal.Count == 0 ? 0m : personal.Max(attempt => attempt.Percent());
            Recent = recent;
        }

        public int AttemptCount { get; }
        public decimal AveragePercent { get; }
        public decimal BestPercent { get; }
        public IReadOnlyList<TestResult> Recent { get; }
    }
}
