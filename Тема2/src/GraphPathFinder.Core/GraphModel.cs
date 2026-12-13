using System;
using System.Collections.Generic;
using System.Linq;

namespace GraphPathFinder.Core
{
    /// <summary>Неориентированный взвешенный граф без петель.</summary>
    public sealed class GraphModel
    {
        /// <summary>Допустимый максимум вершин в графе.</summary>
        public const int MaximumVertexCount = 12;

        private readonly double?[,] weights;

        /// <summary>Создаёт граф с указанными именами и без рёбер.</summary>
        /// <param name="names">От одного до двенадцати уникальных имён.</param>
        public GraphModel(IEnumerable<string> names)
        {
            if (names == null)
                throw new ArgumentNullException(nameof(names));

            var vertices = names.Take(MaximumVertexCount + 1).ToArray();
            if (vertices.Length < 1 || vertices.Length > MaximumVertexCount)
                throw new ArgumentOutOfRangeException(nameof(names), "Число вершин должно быть от 1 до 12.");
            if (vertices.Any(string.IsNullOrWhiteSpace) || vertices.Distinct(StringComparer.Ordinal).Count() != vertices.Length)
                throw new ArgumentException("Имена вершин должны быть непустыми и уникальными.", nameof(names));

            Names = Array.AsReadOnly(vertices);
            weights = new double?[vertices.Length, vertices.Length];
        }

        /// <summary>Имена вершин в порядке строк матрицы смежности.</summary>
        public IReadOnlyList<string> Names { get; }

        /// <summary>Число вершин графа.</summary>
        public int VertexCount => Names.Count;

        /// <summary>Создаёт пустой граф с именами латинскими буквами от A.</summary>
        /// <param name="count">Количество вершин.</param>
        public static GraphModel WithDefaultNames(int count)
        {
            if (count < 1 || count > MaximumVertexCount)
                throw new ArgumentOutOfRangeException(nameof(count), "Число вершин должно быть от 1 до 12.");

            return new GraphModel(Enumerable.Range(0, count).Select(index => ((char)('A' + index)).ToString()));
        }

        /// <summary>Возвращает вес ребра или null, если между вершинами нет ребра.</summary>
        /// <param name="first">Индекс первой вершины.</param>
        /// <param name="second">Индекс второй вершины.</param>
        public double? GetWeight(int first, int second) => weights[first, second];

        /// <summary>Устанавливает вес ребра в обоих направлениях. Значение null удаляет ребро.</summary>
        /// <param name="first">Индекс первой вершины.</param>
        /// <param name="second">Индекс второй вершины.</param>
        /// <param name="weight">Конечный неотрицательный вес или null.</param>
        public void SetWeight(int first, int second, double? weight)
        {
            if (first == second)
                throw new ArgumentException("Диагональ матрицы смежности не используется.", nameof(second));
            if (weight.HasValue)
            {
                if (double.IsNaN(weight.Value) || double.IsInfinity(weight.Value))
                    throw new ArgumentOutOfRangeException(nameof(weight), "Вес ребра должен быть конечным числом.");
                if (weight.Value < 0)
                    throw new ArgumentOutOfRangeException(nameof(weight), "Отрицательные веса рёбер не допускаются.");
            }

            weights[first, second] = weight;
            weights[second, first] = weight;
        }
    }
}
