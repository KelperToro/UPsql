using System;
using System.Security.Cryptography;

namespace LearnTestApp.Core
{
    internal static class PasswordDigest
    {
        private const int Iterations = 600000;
        private const int SaltLength = 16;
        private const int HashLength = 32;

        internal static void Set(UserRecord record, string password)
        {
            var salt = new byte[SaltLength];
            using (var random = RandomNumberGenerator.Create())
                random.GetBytes(salt);

            record.Salt = Convert.ToBase64String(salt);
            record.Hash = Convert.ToBase64String(Derive(password, salt, Iterations));
            record.Iterations = Iterations;
            record.Password = null;
        }

        internal static bool IsValid(UserRecord record)
        {
            if (record.Password != null)
                return record.Password.Length > 0 && record.Salt == null && record.Hash == null && record.Iterations == 0;

            return record.Iterations >= Iterations && record.Iterations <= 2000000
                && IsBase64Length(record.Salt, SaltLength) && IsBase64Length(record.Hash, HashLength);
        }

        internal static bool Matches(UserRecord record, string password)
        {
            if (record.Password != null)
                return string.Equals(record.Password, password, StringComparison.Ordinal);

            var actual = Derive(password, Convert.FromBase64String(record.Salt), record.Iterations);
            var expected = Convert.FromBase64String(record.Hash);
            int difference = 0;
            for (int i = 0; i < HashLength; i++)
                difference |= actual[i] ^ expected[i];

            return difference == 0;
        }

        private static byte[] Derive(string password, byte[] salt, int iterations)
        {
            using (var key = new Rfc2898DeriveBytes(password, salt, iterations, HashAlgorithmName.SHA256))
                return key.GetBytes(HashLength);
        }

        private static bool IsBase64Length(string text, int length)
        {
            if (string.IsNullOrEmpty(text))
                return false;

            try
            {
                return Convert.FromBase64String(text).Length == length;
            }
            catch (FormatException)
            {
                return false;
            }
        }
    }

    internal sealed class UserRecord
    {
        public string Login { get; set; }
        public string FullName { get; set; }
        public string Salt { get; set; }
        public string Hash { get; set; }
        public int Iterations { get; set; }

        // Используется для чтения профилей предыдущей версии.
        public string Password { get; set; }
    }
}
