using System;

namespace Atagi.Game.Auth
{
    public enum PasswordStatus
    {
        Ok = 0,
        Empty = 1,
        TooShort = 2,
        TooLong = 3,
        SameAsNickname = 4,
        Whitespace = 5,
        Mismatch = 6
    }

    public readonly struct PasswordCheck
    {
        public readonly PasswordStatus Status;
        public readonly string Error;

        public PasswordCheck(PasswordStatus status, string error)
        {
            Status = status;
            Error = error ?? string.Empty;
        }

        public bool IsValid => Status == PasswordStatus.Ok;
    }

    /// <summary>Правила постоянного пароля аккаунта (создаётся один раз, при первом входе).</summary>
    public static class PasswordPolicy
    {
        public const int MinLength = 6;
        public const int MaxLength = 64;
        public const string Hint = "Пароль: 6–64 символа, без пробелов. Запомните его — вход в игру по нему.";

        public static PasswordCheck Validate(string password, string confirm, string nickname)
        {
            if (string.IsNullOrEmpty(password))
                return new PasswordCheck(PasswordStatus.Empty, "Введите пароль.");

            if (password.Length < MinLength)
                return new PasswordCheck(PasswordStatus.TooShort,
                    "Пароль слишком короткий: минимум " + MinLength + " символов.");

            if (password.Length > MaxLength)
                return new PasswordCheck(PasswordStatus.TooLong,
                    "Пароль слишком длинный: максимум " + MaxLength + " символов.");

            for (int i = 0; i < password.Length; i++)
            {
                if (char.IsWhiteSpace(password[i]))
                    return new PasswordCheck(PasswordStatus.Whitespace, "Пароль не должен содержать пробелов.");
            }

            if (!string.IsNullOrEmpty(nickname) &&
                string.Equals(password, nickname, StringComparison.OrdinalIgnoreCase))
                return new PasswordCheck(PasswordStatus.SameAsNickname, "Пароль не должен совпадать с ником.");

            if (confirm != null && !string.Equals(password, confirm, StringComparison.Ordinal))
                return new PasswordCheck(PasswordStatus.Mismatch, "Пароли не совпадают.");

            return new PasswordCheck(PasswordStatus.Ok, string.Empty);
        }

        public static bool IsValid(string password, string confirm, string nickname)
        {
            return Validate(password, confirm, nickname).IsValid;
        }
    }
}
