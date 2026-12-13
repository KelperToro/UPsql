using System;

namespace GradeApp.DAL
{
    public sealed class StudentDetails
    {
        public const int NameLength = 100;
        public static readonly DateTime EarliestBirthDate = new DateTime(1753, 1, 1);

        public StudentDetails(int groupId, string lastName, string firstName, string middleName, DateTime birthDate)
        {
            if (groupId <= 0)
                throw new ArgumentException("Выберите группу.");

            LastName = ReadName(lastName, "фамилию", true);
            FirstName = ReadName(firstName, "имя", true);
            MiddleName = ReadName(middleName, "отчество", false);
            if (birthDate.Date < EarliestBirthDate || birthDate.Date > DateTime.Today)
                throw new ArgumentException("Проверьте дату рождения.");

            GroupId = groupId;
            BirthDate = birthDate.Date;
        }

        public int GroupId { get; }
        public string LastName { get; }
        public string FirstName { get; }
        public string MiddleName { get; }
        public DateTime BirthDate { get; }

        private static string ReadName(string value, string field, bool required)
        {
            value = value?.Trim() ?? string.Empty;
            if (required && value.Length == 0)
                throw new ArgumentException("Укажите " + field + ".");
            if (value.Length > NameLength)
                throw new ArgumentException("Поле имени вмещает до " + NameLength + " символов.");
            return value.Length == 0 ? null : value;
        }
    }
}
