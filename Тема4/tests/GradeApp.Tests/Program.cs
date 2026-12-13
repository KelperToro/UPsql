using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using GradeApp.DAL;
using GradeApp.Forms;

namespace GradeApp.Tests
{
    internal static class Program
    {
        [STAThread]
        private static int Main()
        {
            Console.OutputEncoding = Encoding.UTF8;
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            string catalog = "StudentsDb_Test_" + Guid.NewGuid().ToString("N");
            string foreignCatalog = catalog + "_Foreign";
            bool success = true;
            try
            {
                var database = new Database(databaseName: catalog);
                Parallel.Invoke(database.Initialize, database.Initialize);
                VerifyStudentWindow(database);
                VerifyDatabase(database);
                VerifyForeignDatabase(foreignCatalog);
                VerifyConnectionFailure(catalog);
            }
            catch (Exception error)
            {
                Console.Error.WriteLine(error);
                success = false;
            }
            finally
            {
                SqlConnection.ClearAllPools();
                foreach (string temporaryDatabase in new[] { foreignCatalog, catalog })
                {
                    try
                    {
                        Execute("master", "IF DB_ID(N'" + temporaryDatabase + "') IS NOT NULL DROP DATABASE [" + temporaryDatabase + "];");
                    }
                    catch (Exception error)
                    {
                        Console.Error.WriteLine("Не удалось удалить тестовую базу " + temporaryDatabase);
                        Console.Error.WriteLine(error);
                        success = false;
                    }
                }
            }
            if (success)
                Console.WriteLine("Все проверки темы 4 пройдены.");
            return success ? 0 : 1;
        }

        private static void VerifyStudentWindow(Database database)
        {
            var admin = database.Authenticate("admin", "admin123");
            if (admin == null)
                throw new InvalidOperationException("Вход администратора перед открытием списка студентов не выполнен.");
            using (var form = new OffscreenStudentsForm(database, admin))
            {
                form.Show();
                Application.DoEvents();
                var filter = Descendants(form).OfType<ComboBox>().Single();
                var grid = Descendants(form).OfType<DataGridView>().Single();
                Check(filter.SelectedValue is int selected && selected == 0 &&
                      ((DataRowView)filter.SelectedItem).Row.Field<string>("GroupName") == "Все группы" &&
                      grid.Rows.Count == 4, "После входа окно студентов показывает все группы и четыре карточки.");
                foreach (DataRow group in database.GetGroups(admin).Rows)
                {
                    int groupId = group.Field<int>("GroupId");
                    filter.SelectedValue = groupId;
                    Check(grid.Rows.Count == 2 && grid.Rows.Cast<DataGridViewRow>().All(row =>
                              ((DataRowView)row.DataBoundItem).Row.Field<int>("GroupId") == groupId),
                        "Фильтр окна студентов показывает только группу " + group.Field<string>("GroupName") + ".");
                }
                filter.SelectedValue = 0;
                Check(grid.Rows.Count == 4, "Фильтр «Все группы» восстанавливает полный список.");
            }
        }

        private static IEnumerable<Control> Descendants(Control parent)
        {
            foreach (Control child in parent.Controls)
            {
                yield return child;
                foreach (Control nested in Descendants(child))
                    yield return nested;
            }
        }

        private sealed class OffscreenStudentsForm : StudentsForm
        {
            internal OffscreenStudentsForm(Database database, UserSession user) : base(database, user)
            {
                ShowInTaskbar = false;
                StartPosition = FormStartPosition.Manual;
                Location = new Point(SystemInformation.VirtualScreen.Right + 100, SystemInformation.VirtualScreen.Bottom + 100);
                Opacity = 0;
            }

            protected override bool ShowWithoutActivation => true;
        }

