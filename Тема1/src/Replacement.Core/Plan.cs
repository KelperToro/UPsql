using System.Collections.Generic;

namespace Replacement.Core
{
    /// <summary>Действие в начале года и связанные с ним денежные потоки.</summary>
    public sealed class Year
    {
        internal Year(int number, long age, bool replace, decimal purchase, decimal service)
        {
            Number = number;
            StartAge = age;
            Replace = replace;
            Purchase = purchase;
            Service = service;
        }

        /// <summary>Номер года, начиная с единицы.</summary>
        public int Number { get; }
        /// <summary>Фактический возраст до решения, даже за пределами таблицы тарифов.</summary>
        public long StartAge { get; }
        /// <summary>Нужно ли приобрести новое оборудование в начале года.</summary>
        public bool Replace { get; }
        /// <summary>Цена приобретения или ноль, если оборудование оставлено.</summary>
        public decimal Purchase { get; }
        /// <summary>Затраты на работу оборудования за этот год.</summary>
        public decimal Service { get; }
        /// <summary>Сумма затрат за год.</summary>
        public decimal Cost => Purchase + Service;
    }

    /// <summary>Календарный план и минимальные расходы из каждого состояния.</summary>
    public sealed class Plan
    {
        private readonly decimal[,] costs;
        internal Plan(Year[] years, decimal[,] table)
        {
            Years = System.Array.AsReadOnly(years);
            costs = table;
            Minimum = Remaining(1, years[0].StartAge);
        }

        /// <summary>Решения в хронологическом порядке.</summary>
        public IReadOnlyList<Year> Years { get; }
        /// <summary>Минимум для начального возраста и всего срока.</summary>
        public decimal Minimum { get; }
        /// <summary>Количество возрастных тарифов. Последний действует далее без изменений.</summary>
        public int Rates => costs.GetLength(1);

        /// <summary>Значение F для года от 1 до N и возраста от 0 лет.</summary>
        public decimal Remaining(int year, long age)
        {
            if (year < 1 || year > Years.Count) throw new System.ArgumentOutOfRangeException(nameof(year));
            if (age < 0) throw new System.ArgumentOutOfRangeException(nameof(age));
            return costs[year - 1, (int)System.Math.Min(age, Rates - 1)];
        }
    }
}
