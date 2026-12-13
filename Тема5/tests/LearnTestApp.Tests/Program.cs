using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using LearnTestApp.Core;

namespace LearnTestApp.Tests
{
    internal static class Program
    {
        private const string Basics = "Основы C#";
        private const string Collections = "Массивы и коллекции";
        private const string Databases = "Базы данных";
        private const string Login = "student";
        private static readonly DateTime Date = new DateTime(2026, 9, 17, 7, 0, 0, DateTimeKind.Utc);

        private static int Main()
        {
            Console.OutputEncoding = Encoding.UTF8;
            var cases = new (string Name, Action<TestProfile> Run)[]
            {
                ("Стартовый материал и банк", StarterFiles),
                ("Контрольный тест по C#: 100%", BasicsFullScore),
                ("Контрольный тест по БД: 50%", DatabasesHalfScore),
                ("Разбор после завершения и совместимость со старым банком", AnswerReview),
                ("Пустой банк и общий банк", EmptyAndGeneralBank),
                ("Все ответы неверны: 0%, попытка сохранена", AllWrong),
                ("Подтверждение пустых ответов", EmptyAnswers),
                ("Точное совпадение при множественном выборе", MatchingAnswerSets),
                ("Прерывание сеанса", AbandonedAttempt),
                ("Регистрация, отказ при дубликате и проверка пароля", Profiles),
                ("История, средний и лучший процент", StatisticsForDifferentLengths),
                ("Чтение данных версии из архива", LegacyFiles),
                ("Повреждённые JSON-файлы", BrokenJsonIsPreserved),
                ("Потеря доступа к файлу во время записи и повторное сохранение", RetryAfterWriteFailure),
                ("Параллельное сохранение из двух экземпляров", ConcurrentSaves)
            };

            int failed = 0;
            foreach (var item in cases)
            {
                try
                {
                    using (var profile = new TestProfile())
                        item.Run(profile);

                    Console.WriteLine("[OK] " + item.Name);
                }
                catch (Exception error)
                {
                    failed++;
                    Console.Error.WriteLine("[FAIL] " + item.Name + Environment.NewLine + error);
                }
            }

            Console.WriteLine($"Проверок: {cases.Length}. Успешно: {cases.Length - failed}. Ошибок: {failed}.");
            return failed == 0 ? 0 : 1;
        }

        private static void StarterFiles(TestProfile profile)
        {
            var topics = profile.Store.LoadTopics();
            Equal(3, topics.Count);
            Check(topics.Any(topic => topic.Title == Basics));
            Check(topics.Any(topic => topic.Title == Collections));
            Check(topics.Any(topic => topic.Title == Databases));
            Check(topics.All(topic => topic.Theory.Length > 0 && topic.Example.Length > 0));
            Equal(6, profile.Store.CreateQuiz("Произвольная тема").Count);
            Check(File.Exists(profile.File("topics.json")));
            Check(File.Exists(profile.File("questions.json")));
            File.WriteAllText(profile.File("topics.json"), "[]");
            Equal(0, profile.Store.LoadTopics().Count);
            Equal("[]", File.ReadAllText(profile.File("topics.json")));
        }

        private static void BasicsFullScore(TestProfile profile)
        {
            QuizSession test = profile.Store.CreateQuiz(Basics);
            Equal(2, test.Count);
            Check(!test.UsesGeneralBank);
            Select(test, "do-while");
            Select(test, "bool", "int");
            TestResult result = test.BuildResult(Login, TimeSpan.FromSeconds(64), Date);
            Equal(2, result.CorrectCount);
            Equal(100m, result.Percent());
            Equal(64, result.SecondsSpent);
        }

        private static void DatabasesHalfScore(TestProfile profile)
        {
            QuizSession test = profile.Store.CreateQuiz(Databases);
            Select(test, "SELECT");
            Select(test, "Сортировку строк");
            TestResult result = Finish(test);
            Equal(1, result.CorrectCount);
            Equal(50m, result.Percent());
        }

        private static void AnswerReview(TestProfile profile)
        {
            QuizSession test = profile.Store.CreateQuiz(Databases);
            Select(test, "SELECT");
            Throws<InvalidOperationException>(() => test.Review());
            Select(test, "Сортировку строк");
            string review = test.Review();
            Check(review.Contains("Верно — SELECT") && review.Contains("Сортировку строк"));
            Check(review.Contains("Уникальность записи") && review.Contains("ORDER BY"));
            profile.Store.AddResult(Finish(test));
            Check(!File.ReadAllText(profile.File("results.json")).Contains("ORDER BY"));
            File.WriteAllText(profile.File("questions.json"),
                "[{\"Text\":\"Пример\",\"Options\":[\"Да\",\"Нет\"],\"Correct\":[0]}]");
            var old = profile.Store.CreateQuiz(Basics);
            Check(old.TryAnswer(Array.Empty<int>(), allowEmpty: true));
            Check(old.Review().Contains("Ответ пропущен") && old.Review().Contains("Правильный ответ — Да"));
        }

