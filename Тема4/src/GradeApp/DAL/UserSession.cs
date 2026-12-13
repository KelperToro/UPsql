namespace GradeApp.DAL
{
    public enum UserRole
    {
        Administrator,
        Teacher
    }

    public sealed class UserSession
    {
        internal UserSession(Database database, string fullName, UserRole role)
        {
            Database = database;
            FullName = fullName;
            Role = role;
        }

        internal Database Database { get; }
        public string FullName { get; }
        public UserRole Role { get; }
    }
}
