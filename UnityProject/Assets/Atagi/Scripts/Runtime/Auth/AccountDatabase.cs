using System;
using System.Collections.Generic;

namespace Atagi.Game.Auth
{
    /// <summary>Файл-база аккаунтов (прототип серверной БД).</summary>
    [Serializable]
    public sealed class AccountDatabase
    {
        public int version = 1;
        public List<Account> accounts = new List<Account>();
    }
}