        private static void EmptyAndGeneralBank(TestProfile profile)
        {
            QuizSession fallback = profile.Store.CreateQuiz("Дополнительная тема");
            Equal(6, fallback.Count);
            Check(fallback.UsesGeneralBank);
            File.WriteAllText(profile.File("questions.json"), "[" +
                "{\"Topic\":\"Базы данных\",\"Text\":\"Вопрос по теме\",\"Options\":[\"Да\",\"Нет\"],\"Correct\":[0]}," +
                "{\"Text\":\"Общий вопрос\",\"Options\":[\"Да\",\"Нет\"],\"Correct\":[0]}]");
            QuizSession general = profile.Store.CreateQuiz(Basics);
            Equal(1, general.Count);
            Equal("Общий вопрос", general.CurrentQuestion.Text);
            Check(general.UsesGeneralBank);

            File.WriteAllText(profile.File("questions.json"), "[]");
            QuizSession empty = profile.Store.CreateQuiz(Basics);
            Equal(0, empty.Count);
            Check(empty.CurrentQuestion == null);
            Check(!empty.UsesGeneralBank);
            Throws<InvalidOperationException>(() => Finish(empty));
            Equal("[]", File.ReadAllText(profile.File("questions.json")));
            Equal(0, profile.Store.GetStatistics(Login).AttemptCount);
        }

        private static void AllWrong(TestProfile profile)
        {
            QuizSession test = profile.Store.CreateQuiz(Databases);
            Select(test, "INSERT");
            Select(test, "Сортировку строк");
            var result = Finish(test);
            Equal(0m, result.Percent());
            profile.Store.AddResult(result);
            var statistics = profile.Store.GetStatistics(Login);
            Equal(1, statistics.AttemptCount);
            Equal(0m, statistics.AveragePercent);
        }

        private static void EmptyAnswers(TestProfile profile)
        {
            QuizSession test = profile.Store.CreateQuiz(Databases);
            var question = test.CurrentQuestion;
            Check(!test.TryAnswer(Array.Empty<int>()));
            Equal(0, test.Answered);
            Check(ReferenceEquals(question, test.CurrentQuestion));
            Check(test.TryAnswer(Array.Empty<int>(), allowEmpty: true));
            Equal(1, test.Answered);
            Check(test.TryAnswer(Array.Empty<int>(), allowEmpty: true));
            Equal(0m, Finish(test).Percent());
        }

        private static void MatchingAnswerSets(TestProfile profile)
        {
            QuizSession partial = profile.Store.CreateQuiz(Basics);
            Select(partial, "do-while");
            Select(partial, "int");
            Equal(50m, Finish(partial).Percent());

            QuizSession excessive = profile.Store.CreateQuiz(Basics);
            Select(excessive, "do-while");
            Select(excessive, "bool", "int", "object");
            Equal(50m, Finish(excessive).Percent());
        }

        private static void AbandonedAttempt(TestProfile profile)
        {
            QuizSession test = profile.Store.CreateQuiz(Basics);
            Select(test, "do-while");
            Throws<InvalidOperationException>(() => Finish(test));
            Equal(0, new Storage(profile.Folder).GetStatistics(Login).AttemptCount);
        }

        private static void Profiles(TestProfile profile)
        {
            const string password = "Учебный пароль № 12";
            var user = profile.Store.Register("  student  ", password, "Анастасия");
            Equal(Login, user.Login);
            Equal("Анастасия", user.FullName);
            Check(profile.Store.Register(Login, "Попытка сменить пароль", null) == null);
            var reopened = new Storage(profile.Folder);
            Check(reopened.SignIn(Login, "Неверный пароль") == null);
            Equal(Login, reopened.SignIn(Login, password).Login);
            var other = reopened.Register("another", password, "");
            Equal("another", other.FullName);
            string json = File.ReadAllText(profile.File("users.json"));
            Check(!json.Contains(password) && !json.Contains("\"Password\""));
            var salts = Regex.Matches(json, "\"Salt\"\\s*:\\s*\"([^\"]+)\"").Cast<Match>()
                .Select(match => match.Groups[1].Value).ToArray();
            Equal(2, salts.Length);
            Check(salts[0] != salts[1]);
            Equal(0, reopened.GetStatistics(Login).AttemptCount);
        }

        private static void StatisticsForDifferentLengths(TestProfile profile)
        {
            AddSample(profile.Store, Login, 2, 2, Date);
            AddSample(profile.Store, Login, 4, 3, Date.AddSeconds(1));
            AddSample(profile.Store, "another", 4, 1, Date.AddSeconds(2));
            var statistics = new Storage(profile.Folder).GetStatistics(Login);
            Equal(2, statistics.AttemptCount);
            Equal(87.5m, statistics.AveragePercent);
            Equal(100m, statistics.BestPercent);
            Equal(3, statistics.Recent.Count);
            Equal("another", statistics.Recent[0].Login);
        }

