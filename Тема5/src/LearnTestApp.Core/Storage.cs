using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace LearnTestApp.Core
{
    public sealed class Storage
    {
        private const string UsersFile = "users.json";
        private const string TopicsFile = "topics.json";
        private const string QuestionsFile = "questions.json";
        private const string ResultsFile = "results.json";
        private static readonly Encoding Utf8 = new UTF8Encoding(false, true);

        private readonly string _folder;
        private readonly string _lockName;
        private readonly JavaScriptSerializer _json = new JavaScriptSerializer();
        private readonly StringComparer _loginComparer = StringComparer.Ordinal;

        public Storage(string folder)
        {
            _folder = Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                + Path.DirectorySeparatorChar;
            using (var hash = SHA256.Create())
            {
                var locationHash = hash.ComputeHash(Encoding.UTF8.GetBytes(_folder.ToUpperInvariant()));
                _lockName = @"Local\LearnTestApp-" + BitConverter.ToString(locationHash).Replace("-", "");
            }
        }

        public Profile Register(string login, string password, string fullName)
        {
            login = NormalizeLogin(login, password);
            return Locked(() =>
            {
                var users = ReadUsers();
                if (users.Any(user => _loginComparer.Equals(user.Login, login)))
                    return null;

                var userRecord = new UserRecord
                {
                    Login = login,
                    FullName = string.IsNullOrWhiteSpace(fullName) ? login : fullName.Trim()
                };
                PasswordDigest.Set(userRecord, password);
                users.Add(userRecord);
                SaveUsers(users);
                return new Profile(userRecord.Login, userRecord.FullName);
            });
        }

        public Profile SignIn(string login, string password)
        {
            login = NormalizeLogin(login, password);
            return Locked(() =>
            {
                var users = ReadUsers();
                var userRecord = users.FirstOrDefault(user => _loginComparer.Equals(user.Login, login));
                if (userRecord == null || !PasswordDigest.Matches(userRecord, password))
                    return null;

                if (users.Any(user => user.Password != null))
                    SaveUsers(users);

                return new Profile(userRecord.Login, userRecord.FullName);
            });
        }

        public IReadOnlyList<Topic> LoadTopics()
        {
            return Locked(() => Read(TopicsFile, CourseCatalog.Topics, topic =>
                topic != null && HasText(topic.Title) && HasText(topic.Theory) && HasText(topic.Example)));
        }

        public QuizSession CreateQuiz(string topic)
        {
            if (!HasText(topic))
                throw new ArgumentException("Выберите тему для тестирования.", nameof(topic));

            var bank = Locked(() => Read(QuestionsFile, CourseCatalog.Questions, IsQuestionValid));
            var selected = bank.Where(question => string.Equals(question.Topic, topic, StringComparison.Ordinal)).ToList();
            if (selected.Count > 0)
                return new QuizSession(topic, selected, false);

            var general = bank.Where(question => !HasText(question.Topic)).ToList();
            return new QuizSession(topic, general.Count > 0 ? general : bank, bank.Count > 0);
        }

        public void AddResult(TestResult result)
        {
            if (!IsResultValid(result) || result.Total == 0 || !Guid.TryParse(result.AttemptId, out _))
                throw new ArgumentException("Недопустимый результат тестирования.", nameof(result));

            Locked(() =>
            {
                var results = ReadResults();
                if (results.All(attempt => attempt.AttemptId != result.AttemptId))
                {
                    results.Add(result);
                    Write(ResultsFile, results);
                }

                return true;
            });
        }

        public Statistics GetStatistics(string login)
        {
            var results = Locked(ReadResults);
            var personal = results.Where(attempt => _loginComparer.Equals(attempt.Login, login)).ToList();
            var recent = results.OrderByDescending(attempt => attempt.FinishedAt).Take(20).ToList();
            return new Statistics(personal, recent);
        }

        private List<UserRecord> ReadUsers()
        {
            var users = Read(UsersFile, () => new List<UserRecord>(), user =>
                user != null && HasText(user.Login) && HasText(user.FullName) && PasswordDigest.IsValid(user));
            if (users.Select(user => user.Login).Distinct(_loginComparer).Count() != users.Count)
                throw new StorageException(Path.Combine(_folder, UsersFile));

            return users;
        }

        private void SaveUsers(List<UserRecord> users)
        {
            foreach (UserRecord user in users.Where(user => user.Password != null))
                PasswordDigest.Set(user, user.Password);

            var entries = users.Select(user => new
            {
                user.Login,
                user.FullName,
                user.Salt,
                user.Hash,
                user.Iterations
            }).ToArray();
            Write(UsersFile, entries);
        }

        private List<TestResult> ReadResults()
        {
            return Read(ResultsFile, () => new List<TestResult>(), IsResultValid);
        }

        private static string NormalizeLogin(string login, string password)
        {
            if (!HasText(login) || !HasText(password))
                throw new ArgumentException("Заполните логин и пароль.");

            return login.Trim();
        }

        private static bool IsQuestionValid(Question item)
        {
            return item != null && HasText(item.Text)
                && item.Options != null && item.Options.Count >= 2 && item.Options.All(HasText)
                && item.Correct != null && item.Correct.Count > 0 && (item.Multiple || item.Correct.Count == 1)
                && item.Correct.Distinct().Count() == item.Correct.Count
                && item.Correct.All(index => index >= 0 && index < item.Options.Count);
        }

        private static bool IsResultValid(TestResult result)
        {
            return result != null && HasText(result.Login) && HasText(result.Topic) && result.Total >= 0
                && result.CorrectCount >= 0 && result.CorrectCount <= result.Total && result.SecondsSpent >= 0
                && result.FinishedAt != default(DateTime);
        }

        private static bool HasText(string text)
        {
            return !string.IsNullOrWhiteSpace(text);
        }

        private List<T> Read<T>(string file, Func<List<T>> missing, Predicate<T> valid)
        {
            string path = Path.Combine(_folder, file);
            string text;
            try
            {
                Directory.CreateDirectory(_folder);
                text = File.ReadAllText(path, Utf8);
            }
            catch (FileNotFoundException)
            {
                var initial = missing();
                Write(file, initial);
                return initial;
            }
            catch (Exception error) when (IsFileError(error) || error is DecoderFallbackException)
            {
                throw new StorageException(path, error);
            }

            try
            {
                string json = text.Trim();
                if (!json.StartsWith("[", StringComparison.Ordinal) || !json.EndsWith("]", StringComparison.Ordinal))
                    throw new InvalidDataException();

                var entries = _json.Deserialize<List<T>>(json);
                if (entries == null || !entries.TrueForAll(valid))
                    throw new InvalidDataException();

                return entries;
            }
            catch (Exception error) when (error is ArgumentException || error is FormatException
                || error is InvalidOperationException || error is InvalidDataException || error is OverflowException)
            {
                throw new StorageException(path, error);
            }
        }

        private void Write(string file, object data)
        {
            string path = Path.Combine(_folder, file);
            string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                byte[] json = Utf8.GetBytes(_json.Serialize(data));
                using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    stream.Write(json, 0, json.Length);
                    stream.Flush(true);
                }

                if (File.Exists(path))
                    File.Replace(temporary, path, null);
                else
                    File.Move(temporary, path);
            }
            catch (Exception error) when (IsFileError(error) || error is InvalidOperationException
                || error is ArgumentException)
            {
                throw new StorageException(path, error);
            }
            finally
            {
                try
                {
                    File.Delete(temporary);
                }
                catch (Exception error) when (IsFileError(error))
                {
                    // При сбое удаления временный файл не используется как источник данных.
                }
            }
        }

        private T Locked<T>(Func<T> action)
        {
            try
            {
                using (var mutex = new Mutex(false, _lockName))
                {
                    try
                    {
                        if (!mutex.WaitOne(TimeSpan.FromSeconds(15)))
                            throw new StorageException("Папка данных занята. Повторите операцию.", _folder);
                    }
                    catch (AbandonedMutexException)
                    {
                        // Система уже передала блокировку. Незавершённая запись оставила временный файл.
                    }

                    try
                    {
                        return action();
                    }
                    finally
                    {
                        mutex.ReleaseMutex();
                    }
                }
            }
            catch (Exception error) when (IsFileError(error))
            {
                throw new StorageException(_folder, error);
            }
        }

        private static bool IsFileError(Exception error)
        {
            return error is IOException || error is UnauthorizedAccessException || error is System.Security.SecurityException;
        }
    }

    public sealed class StorageException : Exception
    {
        internal StorageException(string path, Exception inner = null)
            : base("Не удалось прочитать или сохранить данные. Проверьте формат файла и доступ к папке.\n\n" + path, inner)
        {
        }

        internal StorageException(string message, string path)
            : base(message + "\n\n" + path)
        {
        }
    }
}
