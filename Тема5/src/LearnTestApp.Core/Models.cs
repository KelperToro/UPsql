using System;
using System.Collections.Generic;

namespace LearnTestApp.Core
{
    public sealed class Topic
    {
        public string Title { get; set; }
        public string Theory { get; set; }
        public string Example { get; set; }

        public override string ToString()
        {
            return Title;
        }
    }

    public sealed class Question
    {
        public string Topic { get; set; }
        public string Text { get; set; }
        // Старые файлы вопросов можно читать без пояснений.
        public string Explanation { get; set; }
        public List<string> Options { get; set; }
        public List<int> Correct { get; set; }
        public bool Multiple { get; set; }
    }

    public sealed class Profile
    {
        internal Profile(string login, string fullName)
        {
            Login = login;
            FullName = fullName;
        }

        public string Login { get; }
        public string FullName { get; }
    }

    public sealed class TestResult
    {
        public string AttemptId { get; set; }
        public string Login { get; set; }
        public string Topic { get; set; }
        public int Total { get; set; }
        public int CorrectCount { get; set; }
        public int SecondsSpent { get; set; }
        public DateTime FinishedAt { get; set; }

        public decimal Percent()
        {
            return Total == 0 ? 0m : 100m * CorrectCount / Total;
        }
    }
}
