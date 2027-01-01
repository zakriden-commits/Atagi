using System;
using System.IO;

namespace Atagi.Launcher.Services
{
    /// <summary>Пути лаунчера. Данные — в %LOCALAPPDATA%\Atagi.</summary>
    public static class AppPaths
    {
        public static string DataDirectory =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Atagi");

        public static string SettingsFile => Path.Combine(DataDirectory, "launcher.json");
        public static string LogFile => Path.Combine(DataDirectory, "launcher.log");
        public static string ServersFile => Path.Combine(AppContext.BaseDirectory, "servers.json");

        /// <summary>Каталог, из которого запущен лаунчер (рядом обычно лежит Atagi.exe).</summary>
        public static string BaseDirectory => AppContext.BaseDirectory;

        public static string EnsureDataDirectory()
        {
            Directory.CreateDirectory(DataDirectory);
            return DataDirectory;
        }
    }
}
