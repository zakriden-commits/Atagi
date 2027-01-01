using System;
using Atagi.Game.Core;
using Atagi.Shared;

namespace Atagi.Game.Auth
{
    /// <summary>Что делать при входе: создать постоянный пароль или авторизоваться по нему.</summary>
    public enum AuthMode
    {
        CreateAccount = 0,
        Login = 1
    }

    public enum AuthStatus
    {
        Created = 0,
        LoggedIn = 1,
        AccountExists = 2,
        AccountNotFound = 3,
        WrongPassword = 4,
        LockedOut = 5,
        Rejected = 6,
        StorageError = 7
    }

    public sealed class AuthResult
    {
        public AuthStatus Status { get; private set; }
        public string Message { get; private set; }
        public Account Account { get; private set; }
        public int AttemptsLeft { get; private set; }
        public int LockoutSecondsLeft { get; private set; }

        public bool Success => Status == AuthStatus.Created || Status == AuthStatus.LoggedIn;

        private AuthResult() { }

        internal static AuthResult Ok(AuthStatus status, Account account, string message)
        {
            return new AuthResult
            {
                Status = status,
                Account = account,
                Message = message ?? string.Empty
            };
        }

        internal static AuthResult Fail(AuthStatus status, string message, int attemptsLeft = 0, int lockoutSecondsLeft = 0)
        {
            return new AuthResult
            {
                Status = status,
                Message = message ?? string.Empty,
                AttemptsLeft = attemptsLeft,
                LockoutSecondsLeft = lockoutSecondsLeft
            };
        }
    }

    /// <summary>
    /// Логика авторизации: первый заход → создание постоянного пароля,
    /// последующие → вход по паролю. Никакого UI внутри — только правила и состояние.
    /// </summary>
    public sealed class AuthService
    {
        public const int MaxAttempts = 5;
        public const int BaseLockoutSeconds = 60;

        private readonly IAccountRepository _repository;

        public AuthService(IAccountRepository repository)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        }

        /// <summary>Первый заход для этого ника = создание пароля, иначе = вход.</summary>
        public AuthMode GetMode(string nickname)
        {
            string normalized = NicknameRule.Normalize(nickname);
            return _repository.Exists(normalized) ? AuthMode.Login : AuthMode.CreateAccount;
        }

        /// <summary>Создание аккаунта с постоянным паролем (первый заход).</summary>
        public AuthResult CreateAccount(string nickname, string password, string confirmPassword)
        {
            NicknameCheck nickCheck = NicknameRule.Validate(nickname);
            if (!nickCheck.IsValid)
                return AuthResult.Fail(AuthStatus.Rejected, nickCheck.Error);

            PasswordCheck passwordCheck = PasswordPolicy.Validate(password, confirmPassword, nickCheck.Nickname);
            if (!passwordCheck.IsValid)
                return AuthResult.Fail(AuthStatus.Rejected, passwordCheck.Error);

            if (_repository.Exists(nickCheck.Nickname))
                return AuthResult.Fail(AuthStatus.AccountExists,
                    "Аккаунт " + nickCheck.Nickname + " уже существует. Введите пароль для входа.");

            try
            {
                var account = new Account
                {
                    nickname = nickCheck.Nickname,
                    passwordHash = PasswordHasher.Hash(password),
                    createdAtUnix = Account.NowUnix(),
                    skinId = "rookie_ryzhik",
                    lastServer = SessionContext.ServerName
                };
                account.RegisterSuccessfulLogin();

                _repository.Save(account);
                AtagiLog.Info("Создан аккаунт: " + NicknameRule.SanitizeForLog(account.nickname));

                return AuthResult.Ok(AuthStatus.Created, account, "Аккаунт создан. Добро пожаловать в Atagi!");
            }
            catch (Exception e)
            {
                AtagiLog.Error("Ошибка сохранения аккаунта.", e);
                return AuthResult.Fail(AuthStatus.StorageError,
                    "Не удалось сохранить аккаунт. Проверьте права на запись и попробуйте снова.");
            }
        }

        /// <summary>Вход по постоянному паролю (последующие заходы).</summary>
        public AuthResult Login(string nickname, string password)
        {
            NicknameCheck nickCheck = NicknameRule.Validate(nickname);
            if (!nickCheck.IsValid)
                return AuthResult.Fail(AuthStatus.Rejected, nickCheck.Error);

            if (string.IsNullOrEmpty(password))
                return AuthResult.Fail(AuthStatus.Rejected, "Введите пароль.");

            Account account = _repository.Find(nickCheck.Nickname);
            if (account == null)
                return AuthResult.Fail(AuthStatus.AccountNotFound,
                    "Аккаунт " + nickCheck.Nickname + " не найден на этом сервере.");

            int secondsLeft;
            if (account.IsLockedOut(out secondsLeft))
            {
                return AuthResult.Fail(AuthStatus.LockedOut,
                    "Слишком много неверных попыток. Повторите через " + secondsLeft + " c.",
                    0, secondsLeft);
            }

            if (!PasswordHasher.Verify(password, account.passwordHash))
            {
                account.RegisterFailedAttempt();
                _repository.Save(account);

                int lockout;
                bool locked = account.IsLockedOut(out lockout);
                int attemptsLeft = Math.Max(0, MaxAttempts - account.failedAttempts);

                AtagiLog.Warn("Неверный пароль для " + NicknameRule.SanitizeForLog(account.nickname));

                if (locked)
                {
                    return AuthResult.Fail(AuthStatus.LockedOut,
                        "Неверный пароль. Вход заблокирован на " + lockout + " c.", 0, lockout);
                }

                return AuthResult.Fail(AuthStatus.WrongPassword,
                    "Неверный пароль. Осталось попыток: " + attemptsLeft + ".", attemptsLeft);
            }

            account.RegisterSuccessfulLogin();
            account.lastServer = SessionContext.ServerName;

            // Прозрачное обновление параметров хеша, если они устарели.
            if (PasswordHasher.NeedsRehash(account.passwordHash))
                account.passwordHash = PasswordHasher.Hash(password);

            try
            {
                _repository.Save(account);
            }
            catch (Exception e)
            {
                AtagiLog.Error("Ошибка обновления времени входа.", e);
            }

            AtagiLog.Info("Успешный вход: " + NicknameRule.SanitizeForLog(account.nickname));
            return AuthResult.Ok(AuthStatus.LoggedIn, account, "С возвращением, " + account.nickname + "!");
        }

        public int GetLockoutSecondsLeft(string nickname)
        {
            Account account = _repository.Find(NicknameRule.Normalize(nickname));
            if (account == null)
                return 0;

            int seconds;
            return account.IsLockedOut(out seconds) ? seconds : 0;
        }
    }
}
