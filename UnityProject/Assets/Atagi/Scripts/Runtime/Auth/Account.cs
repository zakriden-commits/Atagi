using System;

namespace Atagi.Game.Auth
{
    /// <summary>
    /// Аккаунт игрока. Ник — это и логин, и отображаемое имя (строго «Имя_Фамилия»),
    /// поэтому в базе он хранится в нормализованном виде и сравнивается Ordinal.
    /// </summary>
    [Serializable]
    public sealed class Account
    {
        public string nickname;
        public string passwordHash;

        public long createdAtUnix;
        public long lastLoginUnix;

        public int failedAttempts;
        public int lockoutCount;
        public long lockoutUntilUnix;

        public string skinId = "rookie_ryzhik";
        public int level = 1;
        public long money = 5000;
        public string lastServer = "Chechnya";

        public static long NowUnix()
        {
            return DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        }

        public bool IsLockedOut(out int secondsLeft)
        {
            long now = NowUnix();
            if (lockoutUntilUnix > now)
            {
                long diff = lockoutUntilUnix - now;
                secondsLeft = (int)Math.Min(int.MaxValue, diff);
                return true;
            }

            secondsLeft = 0;
            return false;
        }

        public void RegisterFailedAttempt()
        {
            failedAttempts++;
            if (failedAttempts < AuthService.MaxAttempts)
                return;

            // Экспоненциальная задержка: 60s, 120s, 240s… но не больше 15 минут.
            int multiplier = 1 << Math.Min(lockoutCount, 4);
            int lockSeconds = Math.Min(AuthService.BaseLockoutSeconds * multiplier, 900);
            lockoutUntilUnix = NowUnix() + lockSeconds;
            lockoutCount++;
            failedAttempts = 0;
        }

        public void RegisterSuccessfulLogin()
        {
            failedAttempts = 0;
            lockoutCount = 0;
            lockoutUntilUnix = 0;
            lastLoginUnix = NowUnix();
        }
    }
}
