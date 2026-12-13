using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using GraphPathFinder.Core;

namespace GraphPathFinder.Tests
{
    internal static class Program
    {
        private static int Main()
        {
            Console.OutputEncoding = Encoding.UTF8;
            var tests = new (string Name, Action Run)[]
            {
                ("Дейкстра на контрольном примере", SampleDijkstra),
                ("Флойд–Уоршелл на контрольном примере", SampleFloyd),
                ("Одиночная вершина", SingleVertex),
                ("Граф без рёбер", NoEdges),
                ("Полный граф из двенадцати вершин", CompleteGraph),
                ("Изолированная вершина", IsolatedVertex),
                ("Нулевые и дробные веса", FractionalWeights),
                ("Ввод неверных весов", InvalidWeights),
                ("Файл с некорректной структурой", InvalidFiles),
                ("Имена вершин и размер импортируемого графа", FileNames),
                ("Переполнение расстояния", Overflow),
                ("Согласованность алгоритмов и восстановленных маршрутов", CompareAlgorithms)
            };

            int failed = 0;
            foreach (var test in tests)
            {
                try
                {
                    test.Run();
                    Console.WriteLine("[OK] " + test.Name);
                }
                catch (Exception error)
                {
                    failed++;
                    Console.Error.WriteLine("[Ошибка] " + test.Name + ". " + error.Message);
                }
            }

            Console.WriteLine($"Выполнено {tests.Length - failed} из {tests.Length} проверок.");
            return failed == 0 ? 0 : 1;
        }

        private static void SampleDijkstra()
        {
            var result = PathFinder.Dijkstra(ReadSample(), 0);
            Sequence(new double[] { 0, 3, 1, 8 }, result.Distances);
            Sequence(new[] { 0, 2, 1, 3 }, result.RouteTo(3));
        }

        private static void SampleFloyd()
        {
            var distances = PathFinder.Floyd(ReadSample());
            double[,] expected =
            {
                { 0, 3, 1, 8 },
                { 3, 0, 2, 5 },
                { 1, 2, 0, 7 },
                { 8, 5, 7, 0 }
            };
            for (int first = 0; first < 4; first++)
            {
                for (int second = 0; second < 4; second++)
                    Equal(expected[first, second], distances[first, second]);
            }
        }

        private static void SingleVertex()
        {
            var graph = Read("1");
            var result = PathFinder.Dijkstra(graph, 0);
            Sequence(new[] { 0d }, result.Distances);
            Sequence(new[] { 0 }, result.RouteTo(0));
            Equal(0d, PathFinder.Floyd(graph)[0, 0]);
        }

        private static void NoEdges()
        {
            var graph = Read("3\n\n");
            var result = PathFinder.Dijkstra(graph, 1);
            Sequence(new[] { double.PositiveInfinity, 0, double.PositiveInfinity }, result.Distances);
            Sequence(Array.Empty<int>(), result.RouteTo(0));
            var distances = PathFinder.Floyd(graph);
            for (int first = 0; first < 3; first++)
            {
                for (int second = 0; second < 3; second++)
                    Equal(first == second ? 0d : double.PositiveInfinity, distances[first, second]);
            }
        }

        private static void CompleteGraph()
        {
            var graph = GraphModel.WithDefaultNames(GraphModel.MaximumVertexCount);
            for (int first = 0; first < graph.VertexCount; first++)
            {
                for (int second = first + 1; second < graph.VertexCount; second++)
                    graph.SetWeight(first, second, 1);
            }
            var distances = PathFinder.Floyd(graph);
            for (int first = 0; first < graph.VertexCount; first++)
            {
                for (int second = 0; second < graph.VertexCount; second++)
                    Equal(first == second ? 0d : 1d, distances[first, second]);
            }
            Sequence(new[] { 11, 0 }, PathFinder.Dijkstra(graph, 11).RouteTo(0));
        }

        private static void IsolatedVertex()
        {
            var graph = Read("4\nA B 1\nB C 2");
            var result = PathFinder.Dijkstra(graph, 0);
            Equal("D", graph.Names[3]);
            Equal(double.PositiveInfinity, result.Distances[3]);
            Equal(double.PositiveInfinity, PathFinder.Floyd(graph)[3, 0]);
            Sequence(Array.Empty<int>(), result.RouteTo(3));
        }

        private static void FractionalWeights()
        {
            var graph = Read("3\nA B 0\nB C 1,75\nC B 1.75\nA C 2.5e0");
            Equal(0d, graph.GetWeight(1, 0).Value);
            Equal(1.75, PathFinder.Dijkstra(graph, 0).Distances[2]);
            Equal(1.75, PathFinder.Floyd(graph)[0, 2]);
            Sequence(new[] { 0, 1, 2 }, PathFinder.Dijkstra(graph, 0).RouteTo(2));
            graph.SetWeight(1, 2, null);
            Equal(null, graph.GetWeight(2, 1));
            Equal(2.5, PathFinder.Dijkstra(graph, 0).Distances[2]);
        }

