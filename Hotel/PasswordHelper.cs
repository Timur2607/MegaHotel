using System;
using System.Security.Cryptography;

namespace Hotel // если у тебя другой namespace — замени на свой
{
    public static class PasswordHelper
    {
        public static void CreateHash(string password, out byte[] hash, out byte[] salt)
        {
            if (password == null) throw new ArgumentNullException(nameof(password));

            salt = new byte[16];
            using (var rng = RandomNumberGenerator.Create())
                rng.GetBytes(salt);

            using (var pbkdf2 = new Rfc2898DeriveBytes(password, salt, 100_000))
                hash = pbkdf2.GetBytes(64);
        }

        public static bool Verify(string password, byte[] salt, byte[] expectedHash)
        {
            if (password == null) return false;
            if (salt == null || expectedHash == null) return false;

            byte[] actual;
            using (var pbkdf2 = new Rfc2898DeriveBytes(password, salt, 100_000))
                actual = pbkdf2.GetBytes(expectedHash.Length);

            return FixedTimeEquals(actual, expectedHash);
        }

        private static bool FixedTimeEquals(byte[] a, byte[] b)
        {
            if (a == null || b == null) return false;

            int diff = a.Length ^ b.Length;
            int minLen = Math.Min(a.Length, b.Length);

            for (int i = 0; i < minLen; i++)
                diff |= a[i] ^ b[i];

            return diff == 0;
        }
    }
}