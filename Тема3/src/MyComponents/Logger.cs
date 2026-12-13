using System;
using System.IO;
using System.Text;

namespace MyComponents
{
    /// <summary>Файловый журнал. Методы возвращают false, если запись невозможна.</summary>
    public sealed class Logger
    {
        private readonly string path;
        private static readonly object Gate = new object();

        /// <summary>Указывает журнал. По умолчанию используется app.log рядом с программой.</summary>
        public Logger(string file = null)
        {
            path = Path.GetFullPath(file ?? Path.Combine(Path.GetDirectoryName(typeof(Logger).Assembly.Location), "app.log"));
        }

        /// <summary>Записывает информационное событие.</summary>
        public bool Info(string details) => Write("INFO", details);

        /// <summary>Записывает предупреждение.</summary>
        public bool Warn(string details) => Write("WARN", details);

        /// <summary>Записывает ошибку.</summary>
        public bool Error(string details) => Write("ERROR", details);

        private bool Write(string level, string details)
        {
            string message = (details ?? "").Replace('\r', ' ').Replace('\n', ' ');
            string line = $"{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss zzz} [{level}] {message}";
            lock (Gate)
            {
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    File.AppendAllText(path, line + Environment.NewLine, Encoding.UTF8);
                    return true;
                }
                catch (IOException) { return false; }
                catch (UnauthorizedAccessException) { return false; }
            }
        }
    }
}