        private static void VerifyDatabase(Database database)
        {
            var admin = database.Authenticate("admin", "admin123");
            var teacher = database.Authenticate("teacher", "teach123");
            Check(admin?.Role == UserRole.Administrator && teacher?.Role == UserRole.Teacher, "Вход обеих ролей.");
            Check(database.Authenticate("admin", "wrong") == null &&
                  database.Authenticate("missing", "admin123") == null &&
                  database.Authenticate("", "") == null, "Неверные учётные данные отклонены.");
            Expect<UnauthorizedAccessException>(() => database.GetStudents(null), "Список требует входа.");
            Expect<UnauthorizedAccessException>(() => database.DeleteStudent(teacher, 42), "Удаление требует роли администратора.");

            var groups = database.GetGroups(admin).AsEnumerable().ToArray();
            int groupId = groups.Single(row => row.Field<string>("GroupName") == "ИС-41").Field<int>("GroupId");
            int otherGroupId = groups.Single(row => row.Field<string>("GroupName") == "ИС-42").Field<int>("GroupId");
            var subjects = database.GetSubjects(admin).AsEnumerable().ToArray();
            int subjectId = subjects.Single(row => row.Field<string>("SubjectName") == "Базы данных").Field<int>("SubjectId");
            int anotherSubjectId = subjects.Single(row => row.Field<string>("SubjectName") == "Программирование").Field<int>("SubjectId");
            var birthDate = new DateTime(2006, 8, 24);
            var student = new StudentDetails(groupId, "Д'Артаньян", "Алекс", "Игоревич", birthDate);
            Expect<ArgumentException>(() => new StudentDetails(groupId, " ", "Алекс", null, birthDate), "Пустая фамилия отклонена.");
            Expect<ArgumentException>(() => new StudentDetails(groupId, "Иванов", "", null, birthDate), "Пустое имя отклонено.");
            Expect<UnauthorizedAccessException>(() => database.AddStudent(teacher, student), "Добавление требует роли администратора.");

            int studentId = database.AddStudent(admin, student);
            int namesakeId = database.AddStudent(admin, student);
            var stored = Student(database.GetStudents(admin, groupId), studentId);
            Check(studentId > 0 && stored.Field<string>("LastName") == student.LastName, "Добавление возвращает Id и сохраняет имя.");
            Check(!HasStudent(database.GetStudents(admin, otherGroupId), studentId), "Фильтр исключает студента из другой группы.");
            Expect<UnauthorizedAccessException>(() => database.UpdateStudent(teacher, studentId, student), "Изменение требует роли администратора.");
            Check(database.UpdateStudent(admin, studentId,
                    new StudentDetails(otherGroupId, student.LastName, student.FirstName, student.MiddleName, birthDate)),
                "Карточка обновлена.");
            Check(HasStudent(database.GetStudents(admin, otherGroupId), studentId), "Новая группа сохранена.");

            database.SetGrade(admin, studentId, subjectId, 5);
            Check(Student(database.GetAverageGrades(admin), studentId).Field<decimal>("AverageGrade") == 5m, "Средний балл после первой оценки.");
            database.SetGrade(teacher, studentId, subjectId, 3);
            var grades = Grades(database.GetGrades(teacher), studentId, subjectId);
            Check(grades.Length == 1 && grades[0].Field<int>("GradeValue") == 3, "Преподаватель заменил оценку без дубликата.");
            Check(Student(database.GetAverageGrades(admin), studentId).Field<decimal>("AverageGrade") == 3m, "Средний балл после замены.");
            var namesake = Student(database.GetAverageGrades(admin), namesakeId);
            Check(namesake.IsNull("AverageGrade") && namesake.Field<int>("GradeCount") == 0,
                "Тёзка без оценок присутствует отдельной строкой.");

            var invalid = Expect<SqlException>(() => database.SetGrade(admin, studentId, subjectId, 6), "SQL отклонил оценку вне диапазона.");
            Check(invalid.Number == 547 && Grades(database.GetGrades(admin), studentId, subjectId)[0].Field<int>("GradeValue") == 3,
                "Ограничение CHECK сохранило прежнюю оценку.");

            Parallel.For(0, 8, attempt => database.SetGrade(teacher, studentId, anotherSubjectId, 2 + attempt % 4));
            Check(Grades(database.GetGrades(admin), studentId, anotherSubjectId).Length == 1,
                "Одновременная запись сохраняет одну оценку на пару.");
            database.SetGrade(admin, studentId, anotherSubjectId, 4);
            Check(Student(database.GetAverageGrades(admin), studentId).Field<decimal>("AverageGrade") == 3.50m,
                "Средний балл учитывает несколько предметов.");

            database.Initialize();
            Check(HasStudent(database.GetStudents(admin), studentId) &&
                  Grades(database.GetGrades(admin), studentId, subjectId).Length == 1,
                "Повторная инициализация сохраняет данные.");
            Check(database.DeleteStudent(admin, studentId), "Студент удалён.");
            Check(!database.DeleteStudent(admin, studentId), "Повторное удаление возвращает false.");
            Check(!database.GetGrades(admin).AsEnumerable().Any(row => row.Field<int>("StudentId") == studentId),
                "Оценки удалены каскадно.");
            Check(HasStudent(database.GetStudents(admin), namesakeId), "Удаление сохранило тёзку.");
        }

