using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace GraphPathFinder.Core
{
    /// <summary>Чтение весов и списка рёбер из текстового представления.</summary>
    public static class GraphInput
    {
        /// <summary>Читает конечный неотрицательный вес с точкой или запятой в дробной части.</summary>
        /// <param name="value">Текст веса одного ребра.</param>
        /// <exception cref="FormatException">Вес не является допустимым числом.</exception>
        public static double ParseWeight(string value)
        {
            if (value == null ||
                !double.TryParse(value.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double weight) ||
                double.IsNaN(weight) || double.IsInfinity(weight))
            {
                throw new FormatException("Вес ребра не является числом. Введите конечное число.");
            }
            if (weight < 0)
                throw new FormatException("Отрицательные веса рёбер не допускаются.");

            return weight;
        }

        /// <summary>Читает число вершин и список строк с двумя именами и весом ребра.</summary>
        /// <param name="reader">Источник текста. Метод оставляет его открытым.</param>
        /// <exception cref="FormatException">Неверный заголовок, строка ребра или вес.</exception>
        public static GraphModel Read(TextReader reader)
        {
            if (reader == null)
                throw new ArgumentNullException(nameof(reader));

            if (!int.TryParse(reader.ReadLine(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int count) ||
                count < 1 || count > GraphModel.MaximumVertexCount)
            {
                throw LineError(1, "укажите число вершин от 1 до 12.");
            }

            var names = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var edges = new Dictionary<(string First, string Second), double>();
            string line;
            int lineNumber = 1;
            while ((line = reader.ReadLine()) != null)
            {
                lineNumber++;
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                var parts = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length != 3)
                    throw LineError(lineNumber, "ожидаются два имени и вес ребра.");

                string first = parts[0];
                string second = parts[1];
                if (first == second)
                    throw LineError(lineNumber, "вершины ребра должны различаться.");
                if (seen.Add(first))
                    names.Add(first);
                if (seen.Add(second))
                    names.Add(second);
                if (names.Count > count)
                    throw LineError(lineNumber, "имён вершин больше, чем указано в первой строке.");

                double weight;
                try
                {
                    weight = ParseWeight(parts[2]);
                }
                catch (FormatException error)
                {
                    throw LineError(lineNumber, error.Message);
                }

                var key = string.CompareOrdinal(first, second) < 0 ? (first, second) : (second, first);
                if (edges.TryGetValue(key, out double previousWeight) && previousWeight != weight)
                    throw LineError(lineNumber, "для этого ребра уже задан другой вес.");

                edges[key] = weight;
            }

            var defaultNames = GraphModel.WithDefaultNames(count).Names;
            if (names.All(defaultNames.Contains))
            {
                names = defaultNames.ToList();
            }
            else
            {
                for (int suffix = 1; names.Count < count; suffix++)
                {
                    string name = "V" + suffix.ToString(CultureInfo.InvariantCulture);
                    if (seen.Add(name))
                        names.Add(name);
                }
            }

            var graph = new GraphModel(names);
            foreach (var edge in edges)
                graph.SetWeight(names.IndexOf(edge.Key.First), names.IndexOf(edge.Key.Second), edge.Value);

            return graph;
        }

        private static FormatException LineError(int lineNumber, string message) =>
            new FormatException($"Строка {lineNumber}: {message}");
    }
}