        private static void InvalidWeights()
        {
            Throws<FormatException>(() => GraphInput.ParseWeight("abc"), "не является числом");
            Throws<FormatException>(() => GraphInput.ParseWeight("-0,75"), "Отрицательные веса");
            Throws<FormatException>(() => GraphInput.ParseWeight("NaN"), "конечное число");
            Throws<FormatException>(() => GraphInput.ParseWeight("Infinity"), "конечное число");
            Throws<FormatException>(() => GraphInput.ParseWeight("1,2.5"), "не является числом");
            Throws<ArgumentOutOfRangeException>(() => GraphModel.WithDefaultNames(2).SetWeight(0, 1, double.NaN), "конечным числом");
            Throws<ArgumentOutOfRangeException>(() => GraphModel.WithDefaultNames(2).SetWeight(0, 1, -1), "Отрицательные веса");
        }

        private static void InvalidFiles()
        {
            Throws<FormatException>(() => Read(""), "Строка 1");
            Throws<FormatException>(() => Read("0"), "Строка 1");
            Throws<FormatException>(() => Read("13"), "Строка 1");
            Throws<FormatException>(() => Read("2\nA B"), "Строка 2");
            Throws<FormatException>(() => Read("2\nA B 7 8"), "Строка 2");
            Throws<FormatException>(() => Read("2\nA A 1"), "должны различаться");
            Throws<FormatException>(() => Read("2\nA B 1\nB C 2"), "имён вершин больше");
            Throws<FormatException>(() => Read("2\nA B 1\nB A 2"), "другой вес");
            Throws<FormatException>(() => Read("2\nA B abc"), "Строка 2");
            Throws<FormatException>(() => Read("2\nA B -1"), "Отрицательные веса");
        }

        private static void FileNames()
        {
            var graph = Read("4\nПермь\tУфа 2\nУфа V1 1");
            Sequence(new[] { "Пермь", "Уфа", "V1", "V2" }, graph.Names);
            Sequence(new[] { 0, 1, 2 }, PathFinder.Dijkstra(graph, 0).RouteTo(2));
            Sequence(new[] { "A", "B", "C", "D" }, Read("4\nD C 1").Names);
            Throws<ArgumentOutOfRangeException>(() => GraphModel.WithDefaultNames(13), "от 1 до 12");
        }

        private static void Overflow()
        {
            var graph = GraphModel.WithDefaultNames(3);
            graph.SetWeight(0, 1, double.MaxValue);
            graph.SetWeight(1, 2, double.MaxValue);
            Throws<OverflowException>(() => PathFinder.Dijkstra(graph, 0), "диапазон");
            Throws<OverflowException>(() => PathFinder.Floyd(graph), "диапазон");

            graph.SetWeight(0, 2, 5);
            Equal(5d, PathFinder.Dijkstra(graph, 0).Distances[2]);
            Equal(5d, PathFinder.Floyd(graph)[0, 2]);
        }

        private static void CompareAlgorithms()
        {
            var random = new Random(2002);
            for (int trial = 0; trial < 30; trial++)
            {
                var graph = GraphModel.WithDefaultNames(random.Next(1, GraphModel.MaximumVertexCount + 1));
                for (int first = 0; first < graph.VertexCount; first++)
                {
                    for (int second = first + 1; second < graph.VertexCount; second++)
                    {
                        if (random.Next(4) == 0)
                            graph.SetWeight(first, second, random.Next(0, 8));
                    }
                }
                var allPairs = PathFinder.Floyd(graph);
                for (int source = 0; source < graph.VertexCount; source++)
                {
                    var result = PathFinder.Dijkstra(graph, source);
                    for (int target = 0; target < graph.VertexCount; target++)
                    {
                        double distance = result.Distances[target];
                        Equal(allPairs[source, target], distance);
                        var route = result.RouteTo(target);
                        if (double.IsPositiveInfinity(distance))
                        {
                            Equal(0, route.Count);
                            continue;
                        }

                        Equal(source, route[0]);
                        Equal(target, route[route.Count - 1]);
                        Equal(route.Count, route.Distinct().Count());
                        double total = 0;
                        for (int index = 1; index < route.Count; index++)
                            total += graph.GetWeight(route[index - 1], route[index]).Value;
                        Equal(distance, total);
                    }
                }
            }
        }

        private static GraphModel ReadSample()
        {
            using (var reader = File.OpenText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "roads.txt")))
                return GraphInput.Read(reader);
        }

        private static GraphModel Read(string contents)
        {
            using (var reader = new StringReader(contents))
                return GraphInput.Read(reader);
        }

        private static void Equal<T>(T expected, T actual)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
                throw new InvalidOperationException($"Ожидалось {expected}, получено {actual}.");
        }

        private static void Sequence<T>(IEnumerable<T> expected, IEnumerable<T> actual)
        {
            if (!expected.SequenceEqual(actual))
                throw new InvalidOperationException($"Ожидалось [{string.Join(", ", expected)}], получено [{string.Join(", ", actual)}].");
        }

        private static void Throws<T>(Action action, string message) where T : Exception
        {
            try
            {
                action();
            }
            catch (T error) when (error.Message.Contains(message))
            {
                return;
            }
            throw new InvalidOperationException("Ожидалось диагностическое сообщение «" + message + "».");
        }
    }
}
