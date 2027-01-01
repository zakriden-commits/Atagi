namespace Atagi.Game.Auth
{
    /// <summary>
    /// Абстракция хранилища аккаунтов.
    ///
    /// Сейчас используется <see cref="JsonAccountRepository"/> (локальный файл — прототип).
    /// Когда появится сервер, достаточно реализовать этот интерфейс через HTTP
    /// (POST /auth/register, POST /auth/login) и подменить реализацию в GameBootstrap —
    /// остальной код (AuthService, UI) не изменится.
    /// </summary>
    public interface IAccountRepository
    {
        /// <summary>Находит аккаунт по нормализованному нику или null.</summary>
        Account Find(string nickname);

        /// <summary>Создаёт или обновляет аккаунт.</summary>
        void Save(Account account);

        bool Exists(string nickname);
    }

    /// <summary>Хранилище в памяти — для тестов и dev-режима (ничего не пишет на диск).</summary>
    public sealed class InMemoryAccountRepository : IAccountRepository
    {
        private readonly System.Collections.Generic.Dictionary<string, Account> _accounts =
            new System.Collections.Generic.Dictionary<string, Account>(System.StringComparer.Ordinal);

        public Account Find(string nickname)
        {
            if (string.IsNullOrEmpty(nickname))
                return null;

            Account account;
            return _accounts.TryGetValue(nickname, out account) ? account : null;
        }

        public void Save(Account account)
        {
            if (account == null || string.IsNullOrEmpty(account.nickname))
                return;

            _accounts[account.nickname] = account;
        }

        public bool Exists(string nickname)
        {
            return !string.IsNullOrEmpty(nickname) && _accounts.ContainsKey(nickname);
        }
    }
}
