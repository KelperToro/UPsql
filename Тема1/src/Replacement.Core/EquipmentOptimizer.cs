using System;
using System.Globalization;
using System.Linq;

namespace Replacement.Core
{
    /// <summary>Оптимизация затрат при покупке в начале года без ликвидационной стоимости.</summary>
    public static class EquipmentOptimizer
    {
        /// <summary>Читает данные формы. Дробные суммы допускают точку или запятую.</summary>
        public static Plan ParseAndSolve(string term, string price, string age, string tariffs)
        {
            if (!int.TryParse(term, out int years))
                throw new FormatException("Срок должен быть целым числом от 1 до 50.");
            if (!int.TryParse(age, out int initial))
                throw new FormatException("Введите начальный возраст в полных годах.");
            if (string.IsNullOrWhiteSpace(tariffs))
                throw new FormatException("Укажите хотя бы один тариф на эксплуатацию.");
            var rates = tariffs.Split(';').Select((part, i) => Amount(part, "Тариф для возраста " + i)).ToArray();
            return Solve(years, Amount(price, "Стоимость замены"), initial, rates);
        }

        private static decimal Amount(string text, string field)
        {
            var normalized = (text ?? "").Trim().Replace(',', '.');
            if (!decimal.TryParse(normalized, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
                CultureInfo.InvariantCulture, out decimal amount) || amount < 0)
                throw new FormatException(field + " — введите неотрицательное число без разделителей тысяч.");
            return amount;
        }

        /// <summary>Заполняет таблицу снизу вверх и восстанавливает решения с первого года.
        /// При равной стоимости предпочтение отдаётся сохранению оборудования.</summary>
        public static Plan Solve(int years, decimal price, int initialAge, params decimal[] rates)
        {
            if (years < 1 || years > 50) throw new ArgumentException("Срок должен составлять от 1 до 50 лет.");
            if (initialAge < 0) throw new ArgumentException("Начальный возраст не может быть отрицательным.");
            if (price < 0) throw new ArgumentException("Стоимость замены не может быть отрицательной.");
            if (rates == null || rates.Length == 0 || rates.Any(rate => rate < 0))
                throw new ArgumentException("Нужен непустой список неотрицательных тарифов.");

            int last = rates.Length - 1;
            // После конца срока будущие затраты равны нулю для любого возраста.
            var future = new decimal[years + 1, rates.Length];
            var buy = new bool[years, rates.Length];
            for (int t = years - 1; t >= 0; t--)
            {
                decimal fresh = price + rates[0] + future[t + 1, Math.Min(1, last)];
                for (int s = 0; s <= last; s++)
                {
                    decimal old = rates[s] + future[t + 1, Math.Min(s + 1, last)];
                    buy[t, s] = fresh < old;
                    future[t, s] = Math.Min(old, fresh);
                }
            }

            var steps = new Year[years];
            long age = initialAge;
            for (int t = 0; t < years; t++)
            {
                int band = (int)Math.Min(age, last);
                bool replace = buy[t, band];
                steps[t] = new Year(t + 1, age, replace, replace ? price : 0, rates[replace ? 0 : band]);
                age = replace ? 1 : age + 1;
            }
            return new Plan(steps, future);
        }
    }
}
