using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace MyComponents
{
    /// <summary>Правила проверки пользовательского ввода без привязки к формам.</summary>
    public static class Validator
    {
        /// <summary>Есть хотя бы один символ, отличный от пробельного.</summary>
        public static bool IsNonEmpty(string text) => !string.IsNullOrWhiteSpace(text);

        /// <summary>Обе границы допустимы. Обратный интервал считается пустым.</summary>
        public static bool IsIntInRange(string text, int min, int max) =>
            int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value)
            && min <= value && value <= max;

        /// <summary>Принимает конечные числа с точкой или запятой и без разделителей тысяч.</summary>
        public static bool IsDouble(string text) =>
            double.TryParse(text?.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double value)
            && !double.IsInfinity(value) && !double.IsNaN(value);

        /// <summary>Проверяет совпадение. Ошибочный шаблон и превышение лимита времени дают false.</summary>
        public static bool MatchesPattern(string text, string pattern)
        {
            if (text == null || pattern == null) return false;
            try { return Regex.IsMatch(text, pattern, RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(200)); }
            catch (RegexMatchTimeoutException) { return false; }
            catch (ArgumentException) { return false; }
        }
    }
}
