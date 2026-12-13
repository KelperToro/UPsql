using System;
using System.Data.SqlClient;

namespace GradeApp.DAL
{
    public sealed class DatabaseConnectionException : Exception
    {
        internal DatabaseConnectionException(string server, SqlException cause)
            : base("Не удалось подключиться к SQL Server " + server +
                   ". Проверьте установку SQL Server LocalDB и повторите попытку.", cause)
        {
        }
    }
}
