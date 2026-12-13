using System;
using System.Collections.Generic;
using System.Linq;

namespace GraphPathFinder.Core
{
    /// <summary>Поиск кратчайших путей в графе с неотрицательными весами.</summary>
    public static class PathFinder
    {
        /// <summary>Находит расстояния и предшественников для маршрутов из одной вершины.</summary>
        /// <param name="graph">Исходный неориентированный граф.</param>
        /// <param name="source">Индекс начальной вершины.</param>
        /// <returns>Результат алгоритма Дейкстры.</returns>
        /// <exception cref="OverflowException">Кратчайшее расстояние до достижимой вершины больше Double.MaxValue.</exception>
        public static DijkstraResult Dijkstra(GraphModel graph, int source)
        {
            if (graph == null)
                throw new ArgumentNullException(nameof(graph));
            if (source < 0 || source >= graph.VertexCount)
                throw new ArgumentOutOfRangeException(nameof(source));

            int count = graph.VertexCount;
            var distances = Enumerable.Repeat(double.PositiveInfinity, count).ToArray();
            var previous = Enumerable.Repeat(-1, count).ToArray();
            var visited = new bool[count];
            distances[source] = 0;

            while (true)
            {
                int current = -1;
                double minimum = double.PositiveInfinity;
                for (int vertex = 0; vertex < count; vertex++)
                {
                    if (!visited[vertex] && distances[vertex] < minimum)
                    {
                        current = vertex;
                        minimum = distances[vertex];
                    }
                }
                if (current < 0)
                    break;

                visited[current] = true;
                for (int neighbor = 0; neighbor < count; neighbor++)
                {
                    double? weight = graph.GetWeight(current, neighbor);
                    if (!visited[neighbor] && weight.HasValue && minimum + weight.Value < distances[neighbor])
                    {
                        distances[neighbor] = minimum + weight.Value;
                        previous[neighbor] = current;
                    }
                }
            }

            CheckOverflow(graph, vertex => distances[vertex]);
            return new DijkstraResult(source, distances, previous);
        }

        /// <summary>Находит кратчайшие расстояния между всеми парами вершин алгоритмом Флойда–Уоршелла.</summary>
        /// <param name="graph">Исходный неориентированный граф.</param>
        /// <returns>Матрица расстояний. Положительная бесконечность означает отсутствие пути.</returns>
        /// <exception cref="OverflowException">Кратчайшее расстояние между связными вершинами больше Double.MaxValue.</exception>
        public static double[,] Floyd(GraphModel graph)
        {
            if (graph == null)
                throw new ArgumentNullException(nameof(graph));

            int count = graph.VertexCount;
            var distances = new double[count, count];
            for (int from = 0; from < count; from++)
            {
                for (int to = 0; to < count; to++)
                    distances[from, to] = from == to ? 0 : graph.GetWeight(from, to) ?? double.PositiveInfinity;
            }

            for (int via = 0; via < count; via++)
            {
                for (int from = 0; from < count; from++)
                {
                    for (int to = 0; to < count; to++)
                    {
                        double candidate = distances[from, via] + distances[via, to];
                        if (candidate < distances[from, to])
                            distances[from, to] = candidate;
                    }
                }
            }

            for (int from = 0; from < count; from++)
                CheckOverflow(graph, to => distances[from, to]);

            return distances;
        }

        private static void CheckOverflow(GraphModel graph, Func<int, double> distance)
        {
            // Если конечное расстояние граничит с «бесконечным» через ребро, вершина достижима.
            for (int vertex = 0; vertex < graph.VertexCount; vertex++)
            {
                if (double.IsPositiveInfinity(distance(vertex)))
                    continue;

                for (int neighbor = 0; neighbor < graph.VertexCount; neighbor++)
                {
                    if (graph.GetWeight(vertex, neighbor).HasValue && double.IsPositiveInfinity(distance(neighbor)))
                        throw new OverflowException("Кратчайшее расстояние превышает диапазон чисел Double.");
                }
            }
        }
    }
}