        private static void LegacyFiles(TestProfile profile)
        {
            const string legacy = "[{\"Login\":\"student\",\"Password\":\"старый пароль\",\"FullName\":\"Наталья\"}]";
            string usersFile = profile.File("users.json");
            File.WriteAllText(usersFile, legacy);
            Check(profile.Store.SignIn(Login, "другой пароль") == null);
            Equal(legacy, File.ReadAllText(usersFile));
            Equal("Наталья", profile.Store.SignIn(Login, "старый пароль").FullName);
            Check(!File.ReadAllText(usersFile).Contains("старый пароль"));
            Equal(Login, new Storage(profile.Folder).SignIn(Login, "старый пароль").Login);

            const string oldResults = "[{\"Login\":\"student\",\"Topic\":\"Основы C#\",\"Total\":2," +
                "\"CorrectCount\":1,\"SecondsSpent\":70,\"FinishedAt\":\"2026-09-17T10:00:00+03:00\"}]";
            File.WriteAllText(profile.File("results.json"), oldResults);
            Equal(50m, profile.Store.GetStatistics(Login).BestPercent);
            AddSample(profile.Store, Login, 2, 2, Date.AddSeconds(1));
            Equal(2, new Storage(profile.Folder).GetStatistics(Login).AttemptCount);
        }

        private static void BrokenJsonIsPreserved(TestProfile profile)
        {
            string[] fileNames = { "users.json", "topics.json", "questions.json", "results.json" };
            foreach (string file in fileNames)
                File.WriteAllText(profile.File(file), "[{\"обрыв\":");

            Throws<StorageException>(() => profile.Store.Register(Login, "пароль", null));
            Throws<StorageException>(() => profile.Store.LoadTopics());
            Throws<StorageException>(() => profile.Store.CreateQuiz(Basics));
            Throws<StorageException>(() => AddSample(profile.Store, Login, 1, 1, Date));
            foreach (string file in fileNames)
                Equal("[{\"обрыв\":", File.ReadAllText(profile.File(file)));

            File.WriteAllText(profile.File("questions.json"), "[{\"Text\":\"Вопрос без вариантов\"}]");
            Throws<StorageException>(() => profile.Store.CreateQuiz(Basics));
            Equal("[{\"Text\":\"Вопрос без вариантов\"}]", File.ReadAllText(profile.File("questions.json")));
        }

        private static void RetryAfterWriteFailure(TestProfile profile)
        {
            AddSample(profile.Store, Login, 2, 1, Date);
            QuizSession test = profile.Store.CreateQuiz(Databases);
            Select(test, "SELECT");
            Select(test, "Уникальность записи");
            TestResult result = Finish(test);
            string path = profile.File("results.json");
            string original = File.ReadAllText(path);
            using (File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                Throws<StorageException>(() => profile.Store.AddResult(result));

            Equal(original, File.ReadAllText(path));
            Check(!Directory.EnumerateFiles(profile.Folder, "*.tmp").Any());
            profile.Store.AddResult(result);
            profile.Store.AddResult(result);
            Equal(2, profile.Store.GetStatistics(Login).AttemptCount);
        }

        private static void ConcurrentSaves(TestProfile profile)
        {
            Task first = Task.Run(() => AddSample(profile.Store, Login, 1, 1, Date));
            Task second = Task.Run(() => AddSample(new Storage(profile.Folder), Login, 2, 1, Date));
            Task.WaitAll(first, second);
            Equal(2, profile.Store.GetStatistics(Login).AttemptCount);
        }

        private static void Select(QuizSession test, params string[] labels)
        {
            var selected = labels.Select(label => test.CurrentQuestion.Options.IndexOf(label)).ToArray();
            Check(selected.All(index => index >= 0));
            Check(test.TryAnswer(selected));
        }

        private static TestResult Finish(QuizSession test)
        {
            return test.BuildResult(Login, TimeSpan.FromSeconds(70), Date);
        }

        private static void AddSample(Storage store, string login, int total, int correct, DateTime date)
        {
            store.AddResult(new TestResult
            {
                AttemptId = Guid.NewGuid().ToString(),
                Login = login,
                Topic = Basics,
                Total = total,
                CorrectCount = correct,
                SecondsSpent = 70,
                FinishedAt = date
            });
        }

        private static void Check(bool condition)
        {
            if (!condition)
                throw new InvalidOperationException("Условие проверки не выполнено.");
        }

        private static void Equal<T>(T expected, T actual)
        {
            if (!Equals(expected, actual))
                throw new InvalidOperationException($"Ожидалось «{expected}», получено «{actual}».");
        }

        private static void Throws<T>(Action action) where T : Exception
        {
            try
            {
                action();
            }
            catch (T)
            {
                return;
            }

            throw new InvalidOperationException($"Ожидалась ошибка {typeof(T).Name}.");
        }

        private sealed class TestProfile : IDisposable
        {
            internal TestProfile()
            {
                Folder = Path.Combine(Path.GetTempPath(), "LearnTestApp.Tests", Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(Folder);
                Store = new Storage(Folder);
            }

            internal string Folder { get; }
            internal Storage Store { get; }

            internal string File(string name)
            {
                return Path.Combine(Folder, name);
            }

            public void Dispose()
            {
                Directory.Delete(Folder, true);
            }
        }
    }
}
