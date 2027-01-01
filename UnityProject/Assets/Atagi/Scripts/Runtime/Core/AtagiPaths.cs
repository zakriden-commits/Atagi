using System.IO;
using UnityEngine;

namespace Atagi.Game.Core
{
    /// <summary>
    /// Все пути игры в одном месте.
    /// Данные пользователя живут в Application.persistentDataPath:
    ///   Windows: %USERPROFILE%\AppData\LocalLow\&lt;Company&gt;\Atagi\
    /// (в песочнице Linux-сборки — ~/.config/unity3d/&lt;Company&gt;/Atagi/).
    /// </summary>
    public static class AtagiPaths
    {
        public const string GameName = "Atagi";

        public static string Root
        {
            get { return Path.Combine(Application.persistentDataPath, GameName); }
        }

        /// <summary>Локальная база аккаунтов (прототип серверной авторизации).</summary>
        public static string AccountsFile
        {
            get { return Path.Combine(Root, "accounts.json"); }
        }

        /// <summary>Пользовательские настройки клиента (громкость, графика, последний сервер).</summary>
        public static string SettingsFile
        {
            get { return Path.Combine(Root, "settings.json"); }
        }

        public static string LogsDirectory
        {
            get { return Path.Combine(Root, "logs"); }
        }

        /// <summary>Кэш скачанных скинов/ассетов (на будущее — стримминг с сервера).</summary>
        public static string CacheDirectory
        {
            get { return Path.Combine(Root, "cache"); }
        }

        /// <summary>Создаёт директорию, если её нет. Возвращает путь.</summary>
        public static string EnsureDirectory(string path)
        {
            if (!string.IsNullOrEmpty(path) && !Directory.Exists(path))
                Directory.CreateDirectory(path);

            return path;
        }
    }
}
