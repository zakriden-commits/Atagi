using System;
using System.Security.Cryptography;

namespace Atagi.Game.Auth
{
    /// <summary>
    /// Хеширование паролей: PBKDF2-HMAC-SHA256, 210 000 итераций, соль 16 байт, ключ 32 байта.
    /// Формат строки: pbkdf2-sha256$&lt;iterations&gt;$&lt;salt-b64&gt;$&lt;hash-b64&gt;
    ///
    /// Пароль в открытом виде не хранится НИГДЕ. Для продакшена с реальным сервером
    /// рекомендуется Argon2id (например, Konscious.Security.Cryptography) — см. docs/ARCHITECTURE.md.
    /// </summary>
    public static class PasswordHasher
    {
        public const int SaltBytes = 16;
        public const int HashBytes = 32;
        public const int DefaultIterations = 210_000;
        private const string Scheme = "pbkdf2-sha256";
        private const int MinIterations = 10_000;

        public static string Hash(string password)
        {
            return Hash(password, DefaultIterations);
        }

        public static string Hash(string password, int iterations)
        {
            if (password == null)
                throw new ArgumentNullException(nameof(password));

            if (iterations < MinIterations)
                iterations = MinIterations;

            byte[] salt = new byte[SaltBytes];
            using (RandomNumberGenerator rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(salt);
            }

            byte[] hash = Derive(password, salt, iterations);

            return Scheme + "$" + iterations + "$" +
                   Convert.ToBase64String(salt) + "$" + Convert.ToBase64String(hash);
        }

        /// <summary>Проверка пароля с постоянным временем сравнения.</summary>
        public static bool Verify(string password, string stored)
        {
            if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(stored))
                return false;

            string[] parts = stored.Split('$');
            if (parts.Length != 4 || !string.Equals(parts[0], Scheme, StringComparison.Ordinal))
                return false;

            int iterations;
            if (!int.TryParse(parts[1], out iterations) || iterations < MinIterations)
                return false;

            byte[] salt;
            byte[] expected;
            try
            {
                salt = Convert.FromBase64String(parts[2]);
                expected = Convert.FromBase64String(parts[3]);
            }
            catch (FormatException)
            {
                return false;
            }

            if (salt.Length < 8 || expected.Length < 16)
                return false;

            byte[] actual = Derive(password, salt, iterations);
            return FixedTimeEquals(actual, expected);
        }

        /// <summary>true, если хеш сделан с устаревшими параметрами и его надо пересчитать при входе.</summary>
        public static bool NeedsRehash(string stored)
        {
            if (string.IsNullOrEmpty(stored))
                return true;

            string[] parts = stored.Split('$');
            int iterations;
            if (parts.Length != 4 || !int.TryParse(parts[1], out iterations))
                return true;

            return iterations < DefaultIterations;
        }

        private static byte[] Derive(string password, byte[] salt, int iterations)
        {
            using (var kdf = new Rfc2898DeriveBytes(password, salt, iterations, HashAlgorithmName.SHA256))
            {
                return kdf.GetBytes(HashBytes);
            }
        }

        private static bool FixedTimeEquals(byte[] a, byte[] b)
        {
            if (a == null || b == null || a.Length != b.Length)
                return false;

            int diff = 0;
            for (int i = 0; i < a.Length; i++)
                diff |= a[i] ^ b[i];

            return diff == 0;
        }
    }
}
