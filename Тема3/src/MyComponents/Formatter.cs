using System;
using System.Globalization;

namespace MyComponents
{
    /// <summary>Единообразное представление значений в русскоязычном интерфейсе.</summary>
    public static class Formatter
    {
        private static readonly CultureInfo Russian = CultureInfo.GetCultureInfo("ru-RU");

        /// <summary>Сумма в рублях с двумя знаками после запятой.</summary>
        public static string Money(decimal amount) => amount.ToString("N2", Russian) + " руб.";

        /// <summary>Календарная дата с четырёхзначным годом.</summary>
        public static string Date(DateTime day) => day.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);

        /// <summary>Доля единицы в процентах с одним знаком после запятой.</summary>
        public static string Percent(double ratio) => (ratio * 100).ToString("F1", Russian) + "%";

        /// <summary>Ограничивает число текстовых элементов с учётом многоточия.</summary>
        public static string Truncate(string text, int limit)
        {
            if (limit < 0) throw new ArgumentOutOfRangeException(nameof(limit));
            if (limit == 0 || string.IsNullOrEmpty(text)) return string.Empty;
            int[] starts = StringInfo.ParseCombiningCharacters(text);
            return starts.Length <= limit ? text : text.Substring(0, starts[limit - 1]) + "…";
        }
    }
}