        private static void VerifyForeignDatabase(string catalog)
        {
            Execute("master", "CREATE DATABASE [" + catalog + "];");
            Execute(catalog, "CREATE TABLE dbo.Sentinel (Value int NOT NULL); INSERT INTO dbo.Sentinel VALUES (101);");
            var database = new Database(databaseName: catalog);
            var error = Expect<SqlException>(database.Initialize, "Инициализация отклонила одноимённую чужую базу.");
            Check(error.Number == 51011 && (int)Execute(catalog, "SELECT Value FROM dbo.Sentinel;") == 101 &&
                  Execute(catalog, "SELECT OBJECT_ID(N'dbo.Users');") == DBNull.Value,
                "В чужой базе сохранены данные, служебные таблицы не созданы.");
        }

        private static void VerifyConnectionFailure(string catalog)
        {
            var missing = new Database(@"(localdb)\UP02Missing_" + Guid.NewGuid().ToString("N"), catalog, 1);
            var error = Expect<DatabaseConnectionException>(missing.Initialize, "Недоступный экземпляр возвращает ошибку соединения.");
            Check(error.Message.Contains("Не удалось подключиться"), "Ошибка подключения содержит сообщение для пользователя.");
        }

        private static object Execute(string catalog, string statement)
        {
            var settings = new SqlConnectionStringBuilder
            {
                DataSource = Database.DefaultServer, InitialCatalog = catalog, IntegratedSecurity = true, Pooling = false
            };
            using (var connection = new SqlConnection(settings.ConnectionString))
            using (var command = new SqlCommand(statement, connection))
            {
                connection.Open();
                return command.ExecuteScalar();
            }
        }

        private static DataRow Student(DataTable rows, int id)
        {
            return rows.AsEnumerable().Single(row => row.Field<int>("StudentId") == id);
        }

        private static bool HasStudent(DataTable rows, int id)
        {
            return rows.AsEnumerable().Any(row => row.Field<int>("StudentId") == id);
        }

        private static DataRow[] Grades(DataTable rows, int student, int subject)
        {
            return rows.AsEnumerable().Where(row => row.Field<int>("StudentId") == student &&
                                                    row.Field<int>("SubjectId") == subject).ToArray();
        }

        private static void Check(bool success, string description)
        {
            if (!success)
                throw new InvalidOperationException(description);
            Console.WriteLine("OK  " + description);
        }

        private static T Expect<T>(Action operation, string description) where T : Exception
        {
            try
            {
                operation();
            }
            catch (T error)
            {
                Console.WriteLine("OK  " + description);
                return error;
            }
            throw new InvalidOperationException(description);
        }
    }
}
