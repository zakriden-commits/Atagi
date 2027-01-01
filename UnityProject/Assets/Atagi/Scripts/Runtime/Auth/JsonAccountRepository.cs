using System;
using System.IO;
using Atagi.Game.Core;
using UnityEngine;

namespace Atagi.Game.Auth
{
    /// <summary>
    /// Локальная реализация хранилища аккаунтов: JSON-файл в persistentDataPath.
    /// Запись атомарная (tmp + replace), повреждённый файл уходит в .corrupt-бэкап.
    /// </summary>
    public sealed class JsonAccountRepository : IAccountRepository
    {
        private readonly string _path;
        private readonly object _sync = new object();
        private AccountDatabase _database;

        public string FilePath => _path;

        public JsonAccountRepository(string path)
        {
            if (string.IsNullOrEmpty(path))
                throw new ArgumentException("Путь к файлу аккаунтов не задан.", nameof(path));

            _path = path;
            Load();
        }

        public Account Find(string nickname)
        {
            if (string.IsNullOrEmpty(nickname))
                return null;

            lock (_sync)
            {
                for (int i = 0; i < _database.accounts.Count; i++)
                {
                    Account account = _database.accounts[i];
                    if (account != null && string.Equals(account.nickname, nickname, StringComparison.Ordinal))
                        return account;
                }
            }

            return null;
        }

        public bool Exists(string nickname)
        {
            return Find(nickname) != null;
        }

        public void Save(Account account)
        {
            if (account == null || string.IsNullOrEmpty(account.nickname))
                return;

            lock (_sync)
            {
                bool replaced = false;
                for (int i = 0; i < _database.accounts.Count; i++)
                {
                    Account existing = _database.accounts[i];
                    if (existing != null && string.Equals(existing.nickname, account.nickname, StringComparison.Ordinal))
                    {
                        _database.accounts[i] = account;
                        replaced = true;
                        break;
                    }
                }

                if (!replaced)
                    _database.accounts.Add(account);

                Persist();
            }
        }

        private void Load()
        {
            lock (_sync)
            {
                _database = new AccountDatabase();

                try
                {
                    if (!File.Exists(_path))
                        return;

                    string json = File.ReadAllText(_path);
                    if (string.IsNullOrWhiteSpace(json))
                        return;

                    AccountDatabase parsed = JsonUtility.FromJson<AccountDatabase>(json);
                    if (parsed == null)
                        throw new InvalidDataException("Пустой JSON базы аккаунтов.");

                    _database = parsed;
                    if (_database.accounts == null)
                        _database.accounts = new System.Collections.Generic.List<Account>();

                    AtagiLog.Info("Загружено аккаунтов: " + _database.accounts.Count + " (" + _path + ")");
                }
                catch (Exception e)
                {
                    AtagiLog.Error("Не удалось прочитать базу аккаунтов, создаю новую.", e);

                    try
                    {
                        if (File.Exists(_path))
                            File.Copy(_path, _path + ".corrupt-" + DateTime.Now.ToString("yyyyMMddHHmmss"), true);
                    }
                    catch
                    {
                        // бэкап — не критично
                    }

                    _database = new AccountDatabase();
                }
            }
        }

        private void Persist()
        {
            // Предполагается, что _sync уже взят вызывающим методом.
            try
            {
                string directory = Path.GetDirectoryName(_path);
                AtagiPaths.EnsureDirectory(directory);

                string json = JsonUtility.ToJson(_database, true);
                string temp = _path + ".tmp";
                File.WriteAllText(temp, json);

                if (File.Exists(_path))
                {
                    string backup = _path + ".bak";
                    if (File.Exists(backup))
                        File.Delete(backup);

                    File.Replace(temp, _path, backup);
                }
                else
                {
                    File.Move(temp, _path);
                }
            }
            catch (Exception e)
            {
                AtagiLog.Error("Не удалось сохранить базу аккаунтов.", e);
            }
        }
    }
}
