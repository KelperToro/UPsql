using System;
using System.Collections.Generic;

namespace GraphPathFinder.Core
{
    /// <summary>Расстояния и маршруты из одной вершины.</summary>
    public sealed class DijkstraResult
    {
        private readonly int source;
        private readonly int[] previous;

        internal DijkstraResult(int source, double[] distances, int[] previous)
        {
            this.source = source;
            this.previous = previous;
            Distances = Array.AsReadOnly(distances);
        }

        /// <summary>Расстояния от источника. Положительная бесконечность означает отсутствие пути.</summary>
        public IReadOnlyList<double> Distances { get; }

        /// <summary>Восстанавливает маршрут от источника в порядке прохождения вершин.</summary>
        /// <param name="destination">Индекс конечной вершины.</param>
        /// <returns>Индексы вершин маршрута или пустой список для недостижимой вершины.</returns>
        public IReadOnlyList<int> RouteTo(int destination)
        {
            if (destination < 0 || destination >= Distances.Count)
                throw new ArgumentOutOfRangeException(nameof(destination));
            if (double.IsPositiveInfinity(Distances[destination]))
                return Array.Empty<int>();

            var route = new Stack<int>();
            for (int vertex = destination; vertex != source; vertex = previous[vertex])
                route.Push(vertex);
            route.Push(source);

            return Array.AsReadOnly(route.ToArray());
        }
    }
}
