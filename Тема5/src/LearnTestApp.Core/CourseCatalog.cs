using System.Collections.Generic;

namespace LearnTestApp.Core
{
    internal static class CourseCatalog
    {
        private const string Basics = "Основы C#";
        private const string Collections = "Массивы и коллекции";
        private const string Databases = "Базы данных";

        internal static List<Topic> Topics()
        {
            return new List<Topic>
            {
                new Topic
                {
                    Title = Basics,
                    Theory = @"Цикл do-while удобен, если действие нужно выполнить хотя бы раз. Тело выполняется первым, затем проверяется условие повторения. Цикл while, напротив, проверяет условие перед первой итерацией.

Переменная типа int хранит целое число, а bool принимает true или false. Оба типа значимые. При присваивании такой переменной копируется значение. string и object относятся к ссылочным типам.",
                    Example = @"int cups = 0;
const int goal = 3;
do
{
    cups++;
    Console.WriteLine(cups);
}
while (cups < goal);
bool goalReached = cups == goal; // true"
                },
                new Topic
                {
                    Title = Collections,
                    Theory = @"Длина массива задаётся при создании. Встроенное свойство Length возвращает число элементов, а первый индекс равен нулю.

Список List<T> меняет размер при добавлении и удалении элементов. У списка число элементов показывает Count. Dictionary<TKey, TValue> выбирают, когда значение нужно находить по ключу. Например, по коду аудитории можно получить количество мест.",
                    Example = @"var seats = new Dictionary<string, int>
{
    { ""Б-302"", 24 },
    { ""А-105"", 18 }
};

if (seats.TryGetValue(""Б-302"", out int capacity))
{
    Console.WriteLine(capacity); // 24
}"
                },
                new Topic
                {
                    Title = Databases,
                    Theory = @"Каждая строка таблицы описывает одну запись. Первичный ключ однозначно идентифицирует запись. Две строки не могут иметь одинаковое значение первичного ключа. Внешний ключ позволяет связать запись с ключом другой таблицы.

Запрос SELECT читает данные. WHERE отбирает строки по условию, а ORDER BY задаёт их порядок в результате.",
                    Example = @"SELECT Title, AvailableCopies
FROM LibraryBooks
WHERE AvailableCopies > 0
ORDER BY Title;"
                }
            };
        }

        internal static List<Question> Questions()
        {
            return new List<Question>
            {
                Create(Basics, "Какой цикл подходит для действия, которое нужно выполнить минимум один раз?",
                    "В do-while условие проверяется после тела цикла. Даже если оно сразу ложно, первый проход уже выполнен.",
                    new[] { "foreach", "do-while", "while", "for" }, 1),
                Create(Basics, "Какие из этих типов являются значимыми?",
                    "При присваивании int и bool копируется само значение. Переменные типов string и object хранят ссылки.",
                    new[] { "object", "int", "string", "bool" }, 1, 3),
                Create(Collections, "Какое свойство массива возвращает его длину?",
                    "У массива из пяти элементов Length равно 5. Индексы такого массива начинаются с 0 и заканчиваются на 4.",
                    new[] { "Count", "Length", "Keys", "Capacity" }, 1),
                Create(Collections, "Какая коллекция хранит число мест по коду аудитории?",
                    "В словаре ключом служит строка с кодом аудитории, а значением — целое число мест. Для поиска подойдёт TryGetValue.",
                    new[] { "List<int>", "int[]", "Dictionary<string, int>", "Queue<int>" }, 2),
                Create(Databases, "С какой команды начинается запрос на чтение списка доступных книг?",
                    "SELECT выбирает столбцы. Условие WHERE AvailableCopies > 0 оставляет только книги с доступными экземплярами.",
                    new[] { "INSERT", "DELETE", "UPDATE", "SELECT" }, 3),
                Create(Databases, "Что гарантирует первичный ключ для строк одной таблицы?",
                    "Первичный ключ однозначно определяет строку. Для упорядоченного вывода в запросе указывают ORDER BY.",
                    new[] { "Шифрование данных", "Сортировку строк", "Уникальность записи", "Одинаковую длину строк" }, 2)
            };
        }

        private static Question Create(string topic, string text, string explanation, string[] options, params int[] correct)
        {
            return new Question
            {
                Topic = topic,
                Text = text,
                Explanation = explanation,
                Options = new List<string>(options),
                Correct = new List<int>(correct),
                Multiple = correct.Length > 1
            };
        }
    }
}
