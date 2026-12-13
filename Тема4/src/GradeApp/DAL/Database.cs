using System;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace GradeApp.DAL
{
    public sealed class Database
    {
        public const string DefaultServer = @"(localdb)\MSSQLLocalDB";
        public const string DefaultCatalog = "StudentsDb";

        private readonly string server;
        private readonly string databaseName;
        private readonly int connectionTimeout;

        public Database(string server = DefaultServer, string databaseName = DefaultCatalog, int connectionTimeout = 12)
        {
            if (string.IsNullOrWhiteSpace(server))
                throw new ArgumentException("Укажите имя экземпляра SQL Server.", nameof(server));
            if (databaseName == null || !Regex.IsMatch(databaseName, @"\A[A-Za-z][A-Za-z0-9_]{0,62}\z"))
                throw new ArgumentException("Некорректное имя базы данных.", nameof(databaseName));
            if (connectionTimeout <= 0)
                throw new ArgumentOutOfRangeException(nameof(connectionTimeout));

            this.server = server;
            this.databaseName = databaseName;
            this.connectionTimeout = connectionTimeout;
        }

        public void Initialize()
        {
            string installer;
            using (var stream = typeof(Database).Assembly.GetManifestResourceStream("GradeApp.DatabaseSetup.sql"))
            using (var reader = new StreamReader(stream, Encoding.UTF8))
                installer = reader.ReadToEnd().Replace("$(DatabaseName)", databaseName);

            // Все части скрипта используют одну сессию. При ошибке её закрытие
            // освобождает блокировку и откатывает незавершённую транзакцию.
            using (var connection = Open("master", false))
            {
                foreach (string batch in Regex.Split(installer, @"(?m)^[ \t]*GO[ \t]*\r?$"))
                {
                    using (var command = new SqlCommand(batch, connection) { CommandTimeout = 60 })
                        command.ExecuteNonQuery();
                }
            }
        }

        public UserSession Authenticate(string login, string password)
        {
            login = login?.Trim();
            if (string.IsNullOrEmpty(login) || login.Length > 50 || string.IsNullOrEmpty(password) || password.Length > 256)
                return null;

            string name;
            string role;
            byte[] salt;
            byte[] hash;
            int iterations;
            const string sql = @"SELECT FullName, Role, PasswordSalt, PasswordHash, PasswordIterations
                                 FROM dbo.Users WHERE Login = @login;";
            using (var connection = Open())
            using (var command = new SqlCommand(sql, connection))
            {
                command.Parameters.Add("@login", SqlDbType.NVarChar, 50).Value = login;
                using (var result = command.ExecuteReader(CommandBehavior.SingleRow))
                {
                    if (!result.Read())
                        return null;
                    name = result.GetString(0);
                    role = result.GetString(1);
                    salt = (byte[])result.GetValue(2);
                    hash = (byte[])result.GetValue(3);
                    iterations = result.GetInt32(4);
                }
            }

            using (var derivation = new Rfc2898DeriveBytes(password, salt, iterations, HashAlgorithmName.SHA256))
            {
                if (!HashesMatch(hash, derivation.GetBytes(hash.Length)))
                    return null;
            }

            switch (role)
            {
                case "Administrator": return new UserSession(this, name, UserRole.Administrator);
                case "Teacher": return new UserSession(this, name, UserRole.Teacher);
                default: return null;
            }
        }

        public DataTable GetGroups(UserSession user)
        {
            RequireSession(user);
            return ReadTable("SELECT GroupId, GroupName FROM dbo.Groups ORDER BY GroupName;");
        }

        public DataTable GetSubjects(UserSession user)
        {
            RequireSession(user);
            return ReadTable("SELECT SubjectId, SubjectName FROM dbo.Subjects ORDER BY SubjectName;");
        }

        public DataTable GetStudents(UserSession user, int? groupId = null)
        {
            RequireSession(user);
            const string sql = @"
SELECT s.StudentId, s.GroupId, s.LastName, s.FirstName, s.MiddleName, s.BirthDate, groups.GroupName,
       CONCAT(s.LastName, N' ', s.FirstName, N' ' + s.MiddleName, N' — ', groups.GroupName, N' · №', s.StudentId) AS StudentLabel
FROM dbo.Students AS s
JOIN dbo.Groups AS groups ON groups.GroupId = s.GroupId
WHERE @groupId IS NULL OR s.GroupId = @groupId
ORDER BY s.LastName, s.FirstName, s.MiddleName, s.StudentId;";
            return ReadTable(sql, new SqlParameter("@groupId", SqlDbType.Int) { Value = (object)groupId ?? DBNull.Value });
        }

        public int AddStudent(UserSession user, StudentDetails details)
        {
            RequireAdministrator(user);
            const string sql = @"
INSERT INTO dbo.Students (GroupId, LastName, FirstName, MiddleName, BirthDate)
OUTPUT inserted.StudentId
VALUES (@group, @lastName, @firstName, @middleName, @birthDate);";
            using (var connection = Open())
            using (var command = new SqlCommand(sql, connection))
            {
                AddStudentParameters(command, details);
                return (int)command.ExecuteScalar();
            }
        }

        public bool UpdateStudent(UserSession user, int studentId, StudentDetails details)
        {
            RequireAdministrator(user);
            const string sql = @"
UPDATE dbo.Students
SET GroupId = @group, LastName = @lastName, FirstName = @firstName, MiddleName = @middleName, BirthDate = @birthDate
WHERE StudentId = @studentId;";
            using (var connection = Open())
            using (var command = new SqlCommand(sql, connection))
            {
                AddStudentParameters(command, details);
                command.Parameters.Add("@studentId", SqlDbType.Int).Value = studentId;
                return command.ExecuteNonQuery() != 0;
            }
        }

        public bool DeleteStudent(UserSession user, int studentId)
        {
            RequireAdministrator(user);
            using (var connection = Open())
            using (var command = new SqlCommand("DELETE FROM dbo.Students WHERE StudentId = @studentId;", connection))
            {
                command.Parameters.Add("@studentId", SqlDbType.Int).Value = studentId;
                return command.ExecuteNonQuery() != 0;
            }
        }

        public DataTable GetGrades(UserSession user)
        {
            RequireSession(user);
            return ReadTable(@"SELECT GradeId, StudentId, SubjectId, GroupName, StudentName, SubjectName, GradeValue, GradeDate
                               FROM dbo.vwGradesFull
                               ORDER BY StudentName, SubjectName, GradeId;");
        }

        public void SetGrade(UserSession user, int studentId, int subjectId, int grade)
        {
            RequireSession(user);
            const string sql = @"
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF NOT EXISTS (SELECT 1 FROM dbo.Students WITH (UPDLOCK, HOLDLOCK) WHERE StudentId = @studentId)
    THROW 51013, N'Карточка студента больше не существует.', 1;
UPDATE dbo.Grades WITH (UPDLOCK, SERIALIZABLE)
SET GradeValue = @grade, GradeDate = CONVERT(date, SYSDATETIME())
WHERE StudentId = @studentId AND SubjectId = @subjectId;
IF @@ROWCOUNT = 0
    INSERT INTO dbo.Grades (StudentId, SubjectId, GradeValue) VALUES (@studentId, @subjectId, @grade);
COMMIT TRANSACTION;";
            using (var connection = Open())
            using (var command = new SqlCommand(sql, connection))
            {
                command.Parameters.Add("@studentId", SqlDbType.Int).Value = studentId;
                command.Parameters.Add("@subjectId", SqlDbType.Int).Value = subjectId;
                command.Parameters.Add("@grade", SqlDbType.Int).Value = grade;
                command.ExecuteNonQuery();
            }
        }

        public DataTable GetAverageGrades(UserSession user)
        {
            RequireSession(user);
            return ReadTable(@"
SELECT s.StudentId, CONCAT(s.LastName, N' ', s.FirstName, N' ' + s.MiddleName) AS StudentName, groups.GroupName,
       COUNT(g.GradeId) AS GradeCount, CAST(AVG(CAST(g.GradeValue AS decimal(9,4))) AS decimal(4,2)) AS AverageGrade
FROM dbo.Students AS s
JOIN dbo.Groups AS groups ON groups.GroupId = s.GroupId
LEFT JOIN dbo.Grades AS g ON g.StudentId = s.StudentId
GROUP BY s.StudentId, s.LastName, s.FirstName, s.MiddleName, groups.GroupName
ORDER BY s.LastName, s.FirstName, s.MiddleName, s.StudentId;");
        }

        private SqlConnection Open(string catalog = null, bool pooling = true)
        {
            var settings = new SqlConnectionStringBuilder
            {
                DataSource = server,
                InitialCatalog = catalog ?? databaseName,
                IntegratedSecurity = true,
                ConnectTimeout = connectionTimeout,
                Pooling = pooling,
                ApplicationName = "UP02 GradeApp"
            };
            var connection = new SqlConnection(settings.ConnectionString);
            try
            {
                connection.Open();
                return connection;
            }
            catch (SqlException error)
            {
                connection.Dispose();
                throw new DatabaseConnectionException(server, error);
            }
        }

        private DataTable ReadTable(string sql, params SqlParameter[] parameters)
        {
            using (var connection = Open())
            using (var command = new SqlCommand(sql, connection))
            {
                command.Parameters.AddRange(parameters);
                using (var result = command.ExecuteReader())
                {
                    var table = new DataTable();
                    table.Load(result);
                    return table;
                }
            }
        }

        private static void AddStudentParameters(SqlCommand command, StudentDetails details)
        {
            if (details == null)
                throw new ArgumentNullException(nameof(details));

            command.Parameters.Add("@group", SqlDbType.Int).Value = details.GroupId;
            command.Parameters.Add("@lastName", SqlDbType.NVarChar, StudentDetails.NameLength).Value = details.LastName;
            command.Parameters.Add("@firstName", SqlDbType.NVarChar, StudentDetails.NameLength).Value = details.FirstName;
            command.Parameters.Add("@middleName", SqlDbType.NVarChar, StudentDetails.NameLength).Value = (object)details.MiddleName ?? DBNull.Value;
            command.Parameters.Add("@birthDate", SqlDbType.Date).Value = details.BirthDate;
        }

        private static bool HashesMatch(byte[] stored, byte[] derived)
        {
            int difference = 0;
            for (int i = 0; i < stored.Length; i++)
                difference |= stored[i] ^ derived[i];
            return difference == 0;
        }

        private void RequireSession(UserSession user)
        {
            if (user == null || !ReferenceEquals(user.Database, this))
                throw new UnauthorizedAccessException("Войдите в систему для выполнения операции.");
        }

        private void RequireAdministrator(UserSession user)
        {
            RequireSession(user);
            if (user.Role != UserRole.Administrator)
                throw new UnauthorizedAccessException("Эта операция доступна администратору.");
        }
    }
}
