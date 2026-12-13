using System;
using System.Linq;
using Replacement.Core;
using static Replacement.Core.EquipmentOptimizer;

internal static class Program
{
    private static void Check(bool success, string scenario)
    {
        if (!success) throw new Exception(scenario);
    }

    private static void Invalid(Action action)
    {
        try { action(); }
        catch (ArgumentException) { return; }
        catch (FormatException) { return; }
        throw new Exception("Пропущен некорректный ввод.");
    }

    // Независимая проверка: перебор всех 2^N последовательностей решений.
    private static decimal Enumerate(int n, int age, decimal price, decimal[] rates)
    {
        decimal best = decimal.MaxValue;
        for (int mask = 0; mask < (1 << n); mask++)
        {
            int a = age;
            decimal paid = 0;
            for (int year = 0; year < n; year++)
            {
                if ((mask & (1 << year)) != 0) { paid += price; a = 0; }
                paid += rates[Math.Min(a, rates.Length - 1)];
                a++;
            }
            best = Math.Min(best, paid);
        }
        return best;
    }

    private static void Main()
    {
        var control = Solve(4, 5000, 0, 1000, 1500, 2500, 4000);
        Check(control.Minimum == 9000 && control.Years.All(y => !y.Replace), "Четыре года без покупки");
        var cheap = Solve(4, 3000, 0, 1000, 1500, 2500, 4000);
        Check(cheap.Minimum == 8000 && cheap.Years[2].Replace && cheap.Years[3].StartAge == 1, "Покупка в 3-м году");
        Check(Solve(1, 45, 99, 5, 80).Minimum == 50, "Один год");
        var flat = Solve(50, 0, int.MaxValue, 7);
        Check(flat.Minimum == 350 && flat.Years.Last().StartAge == 2147483696L && flat.Years.All(y => !y.Replace), "Один тариф и равенство");
        Check(Solve(4, 2, 1, 0, 0).Minimum == 0, "Нулевая эксплуатация");
        Check(ParseAndSolve("2", "7,55", "0", "1,5; 2.75").Minimum == 4.25m, "Дробные тарифы");
        Invalid(() => Solve(0, 0, 0, 1));
        Invalid(() => Solve(51, 0, 0, 1));
        Invalid(() => Solve(2, 0, -1, 1));
        Invalid(() => Solve(2, -1, 0, 1));
        Invalid(() => Solve(2, 0, 0, -1));
        Invalid(() => Solve(2, 0, 0));
        Invalid(() => ParseAndSolve("a", "1", "2", "4"));
        foreach (var text in new[] { "", "7;;1", "NaN", "1;abc", "8;1;", "-0,1" })
            Invalid(() => ParseAndSolve("1", "2", "3", text));

        var random = new Random(204);
        for (int i = 0; i < 400; i++)
        {
            int n = random.Next(1, 9), age = random.Next(0, 12);
            decimal price = random.Next(100) / 10m;
            var rates = Enumerable.Range(0, random.Next(1, 8)).Select(_ => random.Next(200) / 10m).ToArray();
            var plan = Solve(n, price, age, rates);
            Check(plan.Minimum == Enumerate(n, age, price, rates), "Оптимальность " + i);
            Check(plan.Minimum == plan.Years.Sum(y => y.Cost), "Баланс " + i);
            foreach (var y in plan.Years)
            {
                Check(y.StartAge == age, "Возраст");
                Check(y.Service == rates[y.Replace ? 0 : Math.Min(age, rates.Length - 1)], "Тариф");
                age = y.Replace ? 1 : age + 1;
            }
        }
        Console.WriteLine("OK 1: контрольные случаи и 400 сравнений с полным перебором.");
    }
}
